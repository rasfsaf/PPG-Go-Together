using PPGT.LobbySystem;
using PPGT.Protocol;
using UnityEngine.Events;

namespace PPGT.PacketSystem.Handlers
{
	internal class MemberInitializeHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.MemberInitialize;

		internal override void Handle(Packet packet)
		{
			uint playerId = packet.ReadPlayerId();
			if (!LobbyManager.InitializedMembers.Contains(playerId))
			{
				LobbyManager.InitializedMembers.Add(playerId);
				ModUtils.Log("Member {0} initialized!", playerId);
				UnityEvent<uint> onMemberInitialized = LobbyManager.OnMemberInitialized;
				if (onMemberInitialized != null)
				{
					onMemberInitialized.Invoke(playerId);
				}
				if (LobbyManager.IsAllInitialized)
				{
					UnityEvent onMemberInitializedAll = LobbyManager.OnMemberInitializedAll;
					if (onMemberInitializedAll != null)
					{
						onMemberInitializedAll.Invoke();
					}
				}
				if (LobbyManager.IsHost)
				{
					Packet reply = new Packet(PacketType.MemberInitialize);
					reply.WritePlayerId(LobbyManager.MyPlayerId);
					reply.SendTo(playerId, 0);
				}
			}
		}
	}
}
