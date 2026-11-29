using System;
using PPGT.LobbySystem;
using PPGT.Network;
using PPGT.Protocol;
using UnityEngine;

namespace PPGT.PacketSystem
{
	internal class PacketListener : MonoBehaviour
	{
		private float _telemetryTimer;

		internal static void Start()
		{
			UnityEngine.Object.DontDestroyOnLoad(new GameObject("PacketListener", new Type[] { typeof(PacketListener) }));
			ModUtils.Log("Packet listener started!", Array.Empty<object>());
		}

		private void Update()
		{
			if (LobbyManager.LobbyIsExists)
			{
				PPGT.Syncing.IslandAuthority.TickTelemetry();
				_telemetryTimer += Time.unscaledDeltaTime;
				if (_telemetryTimer >= 10f)
				{
					_telemetryTimer = 0f;
					ModUtils.Log("[SYNC] room={0} me={1}(slot={2}) host={3} isHost={4} peers={5} udp={6} rtt={7}ms uniqueObjs={8}",
						LobbyManager.RoomCode,
						LobbyManager.MyPlayerId,
						LobbyManager.MySlot,
						LobbyManager.HostPlayerId,
						LobbyManager.IsHost,
						LobbyManager.OtherMembers.Count,
						NetworkClient.IsUdpActive,
						NetworkClient.PingMs,
						UniqueObject.Base != null ? UniqueObject.Base.Count : 0);
				}
			}
			NetworkClient.DrainEvents(
				onControl: (op, data) =>
				{
					try
					{
						LobbyManager.HandleControlEvent(op, data);
					}
					catch (Exception ex)
					{
						ModUtils.Log("Control event error ({0}): {1}", op, ex);
					}
				},
				onRelay: (senderId, rawBytes) =>
				{
					try
					{
						Packet packet = new Packet(rawBytes);
						PacketHandler handler;
						if (PacketHandler.Receivers.TryGetValue(packet.Type, out handler))
						{
							handler.Handle(packet);
							PacketCounter.IncrementIncomingPackets();
						}
					}
					catch (Exception ex)
					{
						ModUtils.Log("Packet handling error from player {0}: {1}", senderId, ex);
					}
				},
				onDisconnected: reason =>
				{
					LobbyManager.HandleUnexpectedDisconnect(reason);
				}
			);
		}
	}
}
