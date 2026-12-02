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
		private static readonly List<GoreStringBehaviour> _goreCache = new List<GoreStringBehaviour>(4);
		private static readonly List<Joint2D> _jointCache = new List<Joint2D>(8);
		private static readonly List<WireBehaviour> _wireCache = new List<WireBehaviour>(4);
		private NetworkPhysicalObject _npo;
		private float _nextCheckTime;

		private void Awake()
		{
			this._npo = this.GetComponent<NetworkPhysicalObject>();
			this._nextCheckTime = Time.unscaledTime + (Mathf.Abs(this.GetInstanceID()) % 32) * 0.03125f;
		}

		private void Start()
		{
			if (!LobbyManager.LobbyIsExists)
			{
				return;
			}
			bool isOwner = this._npo != null ? this._npo.IsMine : LobbyManager.IsHost;
			if (!isOwner)
			{
				LockNonGoreJoints();
			}
		}

		private void LockNonGoreJoints()
		{
			_goreCache.Clear();
			this.GetComponents<GoreStringBehaviour>(_goreCache);
			_jointCache.Clear();
			this.GetComponents<Joint2D>(_jointCache);
			for (int i = 0; i < _jointCache.Count; i++)
			{
				Joint2D j = _jointCache[i];
				if (j == null) continue;
				bool isGoreJoint = false;
				for (int g = 0; g < _goreCache.Count; g++)
				{
					if (_goreCache[g] != null && _goreCache[g].Joint == j)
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
				float now = Time.unscaledTime;
				if (now < this._nextCheckTime)
				{
					return;
				}
				this._nextCheckTime = now + 1.0f;

				_goreCache.Clear();
				this.GetComponents<GoreStringBehaviour>(_goreCache);
				for (int g = 0; g < _goreCache.Count; g++)
				{
					GoreStringBehaviour gore = _goreCache[g];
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

				LockNonGoreJoints();

				_wireCache.Clear();
				this.GetComponents<WireBehaviour>(_wireCache);
				for (int w = 0; w < _wireCache.Count; w++)
				{
					WireBehaviour wire = _wireCache[w];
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
