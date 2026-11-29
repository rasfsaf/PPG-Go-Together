using PPGT.LobbySystem;

namespace PPGT.PacketSystem.Handlers
{
	internal class PlayerProfileHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.PlayerProfile;

		internal override void Handle(Packet packet)
		{
			uint playerId = packet.ReadPlayerId();
			string name = packet.ReadString();
			LobbyManager.SetName(playerId, name);
		}
	}
}
