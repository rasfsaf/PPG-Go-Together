using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000045 RID: 69
	internal class StabbingHandler : PacketHandler
	{
		// Token: 0x17000046 RID: 70
		// (get) Token: 0x06000240 RID: 576 RVA: 0x0000B97A File Offset: 0x00009B7A
		internal override PacketType Type
		{
			get
			{
				return PacketType.Stabbing;
			}
		}

		// Token: 0x06000241 RID: 577 RVA: 0x0000B980 File Offset: 0x00009B80
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			uint num2 = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			Vector2 vector2 = packet.ReadVector2();
			NetworkPhysicalObject networkPhysicalObject;
			NetworkPhysicalObject networkPhysicalObject2;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject) && NetworkPhysicalObject.TryGet(num2, out networkPhysicalObject2))
			{
				Stabbing stabbing = new Stabbing(networkPhysicalObject.PhysicalBehaviour, networkPhysicalObject2.PhysicalBehaviour, vector, vector2);
				networkPhysicalObject2.PhysicalBehaviour.SendMessage("Stabbed", stabbing, SendMessageOptions.DontRequireReceiver);
				networkPhysicalObject.gameObject.SendMessage("Lodged", stabbing, SendMessageOptions.DontRequireReceiver);
			}
		}
	}
}
