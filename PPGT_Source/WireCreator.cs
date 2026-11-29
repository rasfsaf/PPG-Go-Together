using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT
{
	// Token: 0x02000012 RID: 18
	internal static class WireCreator
	{
		// Token: 0x0200008F RID: 143
		internal static class DistanceWire
		{
			// Token: 0x06000358 RID: 856 RVA: 0x0000E8B8 File Offset: 0x0000CAB8
			internal static ushort GetType(DistanceWireTool distanceWireTool)
			{
				if (distanceWireTool is EnergyWireTool)
				{
					return 0;
				}
				if (distanceWireTool is BloodWireTool)
				{
					return 1;
				}
				if (distanceWireTool is RopeTool)
				{
					return 2;
				}
				if (distanceWireTool is CableWireTool)
				{
					return 3;
				}
				if (distanceWireTool is CopperWireTool)
				{
					return 4;
				}
				if (distanceWireTool is RigidWireTool)
				{
					return 5;
				}
				if (distanceWireTool is WoodStrutTool)
				{
					return 6;
				}
				if (distanceWireTool is HeatPipeTool)
				{
					return 7;
				}
				if (distanceWireTool is ChainWireTool)
				{
					return 14;
				}
				UseWireTool useWireTool = distanceWireTool as UseWireTool;
				if (useWireTool == null)
				{
					return 0;
				}
				if (useWireTool is BlueUseWireTool)
				{
					return 9;
				}
				if (useWireTool is RedUseWireTool)
				{
					return 10;
				}
				DestructibleUseWireTool destructibleUseWireTool = useWireTool as DestructibleUseWireTool;
				if (destructibleUseWireTool == null)
				{
					return 8;
				}
				if (destructibleUseWireTool is DestructibleBlueUseWireTool)
				{
					return 12;
				}
				if (destructibleUseWireTool is DestructibleRedUseWireTool)
				{
					return 13;
				}
				return 11;
			}

			// Token: 0x06000359 RID: 857 RVA: 0x0000E95C File Offset: 0x0000CB5C
			internal static void Create(ushort wireType, Vector2 startPos, Vector2 endPos, NetworkPhysicalObject fromNetObj, NetworkPhysicalObject toNetObj)
			{
				DistanceJoint2D distanceJoint2D = null;
				bool flag = wireType != 1 && wireType != 8 && wireType != 9 && wireType != 10 && wireType != 11 && wireType != 12 && wireType != 13;
				if ((fromNetObj != null && toNetObj != null) || flag)
				{
					if (fromNetObj)
					{
						distanceJoint2D = fromNetObj.gameObject.AddComponent<DistanceJoint2D>();
						distanceJoint2D.autoConfigureConnectedAnchor = false;
						distanceJoint2D.anchor = fromNetObj.transform.InverseTransformPoint(startPos);
						if (toNetObj)
						{
							distanceJoint2D.connectedBody = toNetObj.PhysicalBehaviour.rigidbody;
							distanceJoint2D.connectedAnchor = toNetObj.transform.InverseTransformPoint(endPos);
						}
						else
						{
							distanceJoint2D.connectedAnchor = endPos;
						}
					}
					else if (toNetObj)
					{
						distanceJoint2D = toNetObj.gameObject.AddComponent<DistanceJoint2D>();
						distanceJoint2D.autoConfigureConnectedAnchor = false;
						distanceJoint2D.anchor = toNetObj.transform.InverseTransformPoint(endPos);
						distanceJoint2D.connectedAnchor = startPos;
					}
				}
				if (distanceJoint2D)
				{
					distanceJoint2D.maxDistanceOnly = true;
					distanceJoint2D.enableCollision = true;
					switch (wireType)
					{
					case 0:
					{
						EnergyWireBehaviour energyWireBehaviour = distanceJoint2D.gameObject.AddComponent<EnergyWireBehaviour>();
						energyWireBehaviour.WireColor = new Color(0f, 0f, 0.03f);
						energyWireBehaviour.WireMaterial = Resources.Load<Material>("Materials/Wire");
						energyWireBehaviour.WireWidth = 0.05f;
						energyWireBehaviour.typedJoint = distanceJoint2D;
						return;
					}
					case 1:
					{
						BloodWireBehaviour bloodWireBehaviour = distanceJoint2D.gameObject.AddComponent<BloodWireBehaviour>();
						bloodWireBehaviour.WireColor = Color.white;
						bloodWireBehaviour.WireMaterial = Resources.Load<Material>("Materials/BloodWire");
						bloodWireBehaviour.WireWidth = 0.05f;
						bloodWireBehaviour.typedJoint = distanceJoint2D;
						return;
					}
					case 2:
					{
						RopeBehaviour ropeBehaviour = distanceJoint2D.gameObject.AddComponent<RopeBehaviour>();
						ropeBehaviour.WireColor = Color.white;
						ropeBehaviour.WireMaterial = Resources.Load<Material>("Materials/Rope");
						ropeBehaviour.WireWidth = 0.05f;
						ropeBehaviour.typedJoint = distanceJoint2D;
						ropeBehaviour.typedJoint.breakForce = Utils.CalculateBreakForceForCable(distanceJoint2D, 350f, 1f, 0.5f);
						return;
					}
					case 3:
					{
						CableBehaviour cableBehaviour = distanceJoint2D.gameObject.AddComponent<CableBehaviour>();
						cableBehaviour.WireColor = Color.white;
						cableBehaviour.WireMaterial = Resources.Load<Material>("Materials/Cable");
						cableBehaviour.WireWidth = 0.05f;
						cableBehaviour.typedJoint = distanceJoint2D;
						return;
					}
					case 4:
					{
						CopperWireBehaviour copperWireBehaviour = distanceJoint2D.gameObject.AddComponent<CopperWireBehaviour>();
						copperWireBehaviour.WireColor = Color.white;
						copperWireBehaviour.WireMaterial = Resources.Load<Material>("Materials/CopperWire");
						copperWireBehaviour.WireWidth = 0.05f;
						copperWireBehaviour.typedJoint = distanceJoint2D;
						copperWireBehaviour.typedJoint.breakForce = Utils.CalculateBreakForceForCable(distanceJoint2D, 250f, 1f, 0.5f);
						return;
					}
					case 5:
					{
						RigidWireBehaviour rigidWireBehaviour = distanceJoint2D.gameObject.AddComponent<RigidWireBehaviour>();
						rigidWireBehaviour.WireColor = Color.white;
						rigidWireBehaviour.WireMaterial = Resources.Load<Material>("Materials/RigidWire");
						rigidWireBehaviour.WireWidth = 0.08f;
						rigidWireBehaviour.typedJoint = distanceJoint2D;
						rigidWireBehaviour.typedJoint.maxDistanceOnly = false;
						return;
					}
					case 6:
					{
						WoodStrutBehaviour woodStrutBehaviour = distanceJoint2D.gameObject.AddComponent<WoodStrutBehaviour>();
						woodStrutBehaviour.WireColor = Color.white;
						woodStrutBehaviour.WireMaterial = Resources.Load<Material>("Materials/WoodStrut");
						woodStrutBehaviour.WireWidth = 0.08f;
						woodStrutBehaviour.typedJoint = distanceJoint2D;
						woodStrutBehaviour.typedJoint.maxDistanceOnly = false;
						woodStrutBehaviour.typedJoint.breakForce = Utils.CalculateBreakForceForCable(distanceJoint2D, 700f, 1f, 1f);
						return;
					}
					case 7:
					{
						HeatPipeBehaviour heatPipeBehaviour = distanceJoint2D.gameObject.AddComponent<HeatPipeBehaviour>();
						heatPipeBehaviour.WireColor = Color.white;
						heatPipeBehaviour.WireMaterial = Resources.Load<Material>("Materials/HeatPipe");
						heatPipeBehaviour.WireWidth = 0.1f;
						heatPipeBehaviour.typedJoint = distanceJoint2D;
						heatPipeBehaviour.typedJoint.maxDistanceOnly = false;
						return;
					}
					case 8:
					{
						UseWireBehaviour useWireBehaviour = distanceJoint2D.gameObject.AddComponent<UseWireBehaviour>();
						useWireBehaviour.WireColor = Color.white;
						useWireBehaviour.WireMaterial = Resources.Load<Material>("Materials/LogicWire");
						useWireBehaviour.WireWidth = 0.05f;
						useWireBehaviour.typedJoint = distanceJoint2D;
						useWireBehaviour.Channel = 0;
						useWireBehaviour.Color = new Color(1f, 11f, 0f);
						useWireBehaviour.CanBreak = false;
						useWireBehaviour.typedJoint.breakForce = float.PositiveInfinity;
						return;
					}
					case 9:
					{
						UseWireBehaviour useWireBehaviour2 = distanceJoint2D.gameObject.AddComponent<UseWireBehaviour>();
						useWireBehaviour2.WireColor = Color.white;
						useWireBehaviour2.WireMaterial = Resources.Load<Material>("Materials/LogicWire");
						useWireBehaviour2.WireWidth = 0.05f;
						useWireBehaviour2.typedJoint = distanceJoint2D;
						useWireBehaviour2.Channel = 2;
						useWireBehaviour2.Color = new Color(0f, 1f, 11f);
						useWireBehaviour2.CanBreak = false;
						useWireBehaviour2.typedJoint.breakForce = float.PositiveInfinity;
						return;
					}
					case 10:
					{
						UseWireBehaviour useWireBehaviour3 = distanceJoint2D.gameObject.AddComponent<UseWireBehaviour>();
						useWireBehaviour3.WireColor = Color.white;
						useWireBehaviour3.WireMaterial = Resources.Load<Material>("Materials/LogicWire");
						useWireBehaviour3.WireWidth = 0.05f;
						useWireBehaviour3.typedJoint = distanceJoint2D;
						useWireBehaviour3.Channel = 1;
						useWireBehaviour3.Color = new Color(11f, 1f, 0f);
						useWireBehaviour3.CanBreak = false;
						useWireBehaviour3.typedJoint.breakForce = float.PositiveInfinity;
						return;
					}
					case 11:
					{
						UseWireBehaviour useWireBehaviour4 = distanceJoint2D.gameObject.AddComponent<UseWireBehaviour>();
						useWireBehaviour4.WireColor = Color.white;
						useWireBehaviour4.WireMaterial = Resources.Load<Material>("Materials/DestructibleLogicWire");
						useWireBehaviour4.WireWidth = 0.05f;
						useWireBehaviour4.typedJoint = distanceJoint2D;
						useWireBehaviour4.Channel = 0;
						useWireBehaviour4.Color = new Color(1f, 11f, 0f);
						useWireBehaviour4.CanBreak = true;
						useWireBehaviour4.typedJoint.breakForce = Utils.CalculateBreakForceForCable(distanceJoint2D, 850f, 1f, 0.5f);
						return;
					}
					case 12:
					{
						UseWireBehaviour useWireBehaviour5 = distanceJoint2D.gameObject.AddComponent<UseWireBehaviour>();
						useWireBehaviour5.WireColor = Color.white;
						useWireBehaviour5.WireMaterial = Resources.Load<Material>("Materials/DestructibleLogicWire");
						useWireBehaviour5.WireWidth = 0.05f;
						useWireBehaviour5.typedJoint = distanceJoint2D;
						useWireBehaviour5.Channel = 2;
						useWireBehaviour5.Color = new Color(0f, 1f, 11f);
						useWireBehaviour5.CanBreak = true;
						useWireBehaviour5.typedJoint.breakForce = Utils.CalculateBreakForceForCable(distanceJoint2D, 850f, 1f, 0.5f);
						return;
					}
					case 13:
					{
						UseWireBehaviour useWireBehaviour6 = distanceJoint2D.gameObject.AddComponent<UseWireBehaviour>();
						useWireBehaviour6.WireColor = Color.white;
						useWireBehaviour6.WireMaterial = Resources.Load<Material>("Materials/DestructibleLogicWire");
						useWireBehaviour6.WireWidth = 0.05f;
						useWireBehaviour6.typedJoint = distanceJoint2D;
						useWireBehaviour6.Channel = 1;
						useWireBehaviour6.Color = new Color(11f, 1f, 0f);
						useWireBehaviour6.CanBreak = true;
						useWireBehaviour6.typedJoint.breakForce = Utils.CalculateBreakForceForCable(distanceJoint2D, 850f, 1f, 0.5f);
						break;
					}
					case 14:
					{
						ChainBehaviour chainBehaviour = distanceJoint2D.gameObject.AddComponent<ChainBehaviour>();
						chainBehaviour.WireColor = Color.white;
						chainBehaviour.WireMaterial = Resources.Load<Material>("Materials/ChainWire");
						chainBehaviour.WireWidth = 0.1f;
						chainBehaviour.typedJoint = distanceJoint2D;
						break;
					}
					default:
						return;
					}
				}
			}
		}

		// Token: 0x02000090 RID: 144
		internal static class FixedWire
		{
			// Token: 0x0600035A RID: 858 RVA: 0x0000EFE3 File Offset: 0x0000D1E3
			internal static ushort GetType(FixedWireTool fixedWireTool)
			{
				if (fixedWireTool is FixedCableTool)
				{
					return 0;
				}
				if (fixedWireTool is WoodenBindingTool)
				{
					return 1;
				}
				if (fixedWireTool is SteelBindingTool)
				{
					return 2;
				}
				return 0;
			}

			// Token: 0x0600035B RID: 859 RVA: 0x0000F004 File Offset: 0x0000D204
			internal static void Create(ushort wireType, Vector2 startPos, Vector2 endPos, NetworkPhysicalObject fromNetObj, NetworkPhysicalObject toNetObj)
			{
				FixedJoint2D fixedJoint2D = null;
				if (fromNetObj)
				{
					fixedJoint2D = fromNetObj.gameObject.AddComponent<FixedJoint2D>();
					fixedJoint2D.autoConfigureConnectedAnchor = true;
					fixedJoint2D.anchor = fromNetObj.transform.InverseTransformPoint(startPos);
					if (toNetObj)
					{
						fixedJoint2D.connectedBody = toNetObj.PhysicalBehaviour.rigidbody;
					}
					else
					{
						fixedJoint2D.connectedAnchor = endPos;
					}
				}
				else if (toNetObj)
				{
					fixedJoint2D = toNetObj.gameObject.AddComponent<FixedJoint2D>();
					fixedJoint2D.autoConfigureConnectedAnchor = true;
					fixedJoint2D.anchor = toNetObj.transform.InverseTransformPoint(endPos);
				}
				if (fixedJoint2D)
				{
					fixedJoint2D.enableCollision = false;
					switch (wireType)
					{
					case 0:
					{
						FixedCableBehaviour fixedCableBehaviour = fixedJoint2D.gameObject.AddComponent<FixedCableBehaviour>();
						fixedCableBehaviour.WireColor = Color.white;
						fixedCableBehaviour.WireMaterial = Resources.Load<Material>("Materials/FixedCable");
						fixedCableBehaviour.WireWidth = 0.06f;
						fixedCableBehaviour.typedJoint = fixedJoint2D;
						fixedCableBehaviour.Joint_Anchor = fixedJoint2D.anchor;
						fixedCableBehaviour.Joint_ConnectedAnchor = fixedJoint2D.connectedAnchor;
						fixedCableBehaviour.localRenderEndpoint = (fixedJoint2D.connectedBody ? fixedJoint2D.connectedBody.transform.InverseTransformPoint(endPos) : fixedJoint2D.transform.InverseTransformPoint(endPos));
						return;
					}
					case 1:
					{
						WoodenBindingBehaviour woodenBindingBehaviour = fixedJoint2D.gameObject.AddComponent<WoodenBindingBehaviour>();
						woodenBindingBehaviour.WireColor = Color.white;
						woodenBindingBehaviour.WireMaterial = Resources.Load<Material>("Materials/WoodenBinding");
						woodenBindingBehaviour.WireWidth = 0.1f;
						woodenBindingBehaviour.typedJoint = fixedJoint2D;
						woodenBindingBehaviour.Joint_Anchor = fixedJoint2D.anchor;
						woodenBindingBehaviour.Joint_ConnectedAnchor = fixedJoint2D.connectedAnchor;
						float num = Utils.CalculateBreakForceForCable(fixedJoint2D, 4000f, 5f, 1f);
						woodenBindingBehaviour.typedJoint.breakForce = num;
						woodenBindingBehaviour.typedJoint.breakTorque = num;
						woodenBindingBehaviour.localRenderEndpoint = (fixedJoint2D.connectedBody ? fixedJoint2D.connectedBody.transform.InverseTransformPoint(endPos) : fixedJoint2D.transform.InverseTransformPoint(endPos));
						return;
					}
					case 2:
					{
						SteelBindingBehaviour steelBindingBehaviour = fixedJoint2D.gameObject.AddComponent<SteelBindingBehaviour>();
						steelBindingBehaviour.WireColor = Color.white;
						steelBindingBehaviour.WireMaterial = Resources.Load<Material>("Materials/SteelBinding");
						steelBindingBehaviour.WireWidth = 0.1f;
						steelBindingBehaviour.typedJoint = fixedJoint2D;
						steelBindingBehaviour.Joint_Anchor = fixedJoint2D.anchor;
						steelBindingBehaviour.Joint_ConnectedAnchor = fixedJoint2D.connectedAnchor;
						float num2 = Utils.CalculateBreakForceForCable(fixedJoint2D, 6000f, 5f, 1f);
						steelBindingBehaviour.typedJoint.breakForce = num2;
						steelBindingBehaviour.typedJoint.breakTorque = num2;
						steelBindingBehaviour.localRenderEndpoint = (fixedJoint2D.connectedBody ? fixedJoint2D.connectedBody.transform.InverseTransformPoint(endPos) : fixedJoint2D.transform.InverseTransformPoint(endPos));
						break;
					}
					default:
						return;
					}
				}
			}
		}

		// Token: 0x02000091 RID: 145
		internal static class SpringWire
		{
			// Token: 0x0600035C RID: 860 RVA: 0x0000F295 File Offset: 0x0000D495
			internal static ushort GetType(SpringJointWireTool springJointWireTool)
			{
				if (springJointWireTool is DestructibleSpringWireTool)
				{
					return 3;
				}
				if (springJointWireTool is SpringWireTool)
				{
					return 0;
				}
				if (springJointWireTool is StrongSpringWireTool)
				{
					return 1;
				}
				if (springJointWireTool is BandageWireTool)
				{
					return 2;
				}
				return 0;
			}

			// Token: 0x0600035D RID: 861 RVA: 0x0000F2B8 File Offset: 0x0000D4B8
			internal static void Create(ushort wireType, Vector2 startPos, Vector2 endPos, NetworkPhysicalObject fromNetObj, NetworkPhysicalObject toNetObj)
			{
				SpringJoint2D springJoint2D = null;
				if (fromNetObj)
				{
					springJoint2D = fromNetObj.gameObject.AddComponent<SpringJoint2D>();
					springJoint2D.autoConfigureConnectedAnchor = false;
					springJoint2D.anchor = fromNetObj.transform.InverseTransformPoint(startPos);
					if (toNetObj)
					{
						springJoint2D.connectedBody = toNetObj.PhysicalBehaviour.rigidbody;
						springJoint2D.connectedAnchor = toNetObj.transform.InverseTransformPoint(endPos);
					}
					else
					{
						springJoint2D.connectedAnchor = endPos;
					}
				}
				else if (toNetObj)
				{
					springJoint2D = toNetObj.gameObject.AddComponent<SpringJoint2D>();
					springJoint2D.autoConfigureConnectedAnchor = false;
					springJoint2D.anchor = toNetObj.transform.InverseTransformPoint(endPos);
					springJoint2D.connectedAnchor = startPos;
				}
				if (springJoint2D)
				{
					springJoint2D.enableCollision = true;
					switch (wireType)
					{
					case 0:
					{
						SpringCableBehaviour springCableBehaviour = springJoint2D.gameObject.AddComponent<SpringCableBehaviour>();
						springCableBehaviour.WireColor = Color.white;
						springCableBehaviour.WireMaterial = Resources.Load<Material>("Materials/SpringCable");
						springCableBehaviour.WireWidth = 0.2f;
						springCableBehaviour.typedJoint = springJoint2D;
						return;
					}
					case 1:
					{
						SpringCableBehaviour springCableBehaviour2 = springJoint2D.gameObject.AddComponent<SpringCableBehaviour>();
						springCableBehaviour2.WireColor = Color.white;
						springCableBehaviour2.WireMaterial = Resources.Load<Material>("Materials/StrongSpringCable");
						springCableBehaviour2.WireWidth = 0.2f;
						springCableBehaviour2.SpringStrength = 8f;
						springCableBehaviour2.typedJoint = springJoint2D;
						return;
					}
					case 2:
					{
						AppliedBandageBehaviour appliedBandageBehaviour = springJoint2D.gameObject.AddComponent<AppliedBandageBehaviour>();
						appliedBandageBehaviour.WireColor = Color.white;
						appliedBandageBehaviour.WireMaterial = Resources.Load<Material>("Materials/BandageWire");
						appliedBandageBehaviour.WireWidth = 0.07f;
						appliedBandageBehaviour.typedJoint = springJoint2D;
						break;
					}
					case 3:
					{
						SpringCableBehaviour destructibleSpring = springJoint2D.gameObject.AddComponent<SpringCableBehaviour>();
						destructibleSpring.WireColor = Color.white;
						destructibleSpring.WireMaterial = Resources.Load<Material>("Materials/DestructibleSpringCable");
						destructibleSpring.WireWidth = 0.2f;
						destructibleSpring.typedJoint = springJoint2D;
						destructibleSpring.Joint_Anchor = springJoint2D.anchor;
						destructibleSpring.Joint_ConnectedAnchor = springJoint2D.connectedAnchor;
						destructibleSpring.typedJoint.breakForce = Utils.CalculateBreakForceForCable(springJoint2D, 850f, 1f, 0.5f);
						break;
					}
					default:
						return;
					}
				}
			}
		}

		// Token: 0x02000092 RID: 146
		internal static class Pin
		{
			// Token: 0x0600035E RID: 862 RVA: 0x0000F45C File Offset: 0x0000D65C
			internal static void Create(bool isWooden, Vector2 position, NetworkPhysicalObject netObjA, NetworkPhysicalObject netObjB)
			{
				if (!netObjA && !netObjB)
				{
					return;
				}
				NetworkPhysicalObject networkPhysicalObject = (netObjA ? netObjA : netObjB);
				NetworkPhysicalObject networkPhysicalObject2 = (netObjA ? netObjB : null);
				PinBehaviour pinBehaviour = networkPhysicalObject.gameObject.AddComponent<PinBehaviour>();
				pinBehaviour.LocalAnchor = networkPhysicalObject.transform.InverseTransformPoint(position);
				if (networkPhysicalObject2)
				{
					pinBehaviour.Other = networkPhysicalObject2.PhysicalBehaviour;
				}
				pinBehaviour.BreakingThreshold = (isWooden ? 6000f : float.PositiveInfinity);
				pinBehaviour.UsedToHaveConnectedBody = networkPhysicalObject2;
				pinBehaviour.PinSpritePath = (isWooden ? "Sprites/WoodPin" : "Sprites/Pin");
			}
		}

		// Token: 0x02000093 RID: 147
		internal static class SerpentineBelt
		{
			// Token: 0x0600035F RID: 863 RVA: 0x0000F506 File Offset: 0x0000D706
			internal static void Create(NetworkPhysicalObject netObjA, NetworkPhysicalObject netObjB)
			{
				if (netObjA && netObjB)
				{
					SerpentineBeltBehaviour serpentineBeltBehaviour = netObjA.gameObject.AddComponent<SerpentineBeltBehaviour>();
					serpentineBeltBehaviour.Self = netObjA.PhysicalBehaviour;
					serpentineBeltBehaviour.Other = netObjB.PhysicalBehaviour;
				}
			}
		}

		// Token: 0x02000094 RID: 148
		internal static class Link
		{
			// Token: 0x06000360 RID: 864 RVA: 0x0000F53A File Offset: 0x0000D73A
			internal static void Create(Vector2 localOffset, Vector2 otherLocalOffset, NetworkPhysicalObject netObjA, NetworkPhysicalObject netObjB)
			{
				if (netObjA && netObjB)
				{
					PhaseLinkBehaviour phaseLinkBehaviour = netObjA.gameObject.AddComponent<PhaseLinkBehaviour>();
					phaseLinkBehaviour.Other = netObjB.PhysicalBehaviour;
					phaseLinkBehaviour.LocalOffset = localOffset;
					phaseLinkBehaviour.OtherLocalOffset = otherLocalOffset;
				}
			}
		}

		internal static class SliderWire
		{
			internal static void Create(Vector2 startPos, Vector2 endPos, NetworkPhysicalObject fromNetObj, NetworkPhysicalObject toNetObj)
			{
				SliderJoint2D sliderJoint2D = null;
				if (fromNetObj)
				{
					if (toNetObj && fromNetObj.gameObject == toNetObj.gameObject)
					{
						return;
					}
					sliderJoint2D = fromNetObj.gameObject.AddComponent<SliderJoint2D>();
					sliderJoint2D.autoConfigureConnectedAnchor = false;
					sliderJoint2D.anchor = fromNetObj.transform.InverseTransformPoint(startPos);
					if (toNetObj)
					{
						sliderJoint2D.connectedBody = toNetObj.PhysicalBehaviour.rigidbody;
						sliderJoint2D.connectedAnchor = toNetObj.transform.InverseTransformPoint(endPos);
					}
					else
					{
						sliderJoint2D.connectedAnchor = endPos;
					}
				}
				else if (toNetObj)
				{
					sliderJoint2D = toNetObj.gameObject.AddComponent<SliderJoint2D>();
					sliderJoint2D.autoConfigureConnectedAnchor = false;
					sliderJoint2D.anchor = toNetObj.transform.InverseTransformPoint(endPos);
					sliderJoint2D.connectedAnchor = startPos;
				}
				if (sliderJoint2D)
				{
					sliderJoint2D.enableCollision = true;
					sliderJoint2D.autoConfigureAngle = true;
					SliderJointWireBehaviour sliderBehaviour = sliderJoint2D.gameObject.AddComponent<SliderJointWireBehaviour>();
					sliderBehaviour.WireColor = Color.white;
					sliderBehaviour.WireMaterial = Resources.Load<Material>("Materials/SlidePiston");
					sliderBehaviour.WireWidth = 0.1f;
					sliderBehaviour.typedJoint = sliderJoint2D;
				}
			}
		}
	}
}
