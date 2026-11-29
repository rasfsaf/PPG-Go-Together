using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class CreateSliderWireHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.CreateSliderWire;

		internal override void Handle(Packet packet)
		{
			Vector2 startPos = packet.ReadVector2();
			Vector2 endPos = packet.ReadVector2();
			bool hasFrom = packet.ReadBool();
			bool hasTo = packet.ReadBool();
			uint fromId = hasFrom ? packet.ReadUInt() : 0U;
			uint toId = hasTo ? packet.ReadUInt() : 0U;

			NetworkPhysicalObject fromNetObj = null;
			NetworkPhysicalObject toNetObj = null;
			if ((!hasFrom || NetworkPhysicalObject.TryGet(fromId, out fromNetObj)) &&
				(!hasTo || NetworkPhysicalObject.TryGet(toId, out toNetObj)))
			{
				WireCreator.SliderWire.Create(startPos, endPos, fromNetObj, toNetObj);
			}
		}
	}
}
