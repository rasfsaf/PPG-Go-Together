using System;
using System.Collections.Generic;
using System.Reflection;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000044 RID: 68
	internal class StabbedHandler : PacketHandler
	{
		// Token: 0x17000045 RID: 69
		// (get) Token: 0x0600023D RID: 573 RVA: 0x0000B64A File Offset: 0x0000984A
		internal override PacketType Type
		{
			get
			{
				return PacketType.Stabbed;
			}
		}

		// Token: 0x0600023E RID: 574 RVA: 0x0000B650 File Offset: 0x00009850
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			uint num2 = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			float num3 = packet.ReadFloat();
			float num4 = packet.ReadFloat();
			bool flag = packet.ReadBool();
			bool flag2 = packet.ReadBool();
			Vector2 vector2 = packet.ReadVector2();
			NetworkPhysicalObject networkPhysicalObject;
			NetworkPhysicalObject networkPhysicalObject2;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject) && NetworkPhysicalObject.TryGet(num2, out networkPhysicalObject2))
			{
				PhysicalBehaviour.Penetration penetration = new PhysicalBehaviour.Penetration();
				SharpAxis sharpAxis = default(SharpAxis);
				sharpAxis.Axis = vector;
				sharpAxis.LowerLimit = num3;
				sharpAxis.UpperLimit = num4;
				sharpAxis.LooseUpperLimit = flag;
				sharpAxis.LooseLowerLimit = flag2;
				penetration.Stabber = networkPhysicalObject.PhysicalBehaviour;
				penetration.Axis = sharpAxis;
				if (!penetration.Active)
				{
					penetration.Active = true;
					penetration.Duration = 0f;
					penetration.CurrentConnectedAnchor = vector2;
					penetration.Victim = networkPhysicalObject2.PhysicalBehaviour;
					penetration.Victim.stabWoundCount += 1U;
					penetration.Victim.beingStabbedBy.Add(networkPhysicalObject.PhysicalBehaviour);
					penetration.Victim.victimPenetrations.Add(penetration);
					SliderJoint2D sliderJoint2D = networkPhysicalObject.gameObject.AddComponent<SliderJoint2D>();
					sliderJoint2D.autoConfigureConnectedAnchor = false;
					sliderJoint2D.autoConfigureAngle = false;
					sliderJoint2D.anchor = Vector2.zero;
					sliderJoint2D.breakForce = 9999999f;
					sliderJoint2D.breakTorque = 9999999f;
					sliderJoint2D.connectedAnchor = penetration.CurrentConnectedAnchor;
					sliderJoint2D.connectedBody = networkPhysicalObject2.PhysicalBehaviour.rigidbody;
					sliderJoint2D.enableCollision = false;
					sliderJoint2D.useMotor = true;
					JointMotor2D motor = sliderJoint2D.motor;
					motor.maxMotorTorque = networkPhysicalObject.PhysicalBehaviour.Properties.SharpForceThresholdMultiplier * ((1f - networkPhysicalObject2.PhysicalBehaviour.Properties.Softness) * 5f + 5f) * networkPhysicalObject.PhysicalBehaviour.Properties.LodgeStrengthMultiplier;
					sliderJoint2D.motor = motor;
					sliderJoint2D.angle = Vector2.Angle(new Vector2(networkPhysicalObject.transform.root.localScale.x, 0f), sharpAxis.Axis);
					sliderJoint2D.useLimits = true;
					SliderJoint2D sliderJoint2D2 = sliderJoint2D;
					JointTranslationLimits2D jointTranslationLimits2D = default(JointTranslationLimits2D);
					jointTranslationLimits2D.min = sharpAxis.LowerLimit;
					jointTranslationLimits2D.max = sharpAxis.UpperLimit;
					sliderJoint2D2.limits = jointTranslationLimits2D;
					penetration.Joint = sliderJoint2D;
					Collider2D collider2D = networkPhysicalObject.PhysicalBehaviour.colliders[0];
					foreach (Collider2D collider2D2 in networkPhysicalObject2.transform.root.GetComponentsInChildren<Collider2D>())
					{
						if (!(collider2D2 == null) && !(collider2D == null))
						{
							IgnoreCollisionStackController.IgnoreCollisionSubstituteMethod(collider2D2, collider2D, true);
							FieldInfo field = typeof(PhysicalBehaviour).GetField("ignoredColliders", BindingFlags.Instance | BindingFlags.NonPublic);
							List<Collider2D> list = (List<Collider2D>)field.GetValue(networkPhysicalObject.PhysicalBehaviour);
							list.Add(collider2D2);
							field.SetValue(networkPhysicalObject.PhysicalBehaviour, list);
							penetration.RelevantColliders.Add(collider2D2);
						}
					}
					networkPhysicalObject.PhysicalBehaviour.penetrations.Add(penetration);
				}
			}
		}
	}
}
