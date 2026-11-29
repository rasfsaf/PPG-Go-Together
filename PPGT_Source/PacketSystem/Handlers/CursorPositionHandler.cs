using PPGT.Protocol;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class CursorPositionHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.CursorPosition;

		internal override void Handle(Packet packet)
		{
			uint playerId = packet.ReadPlayerId();
			Vector2 vector = packet.ReadVector2();
			MousePositionSync.Receive(playerId, vector);
		}
	}
}
