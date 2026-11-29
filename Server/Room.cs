using PPGT.PacketSystem;
using PPGT.Protocol;

namespace PPGT.Server;

public sealed class Room
{
	private readonly object _sync = new object();
	private readonly ClientSession?[] _slots = new ClientSession?[ProtocolConstants.MaxPlayersLimit];
	private readonly Dictionary<uint, uint> _objectLocks = new Dictionary<uint, uint>();
	private readonly Dictionary<uint, (uint OwnerId, uint Epoch)> _objectOwners = new Dictionary<uint, (uint, uint)>();
	private uint _globalEpoch = 1;
	private DateTime _lastRebalanceUtc = DateTime.MinValue;
	private long _claimsAccepted;
	private long _claimsRejectedStale;
	private long _rebalancesCount;

	public string RoomCode { get; }
	public ushort MaxPlayers { get; }
	public string GameVersion { get; }
	public string ModVersion { get; }
	public uint HostPlayerId { get; private set; }
	public bool MapIsRunning { get; private set; }

	public Room(string roomCode, ushort maxPlayers, string gameVersion, string modVersion, ClientSession host)
	{
		RoomCode = roomCode;
		MaxPlayers = Math.Clamp(maxPlayers, (ushort)2, (ushort)ProtocolConstants.MaxPlayersLimit);
		GameVersion = gameVersion;
		ModVersion = modVersion;
		HostPlayerId = host.PlayerId;

		_slots[0] = host;
		host.CurrentRoom = this;
		host.SlotIndex = 0;
		host.IsInitialized = true;
		host.IsLoaded = false;
	}

	public bool TryJoin(ClientSession client, out byte assignedSlot, out string? error)
	{
		lock (_sync)
		{
			if (MapIsRunning)
			{
				assignedSlot = 0;
				error = "The map is already running.";
				return false;
			}

			int freeSlot = -1;
			for (int i = 0; i < MaxPlayers; i++)
			{
				if (_slots[i] == null)
				{
					freeSlot = i;
					break;
				}
			}

			if (freeSlot == -1)
			{
				assignedSlot = 0;
				error = "The room is full.";
				return false;
			}

			assignedSlot = (byte)freeSlot;
			_slots[freeSlot] = client;
			client.CurrentRoom = this;
			client.SlotIndex = assignedSlot;
			client.IsInitialized = false;
			client.IsLoaded = false;
			error = null;
			return true;
		}
	}

	public RoomMemberInfo[] GetMembersSnapshot()
	{
		lock (_sync)
		{
			List<RoomMemberInfo> list = new List<RoomMemberInfo>();
			for (int i = 0; i < MaxPlayers; i++)
			{
				ClientSession? s = _slots[i];
				if (s != null)
				{
					list.Add(new RoomMemberInfo
					{
						PlayerId = s.PlayerId,
						SlotIndex = s.SlotIndex,
						IsInitialized = s.IsInitialized,
						IsLoaded = s.IsLoaded
					});
				}
			}
			return list.ToArray();
		}
	}

	public ClientSession[] GetOtherMembers(uint excludePlayerId)
	{
		lock (_sync)
		{
			List<ClientSession> list = new List<ClientSession>();
			for (int i = 0; i < MaxPlayers; i++)
			{
				ClientSession? s = _slots[i];
				if (s != null && s.PlayerId != excludePlayerId)
				{
					list.Add(s);
				}
			}
			return list.ToArray();
		}
	}

	public ClientSession? FindMember(uint playerId)
	{
		lock (_sync)
		{
			for (int i = 0; i < MaxPlayers; i++)
			{
				ClientSession? s = _slots[i];
				if (s != null && s.PlayerId == playerId)
				{
					return s;
				}
			}
			return null;
		}
	}

	public void SetMapRunning(uint requesterId, bool running)
	{
		lock (_sync)
		{
			if (requesterId != HostPlayerId)
			{
				return;
			}
			MapIsRunning = running;
			if (!running)
			{
				for (int i = 0; i < MaxPlayers; i++)
				{
					if (_slots[i] != null)
					{
						_slots[i]!.IsLoaded = false;
					}
				}
				_objectLocks.Clear();
				_objectOwners.Clear();
			}
		}
	}

	public bool RemoveMember(ClientSession client, out uint newHostPlayerId, out List<uint> releasedObjects)
	{
		releasedObjects = new List<uint>();
		lock (_sync)
		{
			for (int i = 0; i < MaxPlayers; i++)
			{
				if (_slots[i] == client)
				{
					_slots[i] = null;
					break;
				}
			}
			client.CurrentRoom = null;

			foreach (KeyValuePair<uint, uint> kv in _objectLocks)
			{
				if (kv.Value == client.PlayerId)
				{
					releasedObjects.Add(kv.Key);
				}
			}
			foreach (uint objId in releasedObjects)
			{
				_objectLocks.Remove(objId);
			}

			ClientSession? firstRemaining = null;
			for (int i = 0; i < MaxPlayers; i++)
			{
				if (_slots[i] != null)
				{
					firstRemaining = _slots[i];
					break;
				}
			}

			if (firstRemaining == null)
			{
				HostPlayerId = 0;
				newHostPlayerId = 0;
				return true; // room is empty
			}

			if (HostPlayerId == client.PlayerId)
			{
				HostPlayerId = firstRemaining.PlayerId;
				_objectLocks.Clear();
			}

			newHostPlayerId = HostPlayerId;
			return false;
		}
	}

	public (uint NewOwnerId, uint NewEpoch, uint[] ReassignedObjectIds) ReassignOwnedObjectsOnLeave(uint departedPlayerId)
	{
		lock (_sync)
		{
			List<uint> owned = new List<uint>();
			foreach (KeyValuePair<uint, (uint OwnerId, uint Epoch)> kv in _objectOwners)
			{
				if (kv.Value.OwnerId == departedPlayerId)
				{
					owned.Add(kv.Key);
				}
			}
			if (owned.Count == 0)
			{
				return (0, 0, Array.Empty<uint>());
			}

			ClientSession? best = PickBestComputeSessionNoLock(departedPlayerId);
			uint newOwner = best?.PlayerId ?? HostPlayerId;
			if (newOwner == 0)
			{
				return (0, 0, Array.Empty<uint>());
			}

			uint epoch = ++_globalEpoch;
			foreach (uint id in owned)
			{
				_objectOwners[id] = (newOwner, epoch);
			}
			return (newOwner, epoch, owned.ToArray());
		}
	}

	public bool TryClaimObjects(uint requesterId, uint[] objectIds, uint expectedEpoch, bool assignToBestIfUnowned, out uint assignedOwner, out uint newEpoch)
	{
		lock (_sync)
		{
			if (objectIds.Length == 0 || FindMemberNoLock(requesterId) == null)
			{
				assignedOwner = 0;
				newEpoch = 0;
				return false;
			}

			// Epoch check: reject stale claims if any object already moved to a newer epoch
			foreach (uint id in objectIds)
			{
				if (_objectOwners.TryGetValue(id, out var existing))
				{
					if (expectedEpoch == 0 || existing.Epoch > expectedEpoch)
					{
						_claimsRejectedStale++;
						assignedOwner = existing.OwnerId;
						newEpoch = existing.Epoch;
						return false;
					}
				}
			}

			uint targetOwner = requesterId;
			if (assignToBestIfUnowned)
			{
				ClientSession? best = PickBestComputeSessionNoLock(0);
				if (best != null && best.ComputeBalancerScore() > 0f)
				{
					targetOwner = best.PlayerId;
				}
			}

			newEpoch = ++_globalEpoch;
			_claimsAccepted++;
			assignedOwner = targetOwner;
			foreach (uint id in objectIds)
			{
				_objectOwners[id] = (targetOwner, newEpoch);
			}
			return true;
		}
	}

	public List<(uint PlayerId, float Score)> GetBalancerScoresSnapshot()
	{
		lock (_sync)
		{
			List<(uint, float)> scores = new List<(uint, float)>();
			for (int i = 0; i < MaxPlayers; i++)
			{
				ClientSession? s = _slots[i];
				if (s != null)
				{
					scores.Add((s.PlayerId, s.ComputeBalancerScore()));
				}
			}
			return scores;
		}
	}

	public bool TryRebalance(out uint newOwnerId, out uint newEpoch, out uint[] movedObjectIds)
	{
		newOwnerId = 0;
		newEpoch = 0;
		movedObjectIds = Array.Empty<uint>();

		lock (_sync)
		{
			DateTime now = DateTime.UtcNow;
			if ((now - _lastRebalanceUtc).TotalSeconds < 3.0)
			{
				return false;
			}

			ClientSession? best = PickBestComputeSessionNoLock(0);
			if (best == null || best.ComputeBalancerScore() <= 0f)
			{
				return false;
			}

			float bestScore = best.ComputeBalancerScore();
			uint overloadedOwner = 0;

			for (int i = 0; i < MaxPlayers; i++)
			{
				ClientSession? s = _slots[i];
				if (s == null || s.PlayerId == best.PlayerId || !s.HasTelemetry)
				{
					continue;
				}
				float score = s.ComputeBalancerScore();
				bool weakOrLagging = s.EmaFps < 45f;
				bool significantGap = s.EmaFps < 55f && bestScore > score * 1.30f;
				if (weakOrLagging || significantGap)
				{
					overloadedOwner = s.PlayerId;
					break;
				}
			}

			if (overloadedOwner == 0)
			{
				return false;
			}

			List<uint> candidates = new List<uint>();
			foreach (KeyValuePair<uint, (uint OwnerId, uint Epoch)> kv in _objectOwners)
			{
				if (kv.Value.OwnerId == overloadedOwner && !_objectLocks.ContainsKey(kv.Key))
				{
					candidates.Add(kv.Key);
					if (candidates.Count >= 64)
					{
						break;
					}
				}
			}

			if (candidates.Count == 0)
			{
				return false;
			}

			_lastRebalanceUtc = now;
			_rebalancesCount++;
			newOwnerId = best.PlayerId;
			newEpoch = ++_globalEpoch;
			movedObjectIds = candidates.ToArray();
			foreach (uint id in movedObjectIds)
			{
				_objectOwners[id] = (newOwnerId, newEpoch);
			}
			return true;
		}
	}

	private ClientSession? PickBestComputeSessionNoLock(uint excludePlayerId)
	{
		ClientSession? best = null;
		float bestScore = -1f;
		for (int i = 0; i < MaxPlayers; i++)
		{
			ClientSession? s = _slots[i];
			if (s == null || s.PlayerId == excludePlayerId)
			{
				continue;
			}
			float score = s.ComputeBalancerScore();
			if (score > bestScore || (Math.Abs(score - bestScore) < 0.001f && best != null && s.PlayerId < best.PlayerId))
			{
				bestScore = score;
				best = s;
			}
		}
		return best;
	}

	public string FormatStatsLine()
	{
		lock (_sync)
		{
			int playerCount = 0;
			var peers = new List<string>();
			for (int i = 0; i < MaxPlayers; i++)
			{
				ClientSession? s = _slots[i];
				if (s == null) continue;
				playerCount++;
				string tel = s.HasTelemetry
					? $"fps={s.EmaFps:F1},jit={s.FpsJitter:F1},bodies={s.ActiveBodies},rtt={s.RttMs}ms,score={s.ComputeBalancerScore():F1}"
					: $"no-tel,score={s.ComputeBalancerScore():F1}";
				peers.Add($"p{s.PlayerId}({tel})");
			}
			return $"[STATS] room={RoomCode} players={playerCount}/{MaxPlayers} owned={_objectOwners.Count} epoch={_globalEpoch} claims={_claimsAccepted} stale={_claimsRejectedStale} rebalances={_rebalancesCount} | {string.Join("; ", peers)}";
		}
	}

	public void BroadcastControl(byte[] frame, uint excludePlayerId = 0)
	{
		ClientSession[] targets;
		lock (_sync)
		{
			List<ClientSession> list = new List<ClientSession>();
			for (int i = 0; i < MaxPlayers; i++)
			{
				ClientSession? s = _slots[i];
				if (s != null && s.PlayerId != excludePlayerId)
				{
					list.Add(s);
				}
			}
			targets = list.ToArray();
		}

		foreach (ClientSession target in targets)
		{
			target.TryEnqueueTcp(frame);
		}
	}

	public void RelayPacket(
		ClientSession sender,
		RouteTarget routeTarget,
		uint specificTargetId,
		ReadOnlySpan<byte> rawPacket,
		bool viaUdp,
		Action<ClientSession, byte[]> sendUdp)
	{
		if (rawPacket.Length < 4)
		{
			return;
		}

		PacketType packetType = (PacketType)BitConverter.ToInt32(rawPacket.Slice(0, 4));
		ClientSession[] recipients;

		lock (_sync)
		{
			if (!UpdateServerStateForPacket(sender, packetType, rawPacket))
			{
				return;
			}

			List<ClientSession> list = new List<ClientSession>();
			if (routeTarget == RouteTarget.Host)
			{
				ClientSession? host = FindMemberNoLock(HostPlayerId);
				if (host != null && host.PlayerId != sender.PlayerId)
				{
					list.Add(host);
				}
			}
			else if (routeTarget == RouteTarget.SpecificPlayer)
			{
				ClientSession? target = FindMemberNoLock(specificTargetId);
				if (target != null && target.PlayerId != sender.PlayerId)
				{
					list.Add(target);
				}
			}
			else
			{
				for (int i = 0; i < MaxPlayers; i++)
				{
					ClientSession? s = _slots[i];
					if (s != null && s.PlayerId != sender.PlayerId)
					{
						list.Add(s);
					}
				}
			}
			recipients = list.ToArray();
		}

		if (recipients.Length == 0)
		{
			return;
		}

		byte[] outbound = new byte[5 + rawPacket.Length];
		outbound[0] = (byte)FrameKind.Relay;
		BitConverter.TryWriteBytes(outbound.AsSpan(1, 4), sender.PlayerId);
		rawPacket.CopyTo(outbound.AsSpan(5));

		foreach (ClientSession recipient in recipients)
		{
			if (viaUdp && recipient.UdpEndPoint != null)
			{
				sendUdp(recipient, outbound);
			}
			else
			{
				recipient.TryEnqueueTcp(outbound);
			}
		}
	}

	public void SendStopDraggingToHost(uint objectId, uint disconnectedPlayerId)
	{
		ClientSession? host;
		lock (_sync)
		{
			host = FindMemberNoLock(HostPlayerId);
		}
		if (host == null)
		{
			return;
		}

		byte[] outbound = new byte[5 + 8];
		outbound[0] = (byte)FrameKind.Relay;
		BitConverter.TryWriteBytes(outbound.AsSpan(1, 4), disconnectedPlayerId);
		BitConverter.TryWriteBytes(outbound.AsSpan(5, 4), (int)PacketType.StopObjectDragging);
		BitConverter.TryWriteBytes(outbound.AsSpan(9, 4), objectId);
		host.TryEnqueueTcp(outbound);
	}

	private ClientSession? FindMemberNoLock(uint playerId)
	{
		for (int i = 0; i < MaxPlayers; i++)
		{
			ClientSession? s = _slots[i];
			if (s != null && s.PlayerId == playerId)
			{
				return s;
			}
		}
		return null;
	}

	private bool UpdateServerStateForPacket(ClientSession sender, PacketType type, ReadOnlySpan<byte> rawPacket)
	{
		switch (type)
		{
			case PacketType.MemberInitialize:
				sender.IsInitialized = true;
				break;

			case PacketType.MemberLoad:
				sender.IsLoaded = true;
				break;

			case PacketType.Restart:
				if (sender.PlayerId != HostPlayerId) return false;
				for (int i = 0; i < MaxPlayers; i++)
				{
					if (_slots[i] != null) _slots[i]!.IsLoaded = false;
				}
				_objectLocks.Clear();
				break;

			case PacketType.SceneSwitch:
				if (sender.PlayerId != HostPlayerId) return false;
				MapIsRunning = true;
				for (int i = 0; i < MaxPlayers; i++)
				{
					if (_slots[i] != null) _slots[i]!.IsLoaded = false;
				}
				break;

			case PacketType.Kick:
				if (sender.PlayerId != HostPlayerId) return false;
				break;

			case PacketType.StartObjectDragging:
				if (rawPacket.Length >= 8)
				{
					uint objectId = BitConverter.ToUInt32(rawPacket.Slice(4, 4));
					_objectLocks[objectId] = sender.PlayerId;
				}
				break;

			case PacketType.StopObjectDragging:
				if (rawPacket.Length >= 8)
				{
					uint objectId = BitConverter.ToUInt32(rawPacket.Slice(4, 4));
					if (_objectLocks.TryGetValue(objectId, out uint owner) && owner == sender.PlayerId)
					{
						_objectLocks.Remove(objectId);
					}
				}
				break;
		}
		return true;
	}
}
