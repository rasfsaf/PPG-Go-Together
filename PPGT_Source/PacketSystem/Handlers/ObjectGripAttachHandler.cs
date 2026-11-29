using System;
using System.Reflection;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000065 RID: 101
	internal class ObjectGripAttachHandler : PacketHandler
	{
		// Token: 0x17000066 RID: 102
		// (get) Token: 0x060002A0 RID: 672 RVA: 0x0000C770 File Offset: 0x0000A970
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectGripAttach;
			}
		}

		// Token: 0x060002A1 RID: 673 RVA: 0x0000C774 File Offset: 0x0000A974
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			uint num2 = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			Vector2 vector2 = packet.ReadVector2();
			UniqueObject uniqueObject;
			GripBehaviour gripBehaviour;
			NetworkPhysicalObject networkPhysicalObject;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject) && uniqueObject.TryGetComponent<GripBehaviour>(out gripBehaviour) && NetworkPhysicalObject.TryGet(num2, out networkPhysicalObject))
			{
				if (gripBehaviour.isHolding)
				{
					return;
				}
				gripBehaviour.isHolding = true;
				gripBehaviour.CurrentlyHolding = networkPhysicalObject.PhysicalBehaviour;
				networkPhysicalObject.PhysicalBehaviour.beingHeldByGripper = true;
				networkPhysicalObject.PhysicalBehaviour.transform.position = vector2;
				FixedJoint2D fixedJoint2D = uniqueObject.gameObject.AddComponent<FixedJoint2D>();
				fixedJoint2D.connectedBody = networkPhysicalObject.PhysicalBehaviour.rigidbody;
				fixedJoint2D.anchor = gripBehaviour.GripPosition;
				fixedJoint2D.connectedAnchor = vector;
				fixedJoint2D.enableCollision = false;
				typeof(GripBehaviour).GetField("joint", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gripBehaviour, fixedJoint2D);
				gripBehaviour.RefreshNoCollide(true);
				gripBehaviour.CurrentlyHolding.SendMessage("OnGripped", gripBehaviour, SendMessageOptions.DontRequireReceiver);
			}
		}
	}
}
