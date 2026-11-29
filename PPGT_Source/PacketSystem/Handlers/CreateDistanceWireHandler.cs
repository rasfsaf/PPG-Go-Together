using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200004C RID: 76
	internal class CreateDistanceWireHandler : PacketHandler
	{
		// Token: 0x1700004D RID: 77
		// (get) Token: 0x06000255 RID: 597 RVA: 0x0000BD9B File Offset: 0x00009F9B
		internal override PacketType Type
		{
			get
			{
				return PacketType.CreateDistanceWire;
			}
		}

		// Token: 0x06000256 RID: 598 RVA: 0x0000BDA0 File Offset: 0x00009FA0
		internal override void Handle(Packet packet)
		{
			ushort num = packet.ReadUShort();
			Vector2 vector = packet.ReadVector2();
			Vector2 vector2 = packet.ReadVector2();
			bool flag = packet.ReadBool();
			bool flag2 = packet.ReadBool();
			uint num2 = 0U;
			uint num3 = 0U;
			if (flag)
			{
				num2 = packet.ReadUInt();
			}
			if (flag2)
			{
				num3 = packet.ReadUInt();
			}
			NetworkPhysicalObject networkPhysicalObject = null;
			NetworkPhysicalObject networkPhysicalObject2 = null;
			if ((!flag || NetworkPhysicalObject.TryGet(num2, out networkPhysicalObject)) && (!flag2 || NetworkPhysicalObject.TryGet(num3, out networkPhysicalObject2)))
			{
				WireCreator.DistanceWire.Create(num, vector, vector2, networkPhysicalObject, networkPhysicalObject2);
			}
		}
	}
}
