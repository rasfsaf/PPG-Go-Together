using PPGT.PacketSystem;
using PPGT.Protocol;

namespace PPGT.Server;

public sealed class Room
{
	private readonly object _sync = new object();
	private readonly ClientSession?[] _slots = new ClientSession?[ProtocolConstants.MaxPlayersLimit];
	private readonly Dictionary<uint, uint> _objectLocks = new Dictionary<uint, uint>();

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
