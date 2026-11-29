using PPGT.LobbySystem;
using PPGT.Protocol;

namespace PPGT.PacketSystem.Handlers
{
	internal class KickHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.Kick;

		internal override void Handle(Packet packet)
		{
			if (!LobbyManager.IsHost)
			{
				LobbyManager.LeaveLobby();
				PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message("You've been kicked!", null, null, null));
			}
		}
	}
}
