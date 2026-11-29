using PPGT.Protocol;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class PowerSpawnHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.PowerSpawn;

		internal override void Handle(Packet packet)
		{
			uint playerId = packet.ReadPlayerId();
			ushort type = packet.ReadUShort();
			Vector2 pos = packet.ReadVector2();
			PowersSync.SpawnPower(playerId, new PowersSync.Power
			{
				Type = type,
				Position = pos
			});
		}
	}
}
