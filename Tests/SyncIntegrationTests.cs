using System;
using System.Collections.Generic;
using System.IO;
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
	[Collection("PPGT Smoke Tests")]
	public class SyncIntegrationTests
	{
		private static int GetFreePort()
		{
			var listener = new TcpListener(IPAddress.Loopback, 0);
			listener.Start();
			int port = ((IPEndPoint)listener.LocalEndpoint).Port;
			listener.Stop();
			return port;
		}

		private static byte[] BuildPacket(int packetType, Action<BinaryWriter> writeBody)
		{
			using var ms = new MemoryStream();
			using var w = new BinaryWriter(ms);
			w.Write(packetType);
			writeBody(w);
			w.Flush();
			return ms.ToArray();
		}

		private static (uint senderId, int packetType, byte[] body) ParseRelay(byte[] relayPayload)
		{
			uint senderId = BitConverter.ToUInt32(relayPayload, 0);
			int packetType = BitConverter.ToInt32(relayPayload, 4);
			byte[] body = new byte[relayPayload.Length - 8];
			Buffer.BlockCopy(relayPayload, 8, body, 0, body.Length);
			return (senderId, packetType, body);
		}

		private static (FrameKind kind, byte[] payload) ReadNextRelayTcp(TestClient client)
		{
			while (true)
			{
				var (kind, payload) = client.ReadNextTcpFrame();
				if (kind == FrameKind.Relay)
				{
					return (kind, payload);
				}
			}
		}

		[Fact]
		public async Task ActivationSync_OnceAndContinuous_DeliveredAcrossClientsInOrder()
		{
			int tcpPort = GetFreePort();
			int udpPort = GetFreePort();
			var config = new ServerConfig { BindAddress = "127.0.0.1", TcpPort = tcpPort, UdpPort = udpPort, StrictVersionCheck = true };

			using var cts = new CancellationTokenSource();
			await using var server = new RelayServer(config);
			_ = server.RunAsync(cts.Token);
			await Task.Delay(150);

			try
			{
				using var host = new TestClient(tcpPort, udpPort);
				host.SendCreateRoom("1.28", "2.0.0", 4);
				host.ReadWelcome();

				using var c2 = new TestClient(tcpPort, udpPort);
				c2.SendJoinRoom(host.RoomCode, "1.28", "2.0.0");
				c2.ReadWelcome();

				using var c3 = new TestClient(tcpPort, udpPort);
				c3.SendJoinRoom(host.RoomCode, "1.28", "2.0.0");
				c3.ReadWelcome();

				const uint gunId = 5001U;
				const ushort fireChannel = 2;

				// 1. Single activation (e.g. gunshot / button trigger) from Client2 -> Host & Client3
				byte[] useOnce = BuildPacket((int)PacketType.ObjectUse, w =>
				{
					w.Write(gunId);
					w.Write(fireChannel);
				});
				c2.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, useOnce);

				foreach (var receiver in new[] { host, c3 })
				{
					var (_, payload) = ReadNextRelayTcp(receiver);
					var (sender, pType, body) = ParseRelay(payload);
					Assert.Equal(c2.PlayerId, sender);
					Assert.Equal((int)PacketType.ObjectUse, pType);
					Assert.Equal(gunId, BitConverter.ToUInt32(body, 0));
					Assert.Equal(fireChannel, BitConverter.ToUInt16(body, 4));
				}

				// 2. Continuous activation Start -> Stop from Host -> Client2 & Client3
				const uint thrusterId = 5002U;
				byte[] contStart = BuildPacket((int)PacketType.ObjectUseContinuousStart, w =>
				{
					w.Write(thrusterId);
					w.Write((ushort)0);
				});
				byte[] contStop = BuildPacket((int)PacketType.ObjectUseContinuousStop, w =>
				{
					w.Write(thrusterId);
				});

				host.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, contStart);
				host.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, contStop);

				foreach (var receiver in new[] { c2, c3 })
				{
					var (_, p1) = ReadNextRelayTcp(receiver);
					var (s1, t1, b1) = ParseRelay(p1);
					Assert.Equal(host.PlayerId, s1);
					Assert.Equal((int)PacketType.ObjectUseContinuousStart, t1);
					Assert.Equal(thrusterId, BitConverter.ToUInt32(b1, 0));

					var (_, p2) = ReadNextRelayTcp(receiver);
					var (s2, t2, b2) = ParseRelay(p2);
					Assert.Equal(host.PlayerId, s2);
					Assert.Equal((int)PacketType.ObjectUseContinuousStop, t2);
					Assert.Equal(thrusterId, BitConverter.ToUInt32(b2, 0));
				}
			}
			finally
			{
				cts.Cancel();
			}
		}

		[Fact]
		public async Task MovementAndFlight_RigidbodySyncTrajectory_And_PausedTransformSync()
		{
			int tcpPort = GetFreePort();
			int udpPort = GetFreePort();
			var config = new ServerConfig { BindAddress = "127.0.0.1", TcpPort = tcpPort, UdpPort = udpPort, StrictVersionCheck = true };

			using var cts = new CancellationTokenSource();
			await using var server = new RelayServer(config);
			_ = server.RunAsync(cts.Token);
			await Task.Delay(150);

			try
			{
				using var host = new TestClient(tcpPort, udpPort);
				host.SendCreateRoom("1.28", "2.0.0", 4);
				host.ReadWelcome();
				host.RegisterUdp();
				_ = host.ReadNextTcpFrame(); // S2C_UdpAck

				using var c2 = new TestClient(tcpPort, udpPort);
				c2.SendJoinRoom(host.RoomCode, "1.28", "2.0.0");
				c2.ReadWelcome();
				c2.RegisterUdp();
				_ = c2.ReadNextTcpFrame(); // S2C_UdpAck

				const uint projectileObjId = 7001U;
				const float dt = 0.05f; // 20 Hz
				const float g = 9.81f;
				const float v0x = 12.5f;
				const float v0y = 8.0f;

				// Simulate 10-frame flight trajectory over UDP (RigidbodySync)
				var expectedFrames = new List<(float x, float y, float vx, float vy, float rot, float angVel)>();
				for (int step = 0; step < 10; step++)
				{
					float t = step * dt;
					float x = v0x * t;
					float y = v0y * t - 0.5f * g * t * t;
					float vx = v0x;
					float vy = v0y - g * t;
					float rot = (step * 18.0f) % 360.0f;
					float angVel = 360.0f;
					expectedFrames.Add((x, y, vx, vy, rot, angVel));

					byte[] rbPkt = BuildPacket((int)PacketType.RigidbodySync, w =>
					{
						w.Write(projectileObjId);
						w.Write(x);
						w.Write(y);
						w.Write(vx);
						w.Write(vy);
						w.Write(rot);
						w.Write(angVel);
					});
					host.SendRelayUdp(RouteTarget.EveryoneExceptSender, 0, rbPkt);
					await Task.Delay(5);
				}

				for (int step = 0; step < expectedFrames.Count; step++)
				{
					var (kind, udpPayload) = c2.ReadNextUdpFrame();
					Assert.Equal(FrameKind.Relay, kind);
					var (sender, pType, body) = ParseRelay(udpPayload);
					Assert.Equal(host.PlayerId, sender);
					Assert.Equal((int)PacketType.RigidbodySync, pType);
					Assert.Equal(projectileObjId, BitConverter.ToUInt32(body, 0));

					float rx = BitConverter.ToSingle(body, 4);
					float ry = BitConverter.ToSingle(body, 8);
					float rvx = BitConverter.ToSingle(body, 12);
					float rvy = BitConverter.ToSingle(body, 16);
					float rrot = BitConverter.ToSingle(body, 20);
					float rang = BitConverter.ToSingle(body, 24);

					var exp = expectedFrames[step];
					Assert.Equal(exp.x, rx, 4);
					Assert.Equal(exp.y, ry, 4);
					Assert.Equal(exp.vx, rvx, 4);
					Assert.Equal(exp.vy, rvy, 4);
					Assert.Equal(exp.rot, rrot, 4);
					Assert.Equal(exp.angVel, rang, 4);
				}

				// Paused movement via TransformSync over reliable TCP
				byte[] txPkt = BuildPacket((int)PacketType.TransformSync, w =>
				{
					w.Write(projectileObjId);
					w.Write(42.25f);
					w.Write(-3.75f);
					w.Write(135.5f);
				});
				host.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, txPkt);

				var (_, txPayload) = ReadNextRelayTcp(c2);
				var (_, txType, txBody) = ParseRelay(txPayload);
				Assert.Equal((int)PacketType.TransformSync, txType);
				Assert.Equal(projectileObjId, BitConverter.ToUInt32(txBody, 0));
				Assert.Equal(42.25f, BitConverter.ToSingle(txBody, 4), 4);
				Assert.Equal(-3.75f, BitConverter.ToSingle(txBody, 8), 4);
				Assert.Equal(135.5f, BitConverter.ToSingle(txBody, 12), 4);
			}
			finally
			{
				cts.Cancel();
			}
		}

		[Fact]
		public async Task ItemPositionVerification_MultiClient_DragOwnership_And_FreezeState()
		{
			int tcpPort = GetFreePort();
			int udpPort = GetFreePort();
			var config = new ServerConfig { BindAddress = "127.0.0.1", TcpPort = tcpPort, UdpPort = udpPort, StrictVersionCheck = true };

			using var cts = new CancellationTokenSource();
			await using var server = new RelayServer(config);
			_ = server.RunAsync(cts.Token);
			await Task.Delay(150);

			try
			{
				using var host = new TestClient(tcpPort, udpPort);
				host.SendCreateRoom("1.28", "2.0.0", 4);
				host.ReadWelcome();

				using var c2 = new TestClient(tcpPort, udpPort);
				c2.SendJoinRoom(host.RoomCode, "1.28", "2.0.0");
				c2.ReadWelcome();

				using var c3 = new TestClient(tcpPort, udpPort);
				c3.SendJoinRoom(host.RoomCode, "1.28", "2.0.0");
				c3.ReadWelcome();

				const uint itemId = 9001U;

				// Client2 grabs object -> moves -> scales -> freezes -> drops
				c2.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, BuildPacket((int)PacketType.StartObjectDragging, w => w.Write(itemId)));
				c2.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, BuildPacket((int)PacketType.TransformSync, w =>
				{
					w.Write(itemId);
					w.Write(15.5f);
					w.Write(7.25f);
					w.Write(90.0f);
				}));
				c2.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, BuildPacket((int)PacketType.TransformScaleSync, w =>
				{
					w.Write(itemId);
					w.Write(1.5f);
					w.Write(2.0f);
				}));
				c2.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, BuildPacket((int)PacketType.ObjectFreeze, w => w.Write(itemId)));
				c2.SendRelayTcp(RouteTarget.EveryoneExceptSender, 0, BuildPacket((int)PacketType.StopObjectDragging, w => w.Write(itemId)));

				// Verify Host and Client3 converge to identical final item position, scale, freeze, and release state
				foreach (var peer in new[] { host, c3 })
				{
					bool dragging = false;
					bool frozen = false;
					float posX = 0f, posY = 0f, rot = 0f;
					float scaleX = 1f, scaleY = 1f;

					for (int i = 0; i < 5; i++)
					{
						var (_, payload) = ReadNextRelayTcp(peer);
						var (sender, pType, body) = ParseRelay(payload);
						Assert.Equal(c2.PlayerId, sender);
						Assert.Equal(itemId, BitConverter.ToUInt32(body, 0));

						switch ((PacketType)pType)
						{
							case PacketType.StartObjectDragging: dragging = true; break;
							case PacketType.StopObjectDragging: dragging = false; break;
							case PacketType.ObjectFreeze: frozen = true; break;
							case PacketType.TransformSync:
								posX = BitConverter.ToSingle(body, 4);
								posY = BitConverter.ToSingle(body, 8);
								rot = BitConverter.ToSingle(body, 12);
								break;
							case PacketType.TransformScaleSync:
								scaleX = BitConverter.ToSingle(body, 4);
								scaleY = BitConverter.ToSingle(body, 8);
								break;
						}
					}

					Assert.False(dragging);
					Assert.True(frozen);
					Assert.Equal(15.5f, posX, 4);
					Assert.Equal(7.25f, posY, 4);
					Assert.Equal(90.0f, rot, 4);
					Assert.Equal(1.5f, scaleX, 4);
					Assert.Equal(2.0f, scaleY, 4);
				}
			}
			finally
			{
				cts.Cancel();
			}
		}

		private static (uint ownerId, uint epoch, uint[] objectIds) ReadNextIslandAuthority(TestClient client)
		{
			while (true)
			{
				var (kind, payload) = client.ReadNextTcpFrame();
				if (kind != FrameKind.Control) continue;
				using var ms = new MemoryStream(payload);
				using var r = new BinaryReader(ms);
				var op = (ControlOp)r.ReadByte();
				if (op == ControlOp.S2C_IslandAuthority)
				{
					uint owner = r.ReadUInt32();
					uint epoch = r.ReadUInt32();
					ushort count = r.ReadUInt16();
					uint[] ids = new uint[count];
					for (int i = 0; i < count; i++) ids[i] = r.ReadUInt32();
					return (owner, epoch, ids);
				}
			}
		}

		[Fact]
		public async Task SixPlayerRoom_AndFpsStabilityBalancer_AssignsToBestStableClient()
		{
			int tcpPort = GetFreePort();
			int udpPort = GetFreePort();
			var config = new ServerConfig { BindAddress = "127.0.0.1", TcpPort = tcpPort, UdpPort = udpPort, StrictVersionCheck = true };

			using var cts = new CancellationTokenSource();
			await using var server = new RelayServer(config);
			_ = server.RunAsync(cts.Token);
			await Task.Delay(150);

			try
			{
				var clients = new List<TestClient>();
				var host = new TestClient(tcpPort, udpPort);
				host.SendCreateRoom("1.28", "2.0.0", 6);
				host.ReadWelcome();
				clients.Add(host);

				for (int i = 1; i < 6; i++)
				{
					var c = new TestClient(tcpPort, udpPort);
					c.SendJoinRoom(host.RoomCode, "1.28", "2.0.0");
					c.ReadWelcome();
					clients.Add(c);
				}

				// Client 0 (host): weak 35 FPS
				clients[0].SendControl(ControlOp.C2S_ClientTelemetry, w => { w.Write(35f); w.Write(2f); w.Write((ushort)0); w.Write((ushort)10); });
				// Client 1: high 120 FPS but unstable (jitter=50)
				clients[1].SendControl(ControlOp.C2S_ClientTelemetry, w => { w.Write(120f); w.Write(50f); w.Write((ushort)0); w.Write((ushort)10); });
				// Client 2: stable 95 FPS (jitter=1.5) -> should win!
				clients[2].SendControl(ControlOp.C2S_ClientTelemetry, w => { w.Write(95f); w.Write(1.5f); w.Write((ushort)0); w.Write((ushort)10); });
				await Task.Delay(100);

				// Weak host spawns object 9001 with assignToBestIfUnowned=true
				clients[0].SendControl(ControlOp.C2S_ClaimIsland, w =>
				{
					w.Write(0U);
					w.Write(true);
					w.Write((ushort)1);
					w.Write(9001U);
				});

				var (ownerId, epoch1, ids) = ReadNextIslandAuthority(clients[2]);
				Assert.Equal(clients[2].PlayerId, ownerId);
				Assert.True(epoch1 > 1U);
				Assert.Equal(new[] { 9001U }, ids);

				// Drain epoch1 broadcast on clients[0] before checking epoch2
				var (c0Owner1, c0Epoch1, _) = ReadNextIslandAuthority(clients[0]);
				Assert.Equal(clients[2].PlayerId, c0Owner1);
				Assert.Equal(epoch1, c0Epoch1);

				// Stale epoch claim from client 1 (expectedEpoch = epoch1 - 1) must be rejected;
				// valid claim from client 3 with expectedEpoch = epoch1 must succeed with epoch2 > epoch1
				clients[1].SendControl(ControlOp.C2S_ClaimIsland, w =>
				{
					w.Write(epoch1 - 1);
					w.Write(false);
					w.Write((ushort)1);
					w.Write(9001U);
				});
				clients[3].SendControl(ControlOp.C2S_ClaimIsland, w =>
				{
					w.Write(epoch1);
					w.Write(false);
					w.Write((ushort)1);
					w.Write(9001U);
				});

				var (owner2, epoch2, _) = ReadNextIslandAuthority(clients[0]);
				Assert.Equal(clients[3].PlayerId, owner2);
				Assert.True(epoch2 > epoch1);

				// Drain epoch2 on clients[2] before disconnect redistribution check
				var (c2Owner2, c2Epoch2, _) = ReadNextIslandAuthority(clients[2]);
				Assert.Equal(clients[3].PlayerId, c2Owner2);
				Assert.Equal(epoch2, c2Epoch2);

				// Disconnect owner (client 3) -> server redistributes 9001 to best remaining healthy client (client 2)
				clients[3].Dispose();
				var (owner3, epoch3, reassigned) = ReadNextIslandAuthority(clients[2]);
				Assert.Equal(clients[2].PlayerId, owner3);
				Assert.True(epoch3 > epoch2);
				Assert.Equal(new[] { 9001U }, reassigned);

				foreach (var c in clients)
				{
					try { c.Dispose(); } catch { }
				}
			}
			finally
			{
				cts.Cancel();
			}
		}
	}
}
