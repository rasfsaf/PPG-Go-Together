using PPGT.Protocol;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class SpawnObjectHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.SpawnObject;

		internal override void Handle(Packet packet)
		{
			uint baseId = packet.ReadUInt();
			string name = packet.ReadString();
			bool flipped = packet.ReadBool();
			Vector2 position = packet.ReadVector2();
			SpawnableAsset spawnable = CatalogBehaviour.Main.GetSpawnable(name);
			if (spawnable == null)
			{
				ModUtils.Log("[MISSING_ASSET] Cannot sync spawn: missing asset '{0}' (id=0x{1:X8}, pos={2})", name, baseId, position);
				return;
			}
			ModUtils.Log("[SPAWN_RX] Spawning '{0}' id=0x{1:X8} at {2} flipped={3}", name, baseId, position, flipped);
			UniqueObject.BeginForcedScope(baseId);
			try
			{
				ModUtils.Spawn(spawnable, flipped, position);
			}
			finally
			{
				UniqueObject.EndScope();
			}
		}
	}
}
