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
		private readonly Dictionary<uint, byte[]> _coalescedTransformSync = new Dictionary<uint, byte[]>(128);
		private readonly List<uint> _coalescedTransformOrder = new List<uint>(128);
		private readonly Dictionary<uint, byte[]> _coalescedScaleSync = new Dictionary<uint, byte[]>(64);
		private readonly List<uint> _coalescedScaleOrder = new List<uint>(64);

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
			_coalescedTransformSync.Clear();
			_coalescedTransformOrder.Clear();
			_coalescedScaleSync.Clear();
			_coalescedScaleOrder.Clear();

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
							if (pType == PacketType.TransformSync)
							{
								uint objId = BitConverter.ToUInt32(rawBytes, 4);
								if (!_coalescedTransformSync.ContainsKey(objId))
								{
									_coalescedTransformOrder.Add(objId);
								}
								_coalescedTransformSync[objId] = rawBytes;
								return;
							}
							if (pType == PacketType.TransformScaleSync)
							{
								uint objId = BitConverter.ToUInt32(rawBytes, 4);
								if (!_coalescedScaleSync.ContainsKey(objId))
								{
									_coalescedScaleOrder.Add(objId);
								}
								_coalescedScaleSync[objId] = rawBytes;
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

			FlushCoalesced(PacketType.RigidbodySync, _coalescedOrder, _coalescedRigidbodySync);
			FlushCoalesced(PacketType.TransformSync, _coalescedTransformOrder, _coalescedTransformSync);
			FlushCoalesced(PacketType.TransformScaleSync, _coalescedScaleOrder, _coalescedScaleSync);
		}

		private static void FlushCoalesced(PacketType type, List<uint> order, Dictionary<uint, byte[]> map)
		{
			if (order.Count == 0)
			{
				return;
			}
			if (PacketHandler.Receivers.TryGetValue(type, out PacketHandler handler))
			{
				for (int i = 0; i < order.Count; i++)
				{
					try
					{
						Packet packet = new Packet(map[order[i]]);
						handler.Handle(packet);
						PacketCounter.IncrementIncomingPackets();
					}
					catch (Exception ex)
					{
						ModUtils.Log("Coalesced {0} handling error: {1}", type, ex);
					}
				}
			}
			map.Clear();
			order.Clear();
		}
	}
}
