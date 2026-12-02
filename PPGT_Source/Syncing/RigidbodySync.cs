using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.Network;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	[SkipSerialisation]
	internal class RigidbodySync : MonoBehaviour
	{
		internal NetworkPhysicalObject NetworkPhysicalObject { get; private set; }

		private void Update()
		{
			if (this.m_Initialized && (this.NetworkPhysicalObject.IsMine || Global.main.Paused))
			{
				Rigidbody2D rb = this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody;
				this.m_TargetPosition = (this.m_ReceivedPosition = rb.position);
				this.m_TargetVelocity = (this.m_ReceivedVelocity = rb.velocity);
				this.m_TargetRotation = (this.m_ReceivedRotation = rb.rotation);
				this.m_TargetAngularVelocity = (this.m_ReceivedAngularVelocity = rb.angularVelocity);
				this.m_ReceiveTime = Time.time;
			}
		}

		private void FixedUpdate()
		{
			if (!this.m_Initialized || Global.main.Paused)
			{
				return;
			}

			Rigidbody2D rb = this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody;
			if (rb == null)
			{
				return;
			}

			if (this.NetworkPhysicalObject.IsMine)
			{
				this.m_SendTimer += Time.fixedUnscaledDeltaTime;
				if (this.m_SendTimer >= GetEffectiveSendInterval(rb))
				{
					this.m_SendTimer = 0f;
					this.SendStateIfChanged(rb);
				}
				return;
			}

			if (!this.m_HasReceivedPacket)
			{
				return;
			}

			if (rb.bodyType == RigidbodyType2D.Static)
			{
				Vector2 staticPosDelta = rb.position - this.m_TargetPosition;
				float staticRotDelta = Mathf.Abs(Mathf.DeltaAngle(rb.rotation, this.m_TargetRotation));
				if (staticPosDelta.sqrMagnitude >= 0.0001f || staticRotDelta >= 0.05f)
				{
					rb.position = this.m_TargetPosition;
					rb.rotation = this.m_TargetRotation;
					rb.transform.position = new Vector3(this.m_TargetPosition.x, this.m_TargetPosition.y, rb.transform.position.z);
					rb.transform.rotation = Quaternion.Euler(0f, 0f, this.m_TargetRotation);
				}
				return;
			}

			float elapsed = Mathf.Clamp(Time.time - this.m_ReceiveTime, 0f, 2.0f);
			bool isNearlyStationary = this.m_TargetVelocity.sqrMagnitude < 0.05f && Mathf.Abs(this.m_TargetAngularVelocity) < 1.0f;

			// If a moving body has no host packet for >0.25s, let local Box2D physics predict forward naturally with collisions.
			// Settled/stationary bodies stay anchored only when drifted; otherwise let Box2D sleep them.
			if (!isNearlyStationary && elapsed > 0.25f)
			{
				return;
			}

			if (isNearlyStationary)
			{
				Vector2 posDelta = rb.position - this.m_TargetPosition;
				float rotDelta = Mathf.Abs(Mathf.DeltaAngle(rb.rotation, this.m_TargetRotation));
				if (rb.IsSleeping())
				{
					if (posDelta.sqrMagnitude < 0.0025f && rotDelta < 2.0f)
					{
						return;
					}
					rb.WakeUp();
				}
				else if (posDelta.sqrMagnitude < 0.0016f && rb.velocity.sqrMagnitude < 0.01f && rotDelta < 2.0f)
				{
					return;
				}
			}
			else if (elapsed <= 0.25f && rb.IsSleeping())
			{
				rb.WakeUp();
			}

			float now = Time.unscaledTime;
			if (!this.m_IsLimb && now >= this.m_NextJointCheckTime)
			{
				this.m_NextJointCheckTime = now + 1.0f;
				this.m_HasCachedJoint = base.GetComponent<Joint2D>() != null;
			}
			bool hasJoints = this.m_IsLimb || this.m_HasCachedJoint;

			Vector2 nextPos;
			Vector2 nextVel;
			float nextRot;
			float nextAngVel;
			if (isNearlyStationary)
			{
				nextPos = this.m_TargetPosition;
				nextVel = Vector2.zero;
				nextRot = this.m_TargetRotation;
				nextAngVel = 0f;
			}
			else
			{
				// Compensate for one-way network latency (scaled by timeScale) on free-flying bodies
				float oneWayLatency = !hasJoints
					? Mathf.Clamp(NetworkClient.PingMs * 0.0005f, 0f, 0.10f) * Time.timeScale
					: 0f;
				float predTime = elapsed + oneWayLatency;
				Vector2 gravity = rb.bodyType == RigidbodyType2D.Dynamic
					? Physics2D.gravity * rb.gravityScale
					: Vector2.zero;
				float linearDamp = rb.drag > 0f ? Mathf.Exp(-rb.drag * predTime) : 1f;
				float angularDamp = rb.angularDrag > 0f ? Mathf.Exp(-rb.angularDrag * predTime) : 1f;
				Vector2 avgVel = this.m_TargetVelocity * ((1f + linearDamp) * 0.5f);
				nextPos = this.m_TargetPosition + avgVel * predTime + 0.5f * gravity * (predTime * predTime);
				nextVel = this.m_TargetVelocity * linearDamp + gravity * predTime;
				nextRot = this.m_TargetRotation + this.m_TargetAngularVelocity * ((1f + angularDamp) * 0.5f) * predTime;
				nextAngVel = this.m_TargetAngularVelocity * angularDamp;
			}

			PhysicsNormalizer.ApplyRemoteCorrection(rb, nextPos, nextVel, nextRot, nextAngVel, hasJoints, isNearlyStationary);
		}

		internal void Initialize(NetworkPhysicalObject networkPhysicalObject)
		{
			if (this.m_Initialized)
			{
				return;
			}
			this.NetworkPhysicalObject = networkPhysicalObject;
			Rigidbody2D rb = this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody;
			this.m_ReceivedPosition = (this.m_TargetPosition = (this.m_LastPosition = rb.position));
			this.m_ReceivedVelocity = (this.m_TargetVelocity = (this.m_LastVelocity = rb.velocity));
			this.m_ReceivedRotation = (this.m_TargetRotation = (this.m_LastRotation = rb.rotation));
			this.m_ReceivedAngularVelocity = (this.m_TargetAngularVelocity = (this.m_LastAngularVelocity = rb.angularVelocity));
			this.m_IsLimb = base.GetComponent<LimbBehaviour>() != null;
			uint id = networkPhysicalObject.UniqueObject != null ? networkPhysicalObject.UniqueObject.ID : 0U;
			this.m_SendTimer = (id % 8U) * (Settings.ObjectsPacketPerSecTime * 0.125f);
			this.m_NextJointCheckTime = Time.unscaledTime + (id % 32U) * 0.03125f;
			this.m_Initialized = true;
		}

		internal void ResetSequence()
		{
			this.m_HasSeq = false;
		}

		internal void Receive(Vector2 position, Vector2 velocity, float rotation, float angularVelocity, ushort seq = 0, bool hasSeq = false)
		{
			if (!this.m_Initialized || !PhysicsNormalizer.IsFinite(position) || !PhysicsNormalizer.IsFinite(velocity) || !PhysicsNormalizer.IsFinite(rotation) || !PhysicsNormalizer.IsFinite(angularVelocity))
			{
				return;
			}
			float now = Time.time;
			if (hasSeq && this.m_HasSeq && (now - this.m_ReceiveTime <= 0.25f) && (short)(seq - this.m_LastRecvSeq) <= 0)
			{
				return;
			}
			if (hasSeq)
			{
				this.m_LastRecvSeq = seq;
				this.m_HasSeq = true;
			}
			this.m_TargetPosition = position;
			this.m_TargetVelocity = velocity;
			this.m_TargetRotation = rotation;
			this.m_TargetAngularVelocity = angularVelocity;
			this.m_ReceiveTime = now;
			this.m_HasReceivedPacket = true;
		}

		internal void StartPacketSending()
		{
			uint id = this.NetworkPhysicalObject != null && this.NetworkPhysicalObject.UniqueObject != null ? this.NetworkPhysicalObject.UniqueObject.ID : 0U;
			this.m_SendTimer = (id % 8U) * (Settings.ObjectsPacketPerSecTime * 0.125f);
		}

		internal void StopPacketSending()
		{
			this.m_WasMoving = false;
			this.m_SendTimer = 0f;
		}

		internal void SendImmediateReliable()
		{
			if (!this.m_Initialized || !LobbyManager.LobbyIsExists || this.NetworkPhysicalObject.UniqueObject == null)
			{
				return;
			}
			Rigidbody2D rb = this.NetworkPhysicalObject.PhysicalBehaviour != null ? this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody : null;
			if (rb == null)
			{
				return;
			}
			this.SendStatePacket(rb, rb.velocity, rb.angularVelocity, reliable: true);
			this.m_LastPosition = rb.position;
			this.m_LastVelocity = rb.velocity;
			this.m_LastRotation = rb.rotation;
			this.m_LastAngularVelocity = rb.angularVelocity;
		}

		private static float GetEffectiveSendInterval(Rigidbody2D rb)
		{
			float baseInterval = Settings.ObjectsPacketPerSecTime;
			bool isFastMoving = rb.velocity.sqrMagnitude > 1.0f || Mathf.Abs(rb.angularVelocity) > 15.0f;
			int count = NetworkPhysicalObject.Count;
			if (count > 400)
			{
				return Mathf.Max(baseInterval, isFastMoving ? 0.05f : 0.10f);
			}
			if (count > 200)
			{
				return Mathf.Max(baseInterval, isFastMoving ? 0.04f : 0.0667f);
			}
			if (count > 80)
			{
				return Mathf.Max(baseInterval, isFastMoving ? baseInterval : 0.04f);
			}
			return baseInterval;
		}

		private void SendStateIfChanged(Rigidbody2D rb)
		{
			bool moved = !ModUtils.Approximately(this.m_LastPosition.x, rb.position.x, 0.002f)
				|| !ModUtils.Approximately(this.m_LastPosition.y, rb.position.y, 0.002f)
				|| !ModUtils.Approximately(this.m_LastVelocity.x, rb.velocity.x, 0.005f)
				|| !ModUtils.Approximately(this.m_LastVelocity.y, rb.velocity.y, 0.005f)
				|| !ModUtils.Approximately(this.m_LastRotation, rb.rotation, 0.05f)
				|| !ModUtils.Approximately(this.m_LastAngularVelocity, rb.angularVelocity, 0.05f);

			if (moved || this.m_WasMoving)
			{
				bool settling = !moved && this.m_WasMoving;
				this.SendStatePacket(
					rb,
					settling ? Vector2.zero : rb.velocity,
					settling ? 0f : rb.angularVelocity,
					reliable: settling);
				this.m_LastPosition = rb.position;
				this.m_LastVelocity = rb.velocity;
				this.m_LastRotation = rb.rotation;
				this.m_LastAngularVelocity = rb.angularVelocity;
				this.m_WasMoving = moved;
			}
		}

		private void SendStatePacket(Rigidbody2D rb, Vector2 velocity, float angularVelocity, bool reliable)
		{
			if (!LobbyManager.LobbyIsExists || this.NetworkPhysicalObject.UniqueObject == null)
			{
				return;
			}
			if (!PhysicsNormalizer.IsFinite(rb.position) || !PhysicsNormalizer.IsFinite(velocity) || !PhysicsNormalizer.IsFinite(rb.rotation) || !PhysicsNormalizer.IsFinite(angularVelocity))
			{
				return;
			}
			Packet packet = new Packet(PacketType.RigidbodySync);
			packet.Write(this.NetworkPhysicalObject.UniqueObject.ID);
			packet.Write(rb.position);
			packet.Write(velocity);
			packet.Write(rb.rotation);
			packet.Write(angularVelocity);
			packet.Write(++this.m_SendSeq);
			packet.SendToEveryone(reliable ? 1 : 0, 1);
		}

		private bool m_Initialized;
		private bool m_IsLimb;
		private bool m_HasCachedJoint;
		private float m_NextJointCheckTime;
		private bool m_HasSeq;
		private ushort m_SendSeq;
		private ushort m_LastRecvSeq;
		private bool m_HasReceivedPacket;
		private bool m_WasMoving;
		private float m_SendTimer;
		private float m_LastAngularVelocity;
		private float m_ReceivedAngularVelocity;
		private float m_TargetAngularVelocity;
		private Vector2 m_LastPosition;
		private Vector2 m_ReceivedPosition;
		private Vector2 m_TargetPosition;
		private float m_LastRotation;
		private float m_ReceivedRotation;
		private float m_TargetRotation;
		private Vector2 m_LastVelocity;
		private Vector2 m_ReceivedVelocity;
		private Vector2 m_TargetVelocity;
		private float m_ReceiveTime;
	}
}
