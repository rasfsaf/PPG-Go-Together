using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using PPGT.Protocol;

namespace PPGT.Network
{
	internal static class NetworkClient
	{
		internal struct IncomingEvent
		{
			internal enum EventKind : byte
			{
				Control = 1,
				Relay = 2,
				Disconnected = 3
			}

			internal EventKind Kind;
			internal ControlOp ControlOp;
			internal uint SenderPlayerId;
			internal byte[] Payload;
			internal string Message;
			internal long Generation;
		}

		private static readonly object Sync = new object();
		private static readonly ConcurrentQueue<IncomingEvent> IncomingQueue = new ConcurrentQueue<IncomingEvent>();

		private static TcpClient Tcp;
		private static NetworkStream TcpStream;
		private static UdpClient Udp;
		private static IPEndPoint UdpRemoteEndPoint;
		private static BlockingCollection<byte[]> SendQueue;
		private static CancellationTokenSource Cts;
		private static long Generation;

		private static volatile bool Connected;
		private static volatile bool UdpVerified;
		private static uint MyPlayerId;
		private static uint UdpToken;
		private static int PingMsValue;

		internal static bool IsConnected => Connected;
		internal static bool IsUdpActive => Connected && UdpVerified;
		internal static int PingMs => PingMsValue;

		internal static void ConnectAndCreateRoom(string address, string gameVersion, string modVersion, ushort maxPlayers)
		{
			byte[] initialControl = BuildControlFrame(ControlOp.C2S_CreateRoom, w =>
			{
				WireIO.WriteUtf8(w, gameVersion);
				WireIO.WriteUtf8(w, modVersion);
				w.Write(maxPlayers);
			});
			ConnectInternal(address, initialControl);
		}

		internal static void ConnectAndJoinRoom(string address, string roomCode, string gameVersion, string modVersion)
		{
			byte[] initialControl = BuildControlFrame(ControlOp.C2S_JoinRoom, w =>
			{
				WireIO.WriteUtf8(w, roomCode);
				WireIO.WriteUtf8(w, gameVersion);
				WireIO.WriteUtf8(w, modVersion);
			});
			ConnectInternal(address, initialControl);
		}

		internal static void ConnectAndQuickJoin(string address, string gameVersion, string modVersion, ushort maxPlayers = 6)
		{
			byte[] initialControl = BuildControlFrame(ControlOp.C2S_QuickJoin, w =>
			{
				WireIO.WriteUtf8(w, gameVersion);
				WireIO.WriteUtf8(w, modVersion);
				w.Write(maxPlayers);
			});
			ConnectInternal(address, initialControl);
		}

		internal static void ActivateUdp(uint playerId, uint udpToken, ushort udpPort, string serverHost)
		{
			lock (Sync)
			{
				if (!Connected || Cts == null || Cts.IsCancellationRequested)
				{
					return;
				}
				MyPlayerId = playerId;
				UdpToken = udpToken;
				UdpVerified = false;

				try
				{
					Udp?.Close();
				}
				catch { }

				try
				{
					IPAddress targetIp = ResolveHostAddress(serverHost);
					UdpRemoteEndPoint = new IPEndPoint(targetIp, udpPort);
					Udp = new UdpClient(targetIp.AddressFamily);
					long gen = Generation;
					CancellationToken ct = Cts.Token;
					Task.Run(() => RunUdpReceiveLoop(Udp, gen, ct));
					SendUdpRegistration();
				}
				catch (Exception ex)
				{
					ModUtils.Log("UDP init fallback to TCP: {0}", ex.Message);
					UdpVerified = false;
				}
			}
		}

		internal static void MarkUdpAck()
		{
			UdpVerified = true;
		}

		internal static void UpdatePing(long sentTimestampTicks)
		{
			long elapsedTicks = Stopwatch.GetTimestamp() - sentTimestampTicks;
			if (elapsedTicks >= 0)
			{
				PingMsValue = (int)(elapsedTicks * 1000L / Stopwatch.Frequency);
			}
		}

		internal static void SendControl(ControlOp op, Action<BinaryWriter> writeBody)
		{
			if (!Connected)
			{
				return;
			}
			EnqueueTcp(BuildControlFrame(op, writeBody));
		}

		internal static void SendRelay(RouteTarget target, uint targetPlayerId, byte[] rawPacket, DeliveryMode mode)
		{
			if (!Connected || rawPacket == null || rawPacket.Length == 0)
			{
				return;
			}

			byte[] frame = new byte[6 + rawPacket.Length];
			frame[0] = (byte)FrameKind.Relay;
			frame[1] = (byte)target;
			byte[] targetBytes = BitConverter.GetBytes(targetPlayerId);
			Buffer.BlockCopy(targetBytes, 0, frame, 2, 4);
			Buffer.BlockCopy(rawPacket, 0, frame, 6, rawPacket.Length);

			if (mode == DeliveryMode.Unreliable && UdpVerified && Udp != null && UdpRemoteEndPoint != null && frame.Length <= 1300)
			{
				try
				{
					byte[] udpDatagram = new byte[12 + frame.Length];
					Buffer.BlockCopy(BitConverter.GetBytes(ProtocolConstants.UdpMagic), 0, udpDatagram, 0, 4);
					Buffer.BlockCopy(BitConverter.GetBytes(MyPlayerId), 0, udpDatagram, 4, 4);
					Buffer.BlockCopy(BitConverter.GetBytes(UdpToken), 0, udpDatagram, 8, 4);
					Buffer.BlockCopy(frame, 0, udpDatagram, 12, frame.Length);
					Udp.Send(udpDatagram, udpDatagram.Length, UdpRemoteEndPoint);
					return;
				}
				catch
				{
					// Fall back to TCP seamlessly
				}
			}

			EnqueueTcp(frame);
		}

		internal static void DrainEvents(
			Action<ControlOp, byte[]> onControl,
			Action<uint, byte[]> onRelay,
			Action<string> onDisconnected)
		{
			while (IncomingQueue.TryDequeue(out IncomingEvent ev))
			{
				if (ev.Generation != Interlocked.Read(ref Generation))
				{
					continue;
				}
				switch (ev.Kind)
				{
					case IncomingEvent.EventKind.Control:
						onControl?.Invoke(ev.ControlOp, ev.Payload);
						break;
					case IncomingEvent.EventKind.Relay:
						onRelay?.Invoke(ev.SenderPlayerId, ev.Payload);
						break;
					case IncomingEvent.EventKind.Disconnected:
						onDisconnected?.Invoke(ev.Message);
						break;
				}
			}
		}

		internal static void Disconnect()
		{
			lock (Sync)
			{
				Interlocked.Increment(ref Generation);
				Connected = false;
				UdpVerified = false;
				MyPlayerId = 0;
				UdpToken = 0;
				PingMsValue = 0;

				try { Cts?.Cancel(); } catch { }
				try { SendQueue?.CompleteAdding(); } catch { }
				try { Tcp?.Close(); } catch { }
				try { Udp?.Close(); } catch { }

				Cts = null;
				SendQueue = null;
				Tcp = null;
				TcpStream = null;
				Udp = null;
				UdpRemoteEndPoint = null;
			}
			while (IncomingQueue.TryDequeue(out _)) { }
		}

		private static void ConnectInternal(string address, byte[] initialControlFrame)
		{
			Disconnect();

			long gen;
			CancellationTokenSource cts;
			BlockingCollection<byte[]> sendQueue;

			lock (Sync)
			{
				gen = Interlocked.Increment(ref Generation);
				cts = new CancellationTokenSource();
				sendQueue = new BlockingCollection<byte[]>(16384);
				Cts = cts;
				SendQueue = sendQueue;
			}

			Task.Run(() =>
			{
				try
				{
					ParseAddress(address, out string host, out int port);
					TcpClient tcp = ConnectWithLanFallback(ref host, port, initialControlFrame, cts.Token, out byte[] firstFrame);

					if (cts.IsCancellationRequested || gen != Interlocked.Read(ref Generation))
					{
						try { tcp.Close(); } catch { }
						return;
					}

					lock (Sync)
					{
						if (cts.IsCancellationRequested || gen != Interlocked.Read(ref Generation))
						{
							try { tcp.Close(); } catch { }
							return;
						}
						Tcp = tcp;
						TcpStream = tcp.GetStream();
						Connected = true;
					}

					if (firstFrame != null)
					{
						EnqueueReceivedFrame(firstFrame, gen);
					}
					else
					{
						EnqueueTcp(initialControlFrame);
					}

					Task.Run(() => RunTcpWriterLoop(tcp.GetStream(), sendQueue, gen, cts.Token));
					Task.Run(() => RunHeartbeatLoop(host, gen, cts.Token));
					RunTcpReaderLoop(tcp.GetStream(), gen, cts.Token);
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception ex)
				{
					if (gen == Interlocked.Read(ref Generation))
					{
						Connected = false;
						IncomingQueue.Enqueue(new IncomingEvent
						{
							Kind = IncomingEvent.EventKind.Disconnected,
							Message = ex.Message,
							Generation = gen
						});
					}
				}
			});
		}

		private static TcpClient ConnectWithLanFallback(ref string host, int port, byte[] initialControlFrame, CancellationToken ct, out byte[] firstFrame)
		{
			firstFrame = null;
			return TryHandshake(host, port, initialControlFrame, 5000, ct, out firstFrame);
		}

		private static TcpClient TryHandshake(string host, int port, byte[] initialControlFrame, int timeoutMs, CancellationToken ct, out byte[] firstFrame)
		{
			TcpClient tcp = new TcpClient { NoDelay = true };
			try
			{
				Task connectTask = tcp.ConnectAsync(host, port);
				if (!connectTask.Wait(timeoutMs, ct))
				{
					throw new TimeoutException($"Connection to {host}:{port} timed out.");
				}
				if (connectTask.IsFaulted && connectTask.Exception != null)
				{
					throw connectTask.Exception.InnerException ?? connectTask.Exception;
				}

				NetworkStream stream = tcp.GetStream();
				byte[] lenPrefix = BitConverter.GetBytes(initialControlFrame.Length);
				stream.Write(lenPrefix, 0, 4);
				stream.Write(initialControlFrame, 0, initialControlFrame.Length);
				stream.Flush();

				tcp.ReceiveTimeout = timeoutMs;
				byte[] hdr = new byte[4];
				if (!ReadExact(stream, hdr, 4))
				{
					throw new TimeoutException($"No handshake response from {host}:{port}.");
				}
				int len = BitConverter.ToInt32(hdr, 0);
				if (len <= 0 || len > ProtocolConstants.MaxTcpFrameBytes)
				{
					throw new InvalidOperationException("Invalid handshake frame size.");
				}
				firstFrame = new byte[len];
				if (!ReadExact(stream, firstFrame, len))
				{
					throw new TimeoutException($"Incomplete handshake from {host}:{port}.");
				}
				tcp.ReceiveTimeout = 0;
				return tcp;
			}
			catch
			{
				try { tcp.Close(); } catch { }
				throw;
			}
		}

		private static void RunTcpReaderLoop(NetworkStream stream, long gen, CancellationToken ct)
		{
			string disconnectReason = "Connection closed by server.";
			try
			{
				byte[] lenBuf = new byte[4];
				while (!ct.IsCancellationRequested && gen == Interlocked.Read(ref Generation))
				{
					if (!ReadExact(stream, lenBuf, 4))
					{
						break;
					}
					int len = BitConverter.ToInt32(lenBuf, 0);
					if (len <= 0 || len > ProtocolConstants.MaxTcpFrameBytes)
					{
						disconnectReason = "Invalid packet size from server.";
						break;
					}
					byte[] frame = new byte[len];
					if (!ReadExact(stream, frame, len))
					{
						break;
					}
					EnqueueReceivedFrame(frame, gen);
				}
			}
			catch (Exception ex)
			{
				if (!ct.IsCancellationRequested)
				{
					disconnectReason = ex.Message;
				}
			}

			if (!ct.IsCancellationRequested && gen == Interlocked.Read(ref Generation))
			{
				Connected = false;
				IncomingQueue.Enqueue(new IncomingEvent
				{
					Kind = IncomingEvent.EventKind.Disconnected,
					Message = disconnectReason,
					Generation = gen
				});
			}
		}

		private static void RunTcpWriterLoop(NetworkStream stream, BlockingCollection<byte[]> queue, long gen, CancellationToken ct)
		{
			try
			{
				byte[] lenBuf = new byte[4];
				foreach (byte[] payload in queue.GetConsumingEnumerable(ct))
				{
					if (gen != Interlocked.Read(ref Generation))
					{
						break;
					}
					byte[] lenBytes = BitConverter.GetBytes(payload.Length);
					Buffer.BlockCopy(lenBytes, 0, lenBuf, 0, 4);
					stream.Write(lenBuf, 0, 4);
					stream.Write(payload, 0, payload.Length);
				}
			}
			catch
			{
			}
		}

		private static void RunUdpReceiveLoop(UdpClient udp, long gen, CancellationToken ct)
		{
			try
			{
				IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
				while (!ct.IsCancellationRequested && gen == Interlocked.Read(ref Generation))
				{
					byte[] data = udp.Receive(ref remote);
					if (data != null && data.Length > 0)
					{
						EnqueueReceivedFrame(data, gen);
					}
				}
			}
			catch
			{
			}
		}

		private static void RunHeartbeatLoop(string serverHost, long gen, CancellationToken ct)
		{
			try
			{
				while (!ct.IsCancellationRequested && gen == Interlocked.Read(ref Generation))
				{
					Thread.Sleep(2000);
					if (ct.IsCancellationRequested || !Connected || gen != Interlocked.Read(ref Generation))
					{
						break;
					}
					SendControl(ControlOp.C2S_Ping, w => w.Write(Stopwatch.GetTimestamp()));
					if (MyPlayerId != 0 && Udp != null)
					{
						SendUdpRegistration();
					}
				}
			}
			catch
			{
			}
		}

		private static void SendUdpRegistration()
		{
			if (Udp == null || UdpRemoteEndPoint == null || MyPlayerId == 0)
			{
				return;
			}
			try
			{
				byte[] pkt = new byte[13];
				Buffer.BlockCopy(BitConverter.GetBytes(ProtocolConstants.UdpMagic), 0, pkt, 0, 4);
				Buffer.BlockCopy(BitConverter.GetBytes(MyPlayerId), 0, pkt, 4, 4);
				Buffer.BlockCopy(BitConverter.GetBytes(UdpToken), 0, pkt, 8, 4);
				pkt[12] = (byte)FrameKind.Control;
				Udp.Send(pkt, pkt.Length, UdpRemoteEndPoint);
			}
			catch
			{
			}
		}

		private static void EnqueueReceivedFrame(byte[] frame, long gen)
		{
			if (frame.Length < 1)
			{
				return;
			}
			FrameKind kind = (FrameKind)frame[0];
			if (kind == FrameKind.Control && frame.Length >= 2)
			{
				ControlOp op = (ControlOp)frame[1];
				byte[] body = new byte[frame.Length - 2];
				Buffer.BlockCopy(frame, 2, body, 0, body.Length);
				IncomingQueue.Enqueue(new IncomingEvent
				{
					Kind = IncomingEvent.EventKind.Control,
					ControlOp = op,
					Payload = body,
					Generation = gen
				});
			}
			else if (kind == FrameKind.Relay && frame.Length >= 6)
			{
				uint senderId = BitConverter.ToUInt32(frame, 1);
				byte[] rawPacket = new byte[frame.Length - 5];
				Buffer.BlockCopy(frame, 5, rawPacket, 0, rawPacket.Length);
				IncomingQueue.Enqueue(new IncomingEvent
				{
					Kind = IncomingEvent.EventKind.Relay,
					SenderPlayerId = senderId,
					Payload = rawPacket,
					Generation = gen
				});
			}
		}

		private static void EnqueueTcp(byte[] frame)
		{
			BlockingCollection<byte[]> q = SendQueue;
			if (!Connected || q == null || q.IsAddingCompleted)
			{
				return;
			}
			try
			{
				if (!q.TryAdd(frame))
				{
					ModUtils.Log("[NET] TCP send queue full; dropped {0}B frame", frame != null ? frame.Length : 0);
				}
			}
			catch
			{
			}
		}

		private static byte[] BuildControlFrame(ControlOp op, Action<BinaryWriter> writeBody)
		{
			using (MemoryStream ms = new MemoryStream())
			using (BinaryWriter writer = new BinaryWriter(ms))
			{
				writer.Write((byte)FrameKind.Control);
				writer.Write((byte)op);
				writeBody?.Invoke(writer);
				writer.Flush();
				return ms.ToArray();
			}
		}

		private static bool ReadExact(NetworkStream stream, byte[] buffer, int count)
		{
			int offset = 0;
			while (offset < count)
			{
				int read = stream.Read(buffer, offset, count - offset);
				if (read <= 0)
				{
					return false;
				}
				offset += read;
			}
			return true;
		}

		internal static void ParseAddress(string address, out string host, out int port)
		{
			string trimmed = (address ?? string.Empty).Trim();
			if (string.IsNullOrEmpty(trimmed))
			{
				host = "127.0.0.1";
				port = ProtocolConstants.DefaultPort;
				return;
			}
			int lastColon = trimmed.LastIndexOf(':');
			if (lastColon > 0 && int.TryParse(trimmed.Substring(lastColon + 1), out int parsedPort) && parsedPort > 0 && parsedPort <= 65535)
			{
				host = trimmed.Substring(0, lastColon).Trim();
				port = parsedPort;
				return;
			}
			host = trimmed;
			port = ProtocolConstants.DefaultPort;
		}

		private static IPAddress ResolveHostAddress(string host)
		{
			if (IPAddress.TryParse(host, out IPAddress parsed))
			{
				return parsed;
			}
			IPAddress[] addrs = Dns.GetHostAddresses(host);
			foreach (IPAddress addr in addrs)
			{
				if (addr.AddressFamily == AddressFamily.InterNetwork)
				{
					return addr;
				}
			}
			if (addrs.Length > 0)
			{
				return addrs[0];
			}
			throw new Exception($"Could not resolve server host '{host}'.");
		}
	}
}
