using PPGT.Protocol;
using PPGT.UI;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class ContraptionDataHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ContraptionData;

		internal override void Handle(Packet packet)
		{
			uint baseId = packet.ReadUInt();
			Vector2 position = packet.ReadVector2();
			bool flipped = packet.ReadBool();
			int chunkCount = packet.ReadInt();
			WaitLoadingScreen.Show(false);
			ContraptionChunkBuilder.ReceiveContraption(baseId, position, flipped, chunkCount);
		}
	}
}
