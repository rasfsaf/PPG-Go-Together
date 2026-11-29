using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200004D RID: 77
	internal class CreateFixedWireHandler : PacketHandler
	{
		// Token: 0x1700004E RID: 78
		// (get) Token: 0x06000258 RID: 600 RVA: 0x0000BE18 File Offset: 0x0000A018
		internal override PacketType Type
		{
			get
			{
				return PacketType.CreateFixedWire;
			}
		}

		// Token: 0x06000259 RID: 601 RVA: 0x0000BE1C File Offset: 0x0000A01C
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
				WireCreator.FixedWire.Create(num, vector, vector2, networkPhysicalObject, networkPhysicalObject2);
			}
		}
	}
}
