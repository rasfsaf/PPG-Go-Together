using System;
using System.Reflection;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000057 RID: 87
	internal class ObjectGripDropHandler : PacketHandler
	{
		// Token: 0x17000058 RID: 88
		// (get) Token: 0x06000276 RID: 630 RVA: 0x0000C2DE File Offset: 0x0000A4DE
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectGripDrop;
			}
		}

		// Token: 0x06000277 RID: 631 RVA: 0x0000C2E4 File Offset: 0x0000A4E4
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			UniqueObject uniqueObject;
			GripBehaviour gripBehaviour;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject) && uniqueObject.TryGetComponent<GripBehaviour>(out gripBehaviour))
			{
				if (!gripBehaviour.isHolding)
				{
					return;
				}
				gripBehaviour.isHolding = false;
				UnityEngine.Object.Destroy(typeof(GripBehaviour).GetField("joint", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gripBehaviour) as FixedJoint2D);
				if (gripBehaviour.CurrentlyHolding)
				{
					gripBehaviour.RefreshNoCollide(false);
					gripBehaviour.CurrentlyHolding.beingHeldByGripper = false;
					gripBehaviour.CurrentlyHolding.SendMessage("OnDrop", gripBehaviour, SendMessageOptions.DontRequireReceiver);
					gripBehaviour.CurrentlyHolding = null;
				}
			}
		}
	}
}
