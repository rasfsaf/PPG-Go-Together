using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	[SkipSerialisation]
	internal class RigidbodySync : MonoBehaviour
	{
		private struct StateSnapshot
		{
			internal float Time;
			internal Vector2 Pos;
			internal Vector2 Vel;
			internal float Rot;
			internal float AngVel;
		}

		private readonly Queue<StateSnapshot> m_Snapshots = new Queue<StateSnapshot>();
		private float m_PlayTime;
		private float m_PrevSnapshotTime;

		internal static float PlaybackBufferDelay => 0f;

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
				this.m_ReceiveTime = Time.unscaledTime;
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
				if (this.m_SendTimer >= Settings.ObjectsPacketPerSecTime)
				{
					this.m_SendTimer = 0f;
					this.SendStateIfChanged(rb);
				}
				return;
			}

			if (rb.bodyType == RigidbodyType2D.Static || !this.m_HasReceivedPacket)
			{
				return;
			}

			float elapsed = Mathf.Clamp(Time.unscaledTime - this.m_ReceiveTime, 0f, 2.0f);

			if (elapsed <= 0.25f && rb.IsSleeping())
			{
				rb.WakeUp();
			}

			if (rb.interpolation != RigidbodyInterpolation2D.Interpolate)
			{
				rb.interpolation = RigidbodyInterpolation2D.Interpolate;
			}

			bool isNearlyStationary = this.m_TargetVelocity.sqrMagnitude < 0.05f;
			// If a moving body has no host packet for >0.25s, let local Box2D physics predict forward naturally with collisions.
			// Settled/stationary bodies always stay anchored to their last host pose so attachments/ragdolls don't drift.
			if (!isNearlyStationary && elapsed > 0.25f)
			{
				return;
			}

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
				Vector2 gravity = rb.bodyType == RigidbodyType2D.Dynamic
					? Physics2D.gravity * rb.gravityScale
					: Vector2.zero;
				nextPos = this.m_TargetPosition + this.m_TargetVelocity * elapsed + 0.5f * gravity * (elapsed * elapsed);
				nextVel = this.m_TargetVelocity + gravity * elapsed;
				nextRot = this.m_TargetRotation + this.m_TargetAngularVelocity * elapsed;
				nextAngVel = this.m_TargetAngularVelocity;
			}

			float now = Time.unscaledTime;
			if (!this.m_IsLimb && now >= this.m_NextJointCheckTime)
			{
				this.m_NextJointCheckTime = now + 0.25f;
				this.m_HasCachedJoint = base.GetComponent<Joint2D>() != null;
			}
			bool hasJoints = this.m_IsLimb || this.m_HasCachedJoint;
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
			float now = Time.unscaledTime;
			if (hasSeq && this.m_HasSeq && (now - this.m_ReceiveTime <= 0.25f) && (short)(seq - this.m_LastRecvSeq) <= 0)
			{
				return;
			}
			if (hasSeq)
			{
				this.m_LastRecvSeq = seq;
				this.m_HasSeq = true;
			}
			if (this.m_Snapshots.Count == 0 && now - this.m_ReceiveTime > 0.25f)
			{
				Rigidbody2D rb = this.NetworkPhysicalObject.PhysicalBehaviour != null ? this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody : null;
				if (rb != null)
				{
					this.m_ReceivedPosition = rb.position;
					this.m_ReceivedVelocity = rb.velocity;
					this.m_ReceivedRotation = rb.rotation;
					this.m_ReceivedAngularVelocity = rb.angularVelocity;
					this.m_PrevSnapshotTime = now - Settings.ObjectsPacketPerSecTime;
				}
			}
			this.m_Snapshots.Enqueue(new StateSnapshot
			{
				Time = now,
				Pos = position,
				Vel = velocity,
				Rot = rotation,
				AngVel = angularVelocity
			});
			while (this.m_Snapshots.Count > 8)
			{
				this.m_Snapshots.Dequeue();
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
			this.m_SendTimer = Settings.ObjectsPacketPerSecTime;
			this.m_Snapshots.Clear();
			this.m_PlayTime = 0f;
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

		private void SendStateIfChanged(Rigidbody2D rb)
		{
			bool moved = !ModUtils.Approximately(this.m_LastPosition.x, rb.position.x, 0.001f)
				|| !ModUtils.Approximately(this.m_LastPosition.y, rb.position.y, 0.001f)
				|| !ModUtils.Approximately(this.m_LastVelocity.x, rb.velocity.x, 0.001f)
				|| !ModUtils.Approximately(this.m_LastVelocity.y, rb.velocity.y, 0.001f)
				|| !ModUtils.Approximately(this.m_LastRotation, rb.rotation, 0.001f)
				|| !ModUtils.Approximately(this.m_LastAngularVelocity, rb.angularVelocity, 0.001f);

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
