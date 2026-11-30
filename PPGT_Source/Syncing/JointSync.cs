using System;
using System.Collections.Generic;
using System.Reflection;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x02000026 RID: 38
	[SkipSerialisation]
	internal class JointSync : MonoBehaviour
	{
		private static readonly MethodInfo DestroyGoreJointMethod = typeof(GoreStringBehaviour).GetMethod("DestroyJoint", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		private static readonly MethodInfo WireJointBrokenMethod = typeof(WireBehaviour).GetMethod("JointBroken", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

		private struct BreakLimits
		{
			internal float Force;
			internal float Torque;
		}

		private readonly Dictionary<Joint2D, BreakLimits> _savedLimits = new Dictionary<Joint2D, BreakLimits>();
		private NetworkPhysicalObject _npo;

		private void Awake()
		{
			this._npo = this.GetComponent<NetworkPhysicalObject>();
		}

		private void FixedUpdate()
		{
			if (!LobbyManager.LobbyIsExists)
			{
				return;
			}
			bool isOwner = this._npo != null ? this._npo.IsMine : LobbyManager.IsHost;
			if (!isOwner)
			{
				GoreStringBehaviour[] gores = this.GetComponents<GoreStringBehaviour>();
				for (int g = 0; g < gores.Length; g++)
				{
					GoreStringBehaviour gore = gores[g];
					if (gore != null && gore.Joint != null)
					{
						if (gore.Other == null || Vector2.Distance(this.transform.position, gore.Other.position) > 4.0f)
						{
							if (DestroyGoreJointMethod != null)
							{
								DestroyGoreJointMethod.Invoke(gore, null);
							}
						}
					}
				}

				foreach (Joint2D j in this.GetComponents<Joint2D>())
				{
					if (j == null) continue;
					bool isGoreJoint = false;
					for (int g = 0; g < gores.Length; g++)
					{
						if (gores[g] != null && gores[g].Joint == j)
						{
							isGoreJoint = true;
							break;
						}
					}
					if (isGoreJoint) continue;
					if (!float.IsPositiveInfinity(j.breakForce) || !float.IsPositiveInfinity(j.breakTorque))
					{
						if (!this._savedLimits.ContainsKey(j))
						{
							this._savedLimits[j] = new BreakLimits { Force = j.breakForce, Torque = j.breakTorque };
						}
						j.breakForce = float.PositiveInfinity;
						j.breakTorque = float.PositiveInfinity;
					}
				}

				foreach (WireBehaviour wire in this.GetComponents<WireBehaviour>())
				{
					if (wire != null && wire.untypedJoint != null && wire.untypedJoint.connectedBody == null && wire.otherPhysicalBehaviour == null)
					{
						if (WireJointBrokenMethod != null)
						{
							WireJointBrokenMethod.Invoke(wire, null);
						}
					}
				}
			}
			else if (this._savedLimits.Count > 0)
			{
				foreach (KeyValuePair<Joint2D, BreakLimits> kv in this._savedLimits)
				{
					if (kv.Key != null)
					{
						kv.Key.breakForce = kv.Value.Force;
						kv.Key.breakTorque = kv.Value.Torque;
					}
				}
				this._savedLimits.Clear();
			}
		}

		// Token: 0x0600015A RID: 346 RVA: 0x00008D0C File Offset: 0x00006F0C
		private void OnJointBreak2D(Joint2D joint)
		{
			if (!LobbyManager.LobbyIsExists)
			{
				return;
			}
			bool isOwner = this._npo != null ? this._npo.IsMine : LobbyManager.IsHost;
			if (!isOwner)
			{
				return;
			}
			uint num;
			if (JointBase.TryGetId(joint, out num))
			{
				Packet packet = new Packet(PacketType.JointBreak);
				packet.Write(num);
				packet.SendToEveryone(1);
				JointBase.Remove(num);
			}
		}
	}
}
