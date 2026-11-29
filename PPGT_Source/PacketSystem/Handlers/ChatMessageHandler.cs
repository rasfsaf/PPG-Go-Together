using PPGT.LobbySystem;
using PPGT.UI;

namespace PPGT.PacketSystem.Handlers
{
	internal class ChatMessageHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ChatMessage;

		internal override void Handle(Packet packet)
		{
			uint senderId = packet.ReadPlayerId();
			string senderName = packet.ReadString();
			string text = packet.ReadString();

			if (!string.IsNullOrWhiteSpace(senderName))
			{
				LobbyManager.SetName(senderId, senderName);
			}
			else
			{
				senderName = LobbyManager.GetName(senderId);
			}

			ChatUI.AddMessage(senderId, senderName, text);
		}
	}
}
