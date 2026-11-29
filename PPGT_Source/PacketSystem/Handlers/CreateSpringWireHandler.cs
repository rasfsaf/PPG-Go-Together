using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000051 RID: 81
	internal class CreateSpringWireHandler : PacketHandler
	{
		// Token: 0x17000052 RID: 82
		// (get) Token: 0x06000264 RID: 612 RVA: 0x0000BF8C File Offset: 0x0000A18C
		internal override PacketType Type
		{
			get
			{
				return PacketType.CreateSpringWire;
			}
		}

		// Token: 0x06000265 RID: 613 RVA: 0x0000BF90 File Offset: 0x0000A190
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
				WireCreator.SpringWire.Create(num, vector, vector2, networkPhysicalObject, networkPhysicalObject2);
			}
		}
	}
}
