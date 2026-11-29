using PPGT.LobbySystem;
using PPGT.Protocol;
using UnityEngine.Events;

namespace PPGT.PacketSystem.Handlers
{
	internal class MemberLoadHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.MemberLoad;

		internal override void Handle(Packet packet)
		{
			uint playerId = packet.ReadPlayerId();
			if (!LobbyManager.LoadedMembers.Contains(playerId))
			{
				LobbyManager.LoadedMembers.Add(playerId);
				ModUtils.Log("Member {0} loaded!", playerId);
			}
			if (LobbyManager.IsAllLoaded)
			{
				UnityEvent onMemberLoadedAll = LobbyManager.OnMemberLoadedAll;
				if (onMemberLoadedAll != null)
				{
					onMemberLoadedAll.Invoke();
				}
			}
		}
	}
}
