using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using PPGT.Protocol;

namespace PPGT.Server;

public sealed class RelayServer : IAsyncDisposable
{
	private readonly ServerConfig _config;
	private readonly TcpListener _tcpListener;
	private readonly UdpClient _udpClient;
	private readonly ConcurrentDictionary<uint, ClientSession> _sessions = new ConcurrentDictionary<uint, ClientSession>();
	private readonly ConcurrentDictionary<string, Room> _rooms = new ConcurrentDictionary<string, Room>(StringComparer.OrdinalIgnoreCase);
	private uint _nextPlayerId;

	public RelayServer(ServerConfig config)
	{
		_config = config;
		IPAddress bindIp = _config.GetBindIPAddress();
		_tcpListener = new TcpListener(bindIp, _config.TcpPort);
		_udpClient = new UdpClient(new IPEndPoint(bindIp, _config.UdpPort));
	}

	public async Task RunAsync(CancellationToken ct)
	{
		_tcpListener.Start();
		Log($"PPGT Dedicated Server listening on {_config.BindAddress} (TCP:{_config.TcpPort}, UDP:{_config.UdpPort})");

		Task udpTask = RunUdpLoopAsync(ct);
		Task reaperTask = RunReaperLoopAsync(ct);

		try
		{
			while (!ct.IsCancellationRequested)
			{
				TcpClient tcp = await _tcpListener.AcceptTcpClientAsync(ct);
				_ = HandleClientAsync(tcp, ct);
			}
		}
		catch (OperationCanceledException)
		{
		}
		finally
		{
			_tcpListener.Stop();
			_udpClient.Close();
			await Task.WhenAll(
				udpTask.ContinueWith(_ => { }),
				reaperTask.ContinueWith(_ => { })
			);
			foreach (ClientSession s in _sessions.Values)
			{
				s.Close();
			}
			_sessions.Clear();
			_rooms.Clear();
			Log("Server stopped cleanly.");
		}
	}

	private async Task HandleClientAsync(TcpClient tcp, CancellationToken serverCt)
	{
		uint playerId = Interlocked.Increment(ref _nextPlayerId);
		uint udpToken = (uint)RandomNumberGenerator.GetInt32(1, int.MaxValue);
		ClientSession session = new ClientSession(playerId, udpToken, tcp);
		_sessions[playerId] = session;

		using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(serverCt, session.CancellationToken);
		CancellationToken ct = linkedCts.Token;

		Task writerTask = session.RunWriterLoopAsync();
		Log($"Client connected: playerId={playerId} from {session.RemoteAddress}");

		try
		{
			byte[] lenBuf = new byte[4];
			while (!ct.IsCancellationRequested)
			{
				if (!await ReadExactAsync(session.Stream, lenBuf, 4, ct))
				{
					break;
				}
				int length = BitConverter.ToInt32(lenBuf, 0);
				if (length <= 0 || length > ProtocolConstants.MaxTcpFrameBytes)
				{
					Log($"Invalid frame length {length} from playerId={playerId}");
					break;
				}

				byte[] frame = new byte[length];
				if (!await ReadExactAsync(session.Stream, frame, length, ct))
				{
					break;
				}

				session.Touch();
				ProcessFrame(session, frame, viaUdp: false);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Log($"Client error playerId={playerId}: {ex.Message}");
		}
		finally
		{
			DisconnectSession(session);
			await session.DisposeAsync();
			await writerTask.ContinueWith(_ => { });
			Log($"Client disconnected: playerId={playerId}");
		}
	}

	private async Task RunUdpLoopAsync(CancellationToken ct)
	{
		try
		{
			while (!ct.IsCancellationRequested)
			{
				UdpReceiveResult result = await _udpClient.ReceiveAsync(ct);
				HandleUdpDatagram(result.RemoteEndPoint, result.Buffer);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (ObjectDisposedException)
		{
		}
		catch (Exception ex)
		{
			Log($"UDP loop error: {ex.Message}");
		}
	}

	private void HandleUdpDatagram(IPEndPoint remoteEndPoint, byte[] buf)
	{
		// Minimum UDP packet: [4B magic][4B playerId][4B token][1B frameKind...]
		if (buf.Length < 13)
		{
			return;
		}

		uint magic = BitConverter.ToUInt32(buf, 0);
		if (magic != ProtocolConstants.UdpMagic)
		{
			return;
		}

		uint playerId = BitConverter.ToUInt32(buf, 4);
		uint token = BitConverter.ToUInt32(buf, 8);
		if (!_sessions.TryGetValue(playerId, out ClientSession? session) || session.UdpToken != token)
		{
			return;
		}

		session.Touch();
		bool isNewEndpoint = session.UdpEndPoint == null || !session.UdpEndPoint.Equals(remoteEndPoint);
		if (isNewEndpoint)
		{
			session.UdpEndPoint = remoteEndPoint;
			SendUdpAck(session);
		}

		ReadOnlySpan<byte> innerFrame = buf.AsSpan(12);
		if (innerFrame.Length > 0)
		{
			// Pure keepalive/registration UDP packet has FrameKind = Control (1) with op=0
			if (innerFrame[0] == (byte)FrameKind.Control && innerFrame.Length == 1)
			{
				if (!isNewEndpoint)
				{
					SendUdpAck(session);
				}
				return;
			}
			ProcessFrame(session, innerFrame, viaUdp: true);
		}
	}

	private async Task RunReaperLoopAsync(CancellationToken ct)
	{
		try
		{
			int statsTick = 0;
			using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
			while (await timer.WaitForNextTickAsync(ct))
			{
				DateTime cutoff = DateTime.UtcNow.AddSeconds(-_config.ClientTimeoutSeconds);
				foreach (ClientSession session in _sessions.Values)
				{
					if (session.LastSeenUtc < cutoff)
					{
						Log($"Client timed out: playerId={session.PlayerId}");
						session.Close();
					}
				}

				if (++statsTick % 2 == 0)
				{
					foreach (Room room in _rooms.Values)
					{
						Log(room.FormatStatsLine());
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
	}

	private void ProcessFrame(ClientSession session, ReadOnlySpan<byte> frame, bool viaUdp)
	{
		if (frame.Length < 1)
		{
			return;
		}

		FrameKind kind = (FrameKind)frame[0];
		if (kind == FrameKind.Control)
		{
			if (!viaUdp)
			{
				HandleControl(session, frame.Slice(1));
			}
			return;
		}

		if (kind == FrameKind.Relay)
		{
			Room? room = session.CurrentRoom;
			if (room == null || frame.Length < 6)
			{
				return;
			}
			RouteTarget routeTarget = (RouteTarget)frame[1];
			uint specificTargetId = BitConverter.ToUInt32(frame.Slice(2, 4));
			ReadOnlySpan<byte> rawPacket = frame.Slice(6);
			room.RelayPacket(session, routeTarget, specificTargetId, rawPacket, viaUdp, SendUdpToClient);
		}
	}

	private void HandleControl(ClientSession session, ReadOnlySpan<byte> payload)
	{
		if (payload.Length < 1)
		{
			return;
		}

		using MemoryStream ms = new MemoryStream(payload.ToArray());
		using BinaryReader reader = new BinaryReader(ms);
		ControlOp op = (ControlOp)reader.ReadByte();

		switch (op)
		{
			case ControlOp.C2S_Ping:
			{
				long ticks = reader.ReadInt64();
				SendControl(session, ControlOp.S2C_Pong, w => w.Write(ticks));
				break;
			}

			case ControlOp.C2S_CreateRoom:
			{
				string gameVer = WireIO.ReadUtf8(reader);
				string modVer = WireIO.ReadUtf8(reader);
				ushort maxPlayers = reader.ReadUInt16();

				if (_rooms.Count >= _config.MaxRooms)
				{
					SendError(session, "Server room limit reached.");
					return;
				}

				if (session.CurrentRoom != null)
				{
					LeaveCurrentRoom(session);
				}

				string code = GenerateRoomCode();
				Room room = new Room(code, maxPlayers, gameVer, modVer, session);
				if (!_rooms.TryAdd(code, room))
				{
					SendError(session, "Failed to allocate room code, retry.");
					return;
				}

				Log($"Room {code} created by playerId={session.PlayerId} (max={room.MaxPlayers}, game={gameVer}, mod={modVer})");
				SendWelcome(session, room);
				break;
			}

			case ControlOp.C2S_QuickJoin:
			{
				const string quickCode = "MAIN";
				string gameVer = WireIO.ReadUtf8(reader);
				string modVer = WireIO.ReadUtf8(reader);
				ushort maxPlayers = reader.ReadUInt16();

				if (session.CurrentRoom != null)
				{
					LeaveCurrentRoom(session);
				}

				if (_rooms.TryGetValue(quickCode, out Room? existingRoom))
				{
					if (_config.StrictVersionCheck)
					{
						if (existingRoom.GameVersion != gameVer)
						{
							SendError(session, $"Game version mismatch (room: {existingRoom.GameVersion}, yours: {gameVer}).");
							return;
						}
						if (existingRoom.ModVersion != modVer)
						{
							SendError(session, $"Mod version mismatch (room: {existingRoom.ModVersion}, yours: {modVer}).");
							return;
						}
					}

					if (!existingRoom.TryJoin(session, out byte slot, out string? error))
					{
						SendError(session, error ?? "Failed to join quick room.");
						return;
					}

					Log($"Player {session.PlayerId} quick-joined room {existingRoom.RoomCode} at slot {slot}");
					SendWelcome(session, existingRoom);

					byte[] joinedFrame = BuildControlFrame(ControlOp.S2C_MemberJoined, w =>
					{
						w.Write(session.PlayerId);
						w.Write(slot);
					});
					existingRoom.BroadcastControl(joinedFrame, excludePlayerId: session.PlayerId);
					break;
				}

				if (_rooms.Count >= _config.MaxRooms)
				{
					SendError(session, "Server room limit reached.");
					return;
				}

				Room quickRoom = new Room(quickCode, maxPlayers, gameVer, modVer, session);
				if (!_rooms.TryAdd(quickCode, quickRoom))
				{
					SendError(session, "Failed to create quick room, retry.");
					return;
				}

				Log($"Quick room {quickCode} created by playerId={session.PlayerId} (max={quickRoom.MaxPlayers}, game={gameVer}, mod={modVer})");
				SendWelcome(session, quickRoom);
				break;
			}

			case ControlOp.C2S_JoinRoom:
			{
				string roomCode = WireIO.ReadUtf8(reader).Trim().ToUpperInvariant();
				string gameVer = WireIO.ReadUtf8(reader);
				string modVer = WireIO.ReadUtf8(reader);

				if (string.IsNullOrEmpty(roomCode) || !_rooms.TryGetValue(roomCode, out Room? room))
				{
					SendError(session, $"Room '{roomCode}' not found.");
					return;
				}

				if (_config.StrictVersionCheck)
				{
					if (room.GameVersion != gameVer)
					{
						SendError(session, $"Game version mismatch (room: {room.GameVersion}, yours: {gameVer}).");
						return;
					}
					if (room.ModVersion != modVer)
					{
						SendError(session, $"Mod version mismatch (room: {room.ModVersion}, yours: {modVer}).");
						return;
					}
				}

				if (session.CurrentRoom != null)
				{
					LeaveCurrentRoom(session);
				}

				if (!room.TryJoin(session, out byte slot, out string? error))
				{
					SendError(session, error ?? "Failed to join room.");
					return;
				}

				Log($"Player {session.PlayerId} joined room {room.RoomCode} at slot {slot}");
				SendWelcome(session, room);

				byte[] joinedFrame = BuildControlFrame(ControlOp.S2C_MemberJoined, w =>
				{
					w.Write(session.PlayerId);
					w.Write(slot);
				});
				room.BroadcastControl(joinedFrame, excludePlayerId: session.PlayerId);
				break;
			}

			case ControlOp.C2S_LeaveRoom:
			{
				LeaveCurrentRoom(session);
				break;
			}

			case ControlOp.C2S_SetMapRunning:
			{
				bool running = reader.ReadBoolean();
				session.CurrentRoom?.SetMapRunning(session.PlayerId, running);
				break;
			}

			case ControlOp.C2S_KickPlayer:
			{
				uint targetId = reader.ReadUInt32();
				Room? room = session.CurrentRoom;
				if (room == null || room.HostPlayerId != session.PlayerId || targetId == session.PlayerId)
				{
					return;
				}
				ClientSession? target = room.FindMember(targetId);
				if (target != null)
				{
					SendControl(target, ControlOp.S2C_Kicked, w => WireIO.WriteUtf8(w, "You have been kicked by the host."));
					LeaveCurrentRoom(target);
				}
				break;
			}

			case ControlOp.C2S_ClientTelemetry:
			{
				float emaFps = reader.ReadSingle();
				float fpsJitter = reader.ReadSingle();
				ushort activeBodies = reader.ReadUInt16();
				ushort rttMs = reader.ReadUInt16();
				session.UpdateTelemetry(emaFps, fpsJitter, activeBodies, rttMs);

				Room? room = session.CurrentRoom;
				if (room != null)
				{
					List<(uint PlayerId, float Score)> scores = room.GetBalancerScoresSnapshot();
					byte[] scoresFrame = BuildControlFrame(ControlOp.S2C_BalancerScores, w =>
					{
						w.Write((ushort)scores.Count);
						foreach ((uint pid, float score) in scores)
						{
							w.Write(pid);
							w.Write(score);
						}
					});
					room.BroadcastControl(scoresFrame);

					if (room.TryRebalance(out uint newOwner, out uint newEpoch, out uint[] movedIds))
					{
						BroadcastIslandAuthority(room, newOwner, newEpoch, movedIds);
					}
				}
				break;
			}

			case ControlOp.C2S_ClaimIsland:
			{
				Room? room = session.CurrentRoom;
				if (room == null)
				{
					return;
				}
				uint expectedEpoch = reader.ReadUInt32();
				bool assignToBestIfUnowned = reader.ReadBoolean();
				ushort count = reader.ReadUInt16();
				if (count == 0 || count > 2048)
				{
					return;
				}
				uint[] objectIds = new uint[count];
				for (int i = 0; i < count; i++)
				{
					objectIds[i] = reader.ReadUInt32();
				}

				if (room.TryClaimObjects(session.PlayerId, objectIds, expectedEpoch, assignToBestIfUnowned, out uint assignedOwner, out uint newEpoch))
				{
					BroadcastIslandAuthority(room, assignedOwner, newEpoch, objectIds);
				}
				break;
			}
		}
	}

	private static void BroadcastIslandAuthority(Room room, uint ownerId, uint epoch, uint[] objectIds)
	{
		if (objectIds.Length == 0 || ownerId == 0)
		{
			return;
		}
		byte[] frame = BuildControlFrame(ControlOp.S2C_IslandAuthority, w =>
		{
			w.Write(ownerId);
			w.Write(epoch);
			w.Write((ushort)objectIds.Length);
			for (int i = 0; i < objectIds.Length; i++)
			{
				w.Write(objectIds[i]);
			}
		});
		room.BroadcastControl(frame);
	}

	private void DisconnectSession(ClientSession session)
	{
		_sessions.TryRemove(session.PlayerId, out _);
		LeaveCurrentRoom(session);
	}

	private void LeaveCurrentRoom(ClientSession session)
	{
		Room? room = session.CurrentRoom;
		if (room == null)
		{
			return;
		}

		uint previousHost = room.HostPlayerId;
		bool empty = room.RemoveMember(session, out uint newHostId, out List<uint> releasedObjects);

		if (empty)
		{
			_rooms.TryRemove(room.RoomCode, out _);
			Log($"Room {room.RoomCode} closed (empty).");
			return;
		}

		foreach (uint objId in releasedObjects)
		{
			room.SendStopDraggingToHost(objId, session.PlayerId);
		}

		var (reassignedOwner, reassignedEpoch, reassignedIds) = room.ReassignOwnedObjectsOnLeave(session.PlayerId);
		if (reassignedIds.Length > 0 && reassignedOwner != 0)
		{
			BroadcastIslandAuthority(room, reassignedOwner, reassignedEpoch, reassignedIds);
		}

		byte[] leftFrame = BuildControlFrame(ControlOp.S2C_MemberLeft, w =>
		{
			w.Write(session.PlayerId);
			w.Write(newHostId);
		});
		room.BroadcastControl(leftFrame);

		if (newHostId != 0 && newHostId != previousHost)
		{
			Log($"Room {room.RoomCode}: host migrated from {previousHost} to {newHostId}");
			byte[] hostFrame = BuildControlFrame(ControlOp.S2C_HostChanged, w => w.Write(newHostId));
			room.BroadcastControl(hostFrame);
		}
	}

	private void SendWelcome(ClientSession session, Room room)
	{
		RoomMemberInfo[] members = room.GetMembersSnapshot();
		SendControl(session, ControlOp.S2C_Welcome, w =>
		{
			w.Write(session.PlayerId);
			w.Write(session.UdpToken);
			w.Write((ushort)_config.UdpPort);
			WireIO.WriteUtf8(w, room.RoomCode);
			w.Write(room.MaxPlayers);
			w.Write(room.HostPlayerId);
			w.Write(room.MapIsRunning);
			w.Write((byte)members.Length);
			foreach (RoomMemberInfo m in members)
			{
				w.Write(m.PlayerId);
				w.Write(m.SlotIndex);
				w.Write(m.IsInitialized);
				w.Write(m.IsLoaded);
			}
		});
	}

	private void SendError(ClientSession session, string message)
	{
		SendControl(session, ControlOp.S2C_Error, w => WireIO.WriteUtf8(w, message));
	}

	private void SendUdpAck(ClientSession session)
	{
		SendControl(session, ControlOp.S2C_UdpAck, _ => { });
	}

	private void SendControl(ClientSession session, ControlOp op, Action<BinaryWriter> writeBody)
	{
		session.TryEnqueueTcp(BuildControlFrame(op, writeBody));
	}

	private static byte[] BuildControlFrame(ControlOp op, Action<BinaryWriter> writeBody)
	{
		using MemoryStream ms = new MemoryStream();
		using BinaryWriter writer = new BinaryWriter(ms);
		writer.Write((byte)FrameKind.Control);
		writer.Write((byte)op);
		writeBody(writer);
		writer.Flush();
		return ms.ToArray();
	}

	private void SendUdpToClient(ClientSession recipient, byte[] innerFrame)
	{
		IPEndPoint? ep = recipient.UdpEndPoint;
		if (ep == null)
		{
			recipient.TryEnqueueTcp(innerFrame);
			return;
		}
		try
		{
			_udpClient.Send(innerFrame, innerFrame.Length, ep);
		}
		catch
		{
			recipient.TryEnqueueTcp(innerFrame);
		}
	}

	private string GenerateRoomCode()
	{
		const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
		Span<char> chars = stackalloc char[6];
		for (int attempt = 0; attempt < 32; attempt++)
		{
			for (int i = 0; i < chars.Length; i++)
			{
				chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
			}
			string candidate = new string(chars);
			if (!_rooms.ContainsKey(candidate))
			{
				return candidate;
			}
		}
		return Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
	}

	private static async Task<bool> ReadExactAsync(NetworkStream stream, byte[] buffer, int count, CancellationToken ct)
	{
		int offset = 0;
		while (offset < count)
		{
			int read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), ct);
			if (read == 0)
			{
				return false;
			}
			offset += read;
		}
		return true;
	}

	private static void Log(string message)
	{
		Console.WriteLine($"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] {message}");
	}

	public ValueTask DisposeAsync()
	{
		try { _tcpListener.Stop(); } catch { }
		try { _udpClient.Dispose(); } catch { }
		return ValueTask.CompletedTask;
	}
}
