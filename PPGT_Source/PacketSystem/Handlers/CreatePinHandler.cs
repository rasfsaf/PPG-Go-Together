using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200004F RID: 79
	internal class CreatePinHandler : PacketHandler
	{
		// Token: 0x17000050 RID: 80
		// (get) Token: 0x0600025E RID: 606 RVA: 0x0000BEDD File Offset: 0x0000A0DD
		internal override PacketType Type
		{
			get
			{
				return PacketType.CreatePin;
			}
		}

		// Token: 0x0600025F RID: 607 RVA: 0x0000BEE4 File Offset: 0x0000A0E4
		internal override void Handle(Packet packet)
		{
			bool flag = packet.ReadBool();
			Vector2 vector = packet.ReadVector2();
			bool flag2 = packet.ReadBool();
			bool flag3 = packet.ReadBool();
			uint num = 0U;
			uint num2 = 0U;
			if (flag2)
			{
				num = packet.ReadUInt();
			}
			if (flag3)
			{
				num2 = packet.ReadUInt();
			}
			NetworkPhysicalObject networkPhysicalObject = null;
			NetworkPhysicalObject networkPhysicalObject2 = null;
			if ((!flag2 || NetworkPhysicalObject.TryGet(num, out networkPhysicalObject)) && (!flag3 || NetworkPhysicalObject.TryGet(num2, out networkPhysicalObject2)))
			{
				WireCreator.Pin.Create(flag, vector, networkPhysicalObject, networkPhysicalObject2);
			}
		}
	}
}
