using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200006F RID: 111
	internal class ObjectWeightfulHandler : PacketHandler
	{
		// Token: 0x17000070 RID: 112
		// (get) Token: 0x060002BE RID: 702 RVA: 0x0000CB3B File Offset: 0x0000AD3B
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectWeightful;
			}
		}

		// Token: 0x060002BF RID: 703 RVA: 0x0000CB40 File Offset: 0x0000AD40
		internal override void Handle(Packet packet)
		{
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(packet.ReadUInt(), out networkPhysicalObject))
			{
				networkPhysicalObject.PhysicalBehaviour.RecalculateMassBasedOnSize();
				networkPhysicalObject.PhysicalBehaviour.rigidbody.mass = networkPhysicalObject.PhysicalBehaviour.InitialMass;
				networkPhysicalObject.PhysicalBehaviour.rigidbody.gravityScale = networkPhysicalObject.PhysicalBehaviour.InitialGravityScale;
				networkPhysicalObject.PhysicalBehaviour.IsWeightless = false;
				ModUtils.SendMessage(networkPhysicalObject.gameObject, "OnMakeWeightful", Array.Empty<object>(), new Type[] { typeof(PhysicalBehaviour) });
			}
		}
	}
}
