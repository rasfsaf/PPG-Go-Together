using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000047 RID: 71
	internal class UnStabbedHandler : PacketHandler
	{
		// Token: 0x17000048 RID: 72
		// (get) Token: 0x06000246 RID: 582 RVA: 0x0000BA2B File Offset: 0x00009C2B
		internal override PacketType Type
		{
			get
			{
				return PacketType.UnStabbed;
			}
		}

		// Token: 0x06000247 RID: 583 RVA: 0x0000BA30 File Offset: 0x00009C30
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			int num2 = packet.ReadInt();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject) && networkPhysicalObject.PhysicalBehaviour.penetrations.Count > num2)
			{
				PhysicalBehaviour.Penetration penetration = networkPhysicalObject.PhysicalBehaviour.penetrations[num2];
				networkPhysicalObject.PhysicalBehaviour.SendMessage("DestroyStabJoint", penetration, SendMessageOptions.DontRequireReceiver);
			}
		}
	}
}
