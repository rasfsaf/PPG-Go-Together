using PPGT.Protocol;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class PowerPositionHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.PowerPosition;

		internal override void Handle(Packet packet)
		{
			uint playerId = packet.ReadPlayerId();
			Vector2 pos = packet.ReadVector2();
			Vector2 movement = packet.ReadVector2();
			PowersSync.Receive(playerId, pos, movement);
		}
	}
}
