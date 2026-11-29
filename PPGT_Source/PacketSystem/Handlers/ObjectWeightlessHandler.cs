using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000070 RID: 112
	internal class ObjectWeightlessHandler : PacketHandler
	{
		// Token: 0x17000071 RID: 113
		// (get) Token: 0x060002C1 RID: 705 RVA: 0x0000CBD1 File Offset: 0x0000ADD1
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectWeightless;
			}
		}

		// Token: 0x060002C2 RID: 706 RVA: 0x0000CBD8 File Offset: 0x0000ADD8
		internal override void Handle(Packet packet)
		{
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(packet.ReadUInt(), out networkPhysicalObject))
			{
				networkPhysicalObject.PhysicalBehaviour.rigidbody.gravityScale = 0f;
				networkPhysicalObject.PhysicalBehaviour.InitialMass = networkPhysicalObject.PhysicalBehaviour.rigidbody.mass;
				networkPhysicalObject.PhysicalBehaviour.rigidbody.mass = Mathf.Max(Mathf.Min(networkPhysicalObject.PhysicalBehaviour.rigidbody.mass, 0.02f), networkPhysicalObject.PhysicalBehaviour.rigidbody.mass * 0.02f);
				networkPhysicalObject.PhysicalBehaviour.IsWeightless = true;
				ModUtils.SendMessage(networkPhysicalObject.gameObject, "OnMakeWeightless", Array.Empty<object>(), new Type[] { typeof(PhysicalBehaviour) });
			}
		}
	}
}
