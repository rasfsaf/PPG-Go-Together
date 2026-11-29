using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200003F RID: 63
	internal class ObjectIgniteActionHandler : PacketHandler
	{
		// Token: 0x17000040 RID: 64
		// (get) Token: 0x0600022E RID: 558 RVA: 0x0000B4B8 File Offset: 0x000096B8
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectIgniteAction;
			}
		}

		// Token: 0x0600022F RID: 559 RVA: 0x0000B4BC File Offset: 0x000096BC
		internal override void Handle(Packet packet)
		{
			bool flag = packet.ReadBool();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(packet.ReadUInt(), out networkPhysicalObject))
			{
				if (flag)
				{
					Vector2 vector = packet.ReadVector2();
					networkPhysicalObject.PhysicalBehaviour.Ignite(true, vector);
					networkPhysicalObject.PhysicalBehaviour.BurnIntensity = 1f;
					return;
				}
				networkPhysicalObject.PhysicalBehaviour.Extinguish();
				networkPhysicalObject.PhysicalBehaviour.BurnIntensity = 0f;
			}
		}
	}
}
