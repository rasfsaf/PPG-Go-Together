using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.Network;
using PPGT.Protocol;
using UnityEngine;

namespace PPGT.PacketSystem
{
	internal class PacketListener : MonoBehaviour
	{
		private float _telemetryTimer;
		private readonly Dictionary<uint, byte[]> _coalescedRigidbodySync = new Dictionary<uint, byte[]>(256);
		private readonly List<uint> _coalescedOrder = new List<uint>(256);

		internal static void Start()
		{
			UnityEngine.Object.DontDestroyOnLoad(new GameObject("PacketListener", new Type[] { typeof(PacketListener) }));
			ModUtils.Log("Packet listener started!", Array.Empty<object>());
		}

		private void Update()
		{
			if (LobbyManager.LobbyIsExists)
			{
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
			_coalescedRigidbodySync.Clear();
			_coalescedOrder.Clear();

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
						if (rawBytes != null && rawBytes.Length >= 8)
						{
							PacketType pType = (PacketType)BitConverter.ToInt32(rawBytes, 0);
							if (pType == PacketType.RigidbodySync)
							{
								uint objId = BitConverter.ToUInt32(rawBytes, 4);
								if (!_coalescedRigidbodySync.ContainsKey(objId))
								{
									_coalescedOrder.Add(objId);
								}
								_coalescedRigidbodySync[objId] = rawBytes;
								return;
							}
						}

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

			if (_coalescedOrder.Count > 0 && PacketHandler.Receivers.TryGetValue(PacketType.RigidbodySync, out PacketHandler rbHandler))
			{
				for (int i = 0; i < _coalescedOrder.Count; i++)
				{
					try
					{
						byte[] rawBytes = _coalescedRigidbodySync[_coalescedOrder[i]];
						Packet packet = new Packet(rawBytes);
						rbHandler.Handle(packet);
						PacketCounter.IncrementIncomingPackets();
					}
					catch (Exception ex)
					{
						ModUtils.Log("Coalesced RigidbodySync handling error: {0}", ex);
					}
				}
				_coalescedRigidbodySync.Clear();
				_coalescedOrder.Clear();
			}
		}
	}
}
