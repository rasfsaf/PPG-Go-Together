using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using PPGT.PacketSystem;
using PPGT.Protocol;
using PPGT.Server;
using Xunit;

namespace PPGT.SmokeTests
{
	[CollectionDefinition("PPGT Smoke Tests", DisableParallelization = true)]
	public class PpgTestCollection { }

	internal sealed class TestClient : IDisposable
	{
		private readonly TcpClient _tcp;
		private readonly NetworkStream _stream;
		private readonly UdpClient _udp;
		private readonly IPEndPoint _udpTarget;

		public uint PlayerId { get; private set; }
		public uint UdpToken { get; private set; }
		public string RoomCode { get; private set; }
		public uint HostPlayerId { get; private set; }
		public byte SlotIndex { get; private set; }

		public TestClient(int tcpPort, int udpPort)
		{
			_tcp = new TcpClient { NoDelay = true };
			_tcp.Connect("127.0.0.1", tcpPort);
			_tcp.ReceiveTimeout = 5000;
			_stream = _tcp.GetStream();
			_udp = new UdpClient();
			_udp.Client.ReceiveTimeout = 5000;
			_udpTarget = new IPEndPoint(IPAddress.Loopback, udpPort);
		}

		public void SendCreateRoom(string gameVer, string modVer, ushort maxPlayers)
		{
			SendControl(ControlOp.C2S_CreateRoom, w =>
			{
				WireIO.WriteUtf8(w, gameVer);
				WireIO.WriteUtf8(w, modVer);
				w.Write(maxPlayers);
			});
		}

		public void SendJoinRoom(string code, string gameVer, string modVer)
		{
			SendControl(ControlOp.C2S_JoinRoom, w =>
			{
				WireIO.WriteUtf8(w, code);
				WireIO.WriteUtf8(w, gameVer);
				WireIO.WriteUtf8(w, modVer);
			});
		}

		public void RegisterUdp()
		{
			byte[] pkt = new byte[13];
			Buffer.BlockCopy(BitConverter.GetBytes(ProtocolConstants.UdpMagic), 0, pkt, 0, 4);
			Buffer.BlockCopy(BitConverter.GetBytes(PlayerId), 0, pkt, 4, 4);
			Buffer.BlockCopy(BitConverter.GetBytes(UdpToken), 0, pkt, 8, 4);
			pkt[12] = (byte)FrameKind.Control;
			_udp.Send(pkt, pkt.Length, _udpTarget);
		}

		public void SendRelayTcp(RouteTarget target, uint targetId, byte[] rawPacket)
		{
			byte[] frame = new byte[6 + rawPacket.Length];
			frame[0] = (byte)FrameKind.Relay;
			frame[1] = (byte)target;
			Buffer.BlockCopy(BitConverter.GetBytes(targetId), 0, frame, 2, 4);
			Buffer.BlockCopy(rawPacket, 0, frame, 6, rawPacket.Length);
			SendTcpFrame(frame);
		}

		public void SendRelayUdp(RouteTarget target, uint targetId, byte[] rawPacket)
		{
			byte[] pkt = new byte[12 + 6 + rawPacket.Length];
			Buffer.BlockCopy(BitConverter.GetBytes(ProtocolConstants.UdpMagic), 0, pkt, 0, 4);
			Buffer.BlockCopy(BitConverter.GetBytes(PlayerId), 0, pkt, 4, 4);
			Buffer.BlockCopy(BitConverter.GetBytes(UdpToken), 0, pkt, 8, 4);
			pkt[12] = (byte)FrameKind.Relay;
			pkt[13] = (byte)target;
			Buffer.BlockCopy(BitConverter.GetBytes(targetId), 0, pkt, 14, 4);
			Buffer.BlockCopy(rawPacket, 0, pkt, 18, rawPacket.Length);
			_udp.Send(pkt, pkt.Length, _udpTarget);
		}

		public (FrameKind kind, byte[] payload) ReadNextTcpFrame()
		{
			byte[] lenBuf = ReadExact(4);
			int len = BitConverter.ToInt32(lenBuf, 0);
			byte[] frame = ReadExact(len);
			return ((FrameKind)frame[0], frame.Skip(1).ToArray());
		}

		public (FrameKind kind, byte[] payload) ReadNextUdpFrame()
		{
			IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
			byte[] frame = _udp.Receive(ref remote);
			return ((FrameKind)frame[0], frame.Skip(1).ToArray());
		}

		public void ReadWelcome()
		{
			var (kind, payload) = ReadNextTcpFrame();
			Assert.Equal(FrameKind.Control, kind);
			using var ms = new MemoryStream(payload);
			using var r = new BinaryReader(ms);
			var op = (ControlOp)r.ReadByte();
			Assert.Equal(ControlOp.S2C_Welcome, op);
			PlayerId = r.ReadUInt32();
			UdpToken = r.ReadUInt32();
			_ = r.ReadUInt16(); // udpPort
			RoomCode = WireIO.ReadUtf8(r);
			_ = r.ReadUInt16(); // maxPlayers
			HostPlayerId = r.ReadUInt32();
			_ = r.ReadBoolean(); // mapRunning
			byte count = r.ReadByte();
			for (int i = 0; i < count; i++)
			{
				uint pid = r.ReadUInt32();
				byte slot = r.ReadByte();
				_ = r.ReadBoolean();
				_ = r.ReadBoolean();
				if (pid == PlayerId) SlotIndex = slot;
			}
		}

		private void SendControl(ControlOp op, Action<BinaryWriter> writeBody)
		{
			using var ms = new MemoryStream();
			using var w = new BinaryWriter(ms);
			w.Write((byte)FrameKind.Control);
			w.Write((byte)op);
			writeBody?.Invoke(w);
			w.Flush();
			SendTcpFrame(ms.ToArray());
		}

		private void SendTcpFrame(byte[] payload)
		{
			byte[] len = BitConverter.GetBytes(payload.Length);
			_stream.Write(len, 0, 4);
			_stream.Write(payload, 0, payload.Length);
			_stream.Flush();
		}

		private byte[] ReadExact(int count)
		{
			byte[] buf = new byte[count];
			int off = 0;
			while (off < count)
			{
				int r = _stream.Read(buf, off, count - off);
				if (r <= 0) throw new EndOfStreamException();
				off += r;
			}
			return buf;
		}

		public void Dispose()
		{
			try { _tcp.Close(); } catch { }
			try { _udp.Close(); } catch { }
		}
	}

	[Collection("PPGT Smoke Tests")]
	public class DedicatedServerIntegrationTests
	{
		private static int GetFreePort()
		{
			var listener = new TcpListener(IPAddress.Loopback, 0);
			listener.Start();
			int port = ((IPEndPoint)listener.LocalEndpoint).Port;
			listener.Stop();
			return port;
		}

		[Fact]
		public async Task RoomLifecycle_Relay_DraggingRelease_And_HostMigration()
		{
			int tcpPort = GetFreePort();
			int udpPort = GetFreePort();
			var config = new ServerConfig
			{
				BindAddress = "127.0.0.1",
				TcpPort = tcpPort,
				UdpPort = udpPort,
				MaxRooms = 8,
				ClientTimeoutSeconds = 10,
				StrictVersionCheck = true
			};

			using var cts = new CancellationTokenSource();
			await using var server = new RelayServer(config);
			Task serverTask = server.RunAsync(cts.Token);
			await Task.Delay(150);

			try
			{
				using var host = new TestClient(tcpPort, udpPort);
				host.SendCreateRoom("1.27", "2.0.0", 4);
				host.ReadWelcome();
				Assert.Equal(host.PlayerId, host.HostPlayerId);
				Assert.Equal((byte)0, host.SlotIndex);
				Assert.False(string.IsNullOrEmpty(host.RoomCode));

				// Version mismatch client is rejected
				using (var badClient = new TestClient(tcpPort, udpPort))
				{
					badClient.SendJoinRoom(host.RoomCode, "0.99", "2.0.0");
					var (k, p) = badClient.ReadNextTcpFrame();
					Assert.Equal(FrameKind.Control, k);
					Assert.Equal(ControlOp.S2C_Error, (ControlOp)p[0]);
				}

				// Valid client joins
				using var client2 = new TestClient(tcpPort, udpPort);
				client2.SendJoinRoom(host.RoomCode, "1.27", "2.0.0");
				client2.ReadWelcome();
				Assert.Equal(host.RoomCode, client2.RoomCode);
				Assert.Equal(host.PlayerId, client2.HostPlayerId);
				Assert.Equal((byte)1, client2.SlotIndex);

				// Host receives S2C_MemberJoined
				var (joinKind, joinPayload) = host.ReadNextTcpFrame();
				Assert.Equal(FrameKind.Control, joinKind);
				Assert.Equal(ControlOp.S2C_MemberJoined, (ControlOp)joinPayload[0]);
				Assert.Equal(client2.PlayerId, BitConverter.ToUInt32(joinPayload, 1));

				// Client2 registers UDP and gets S2C_UdpAck over TCP
				client2.RegisterUdp();
				var (ackKind, ackPayload) = client2.ReadNextTcpFrame();
				Assert.Equal(FrameKind.Control, ackKind);
				Assert.Equal(ControlOp.S2C_UdpAck, (ControlOp)ackPayload[0]);

				// Host sends SpawnObject via TCP -> Client2 receives it via TCP
				byte[] spawnPkt = new byte[8];
				BitConverter.GetBytes((int)PacketType.SpawnObject).CopyTo(spawnPkt, 0);
				BitConverter.GetBytes(12345U).CopyTo(spawnPkt, 4);
				host.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, spawnPkt);

				var (relayKind, relayPayload) = client2.ReadNextTcpFrame();
				Assert.Equal(FrameKind.Relay, relayKind);
				Assert.Equal(host.PlayerId, BitConverter.ToUInt32(relayPayload, 0));
				Assert.Equal((int)PacketType.SpawnObject, BitConverter.ToInt32(relayPayload, 4));
				Assert.Equal(12345U, BitConverter.ToUInt32(relayPayload, 8));

				// Host sends CursorPosition via UDP -> Client2 receives it via UDP
				host.RegisterUdp();
				_ = host.ReadNextTcpFrame(); // S2C_UdpAck
				byte[] cursorPkt = new byte[8];
				BitConverter.GetBytes((int)PacketType.CursorPosition).CopyTo(cursorPkt, 0);
				BitConverter.GetBytes(host.PlayerId).CopyTo(cursorPkt, 4);
				host.SendRelayUdp(RouteTarget.EveryoneExceptSender, 0, cursorPkt);

				var (udpKind, udpPayload) = client2.ReadNextUdpFrame();
				Assert.Equal(FrameKind.Relay, udpKind);
				Assert.Equal((int)PacketType.CursorPosition, BitConverter.ToInt32(udpPayload, 4));

				// Client2 locks object 0x10000007 for dragging, then disconnects abruptly
				byte[] dragStart = new byte[8];
				BitConverter.GetBytes((int)PacketType.StartObjectDragging).CopyTo(dragStart, 0);
				BitConverter.GetBytes(0x10000007U).CopyTo(dragStart, 4);
				client2.SendRelayTcp(RouteTarget.Host, 0, dragStart);

				var (_, dragPayload) = host.ReadNextTcpFrame();
				Assert.Equal((int)PacketType.StartObjectDragging, BitConverter.ToInt32(dragPayload, 4));

				client2.Dispose();

				// Host must automatically receive StopObjectDragging for 0x10000007 and S2C_MemberLeft
				var (relKind, relPayload) = host.ReadNextTcpFrame();
				Assert.Equal(FrameKind.Relay, relKind);
				Assert.Equal((int)PacketType.StopObjectDragging, BitConverter.ToInt32(relPayload, 4));
				Assert.Equal(0x10000007U, BitConverter.ToUInt32(relPayload, 8));

				var (leftKind, leftPayload) = host.ReadNextTcpFrame();
				Assert.Equal(FrameKind.Control, leftKind);
				Assert.Equal(ControlOp.S2C_MemberLeft, (ControlOp)leftPayload[0]);

				// Host migration test: Client3 joins, then original Host disconnects -> Client3 becomes Host
				using var client3 = new TestClient(tcpPort, udpPort);
				client3.SendJoinRoom(host.RoomCode, "1.27", "2.0.0");
				client3.ReadWelcome();
				_ = host.ReadNextTcpFrame(); // S2C_MemberJoined

				host.Dispose();

				var (lKind, lPay) = client3.ReadNextTcpFrame();
				Assert.Equal(FrameKind.Control, lKind);
				Assert.Equal(ControlOp.S2C_MemberLeft, (ControlOp)lPay[0]);
				uint newHostInLeft = BitConverter.ToUInt32(lPay, 5);
				Assert.Equal(client3.PlayerId, newHostInLeft);

				var (hcKind, hcPay) = client3.ReadNextTcpFrame();
				Assert.Equal(FrameKind.Control, hcKind);
				Assert.Equal(ControlOp.S2C_HostChanged, (ControlOp)hcPay[0]);
				Assert.Equal(client3.PlayerId, BitConverter.ToUInt32(hcPay, 1));
			}
			finally
			{
				cts.Cancel();
				await serverTask;
			}
		}

		[Fact]
		public void Protocol_PacketType_Has78Entries()
		{
			Assert.Equal(78, Enum.GetValues(typeof(PacketType)).Length);
		}
	}

	[Collection("PPGT Smoke Tests")]
	public class ModStructureTests
	{
		private static string ModRoot => Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ".."));

		[Fact]
		public void CoreModFiles_Exist()
		{
			Assert.True(File.Exists(Path.Combine(ModRoot, "mod.json")), "mod.json missing");
			Assert.True(File.Exists(Path.Combine(ModRoot, "Mod.cs")), "Mod.cs missing");
			Assert.True(File.Exists(Path.Combine(ModRoot, "PPGT.dll")), "PPGT.dll missing");
			Assert.True(File.Exists(Path.Combine(ModRoot, "libs", "0Harmony.dll")), "libs/0Harmony.dll missing");
			Assert.True(File.Exists(Path.Combine(ModRoot, "Shared", "Protocol.cs")), "Shared/Protocol.cs missing");
			Assert.True(File.Exists(Path.Combine(ModRoot, "build.ps1")), "build.ps1 missing");
		}

		[Fact]
		public void ModCs_LoadsCleanDllsWithoutSteamHotfix()
		{
			string modCs = File.ReadAllText(Path.Combine(ModRoot, "Mod.cs"));
			Assert.Contains("0Harmony.dll", modCs);
			Assert.Contains("PPGT.dll", modCs);
			Assert.DoesNotContain("PPGTHotfix", modCs);
			Assert.DoesNotContain("SteamNetworking", modCs);
		}
	}
}
