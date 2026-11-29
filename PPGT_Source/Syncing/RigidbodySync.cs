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

		internal static float PlaybackBufferDelay => Mathf.Clamp(Mathf.Max(Settings.ObjectsPacketPerSecTime, 0.001f) * 3.0f, 0.05f, 0.10f);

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

			float interval = Mathf.Max(Settings.ObjectsPacketPerSecTime, 0.001f);
			float bufferDelay = PlaybackBufferDelay;
			float targetPlayTime = Time.unscaledTime - bufferDelay;

			if (this.m_PlayTime <= 0f || Mathf.Abs(targetPlayTime - this.m_PlayTime) > 0.25f)
			{
				this.m_PlayTime = targetPlayTime;
			}
			else
			{
				float drift = targetPlayTime - this.m_PlayTime;
				this.m_PlayTime += Time.fixedUnscaledDeltaTime + drift * 0.1f;
			}

			while (this.m_Snapshots.Count > 0 && this.m_Snapshots.Peek().Time <= this.m_PlayTime)
			{
				StateSnapshot snap = this.m_Snapshots.Dequeue();
				this.m_ReceivedPosition = snap.Pos;
				this.m_ReceivedVelocity = snap.Vel;
				this.m_ReceivedRotation = snap.Rot;
				this.m_ReceivedAngularVelocity = snap.AngVel;
				this.m_PrevSnapshotTime = snap.Time;
			}

			Vector2 nextPos;
			float nextRot;
			Vector2 nextVel;
			float nextAngVel;
			float elapsed = Time.unscaledTime - this.m_ReceiveTime;

			if (this.m_Snapshots.Count > 0)
			{
				StateSnapshot next = this.m_Snapshots.Peek();
				this.m_TargetPosition = next.Pos;
				this.m_TargetVelocity = next.Vel;
				this.m_TargetRotation = next.Rot;
				this.m_TargetAngularVelocity = next.AngVel;

				float span = Mathf.Max(0.001f, next.Time - this.m_PrevSnapshotTime);
				float t = Mathf.Clamp01((this.m_PlayTime - this.m_PrevSnapshotTime) / span);
				nextPos = Vector2.Lerp(this.m_ReceivedPosition, next.Pos, t);
				nextRot = Mathf.LerpAngle(this.m_ReceivedRotation, next.Rot, t);
				nextVel = Vector2.Lerp(this.m_ReceivedVelocity, next.Vel, t);
				nextAngVel = Mathf.Lerp(this.m_ReceivedAngularVelocity, next.AngVel, t);
			}
			else if (elapsed <= 0.15f)
			{
				float overshoot = Mathf.Max(0f, elapsed - interval);
				float damping = Mathf.Clamp01(1f - overshoot * 6f);
				nextPos = this.m_TargetPosition + this.m_TargetVelocity * (overshoot * damping * 0.5f);
				nextRot = this.m_TargetRotation + this.m_TargetAngularVelocity * (overshoot * damping * 0.5f);
				nextVel = this.m_TargetVelocity * damping;
				nextAngVel = this.m_TargetAngularVelocity * damping;
			}
			else
			{
				nextPos = this.m_TargetPosition;
				nextRot = this.m_TargetRotation;
				nextVel = Vector2.zero;
				nextAngVel = 0f;
			}

			if (elapsed <= 0.25f && rb.IsSleeping())
			{
				rb.WakeUp();
			}

			if (rb.interpolation != RigidbodyInterpolation2D.Interpolate)
			{
				rb.interpolation = RigidbodyInterpolation2D.Interpolate;
			}

			// Velocity-based soft deviation correction: let Box2D + RigidbodyInterpolation2D integrate smoothly without position-teleport jitter
			float posError = Vector2.Distance(rb.position, nextPos);
			if (posError > 1.5f)
			{
				rb.position = nextPos;
				rb.rotation = nextRot;
				rb.velocity = nextVel;
				rb.angularVelocity = nextAngVel;
			}
			else if (rb.bodyType == RigidbodyType2D.Kinematic)
			{
				rb.MovePosition(nextPos);
				rb.MoveRotation(nextRot);
				rb.velocity = nextVel;
				rb.angularVelocity = nextAngVel;
			}
			else
			{
				float dt = Mathf.Max(Time.fixedDeltaTime, 0.001f);
				float gain = Mathf.Min(25f, 0.6f / dt);
				Vector2 posCorrectionVel = (nextPos - rb.position) * gain;
				Vector2 gravityComp = -Physics2D.gravity * (rb.gravityScale * dt);
				float rotDiff = Mathf.DeltaAngle(rb.rotation, nextRot);
				rb.velocity = nextVel + posCorrectionVel + gravityComp;
				rb.angularVelocity = nextAngVel + rotDiff * gain;
			}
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
			this.m_Initialized = true;
		}

		private static bool IsFinite(Vector2 v)
		{
			return !float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.y);
		}

		private static bool IsFinite(float f)
		{
			return !float.IsNaN(f) && !float.IsInfinity(f);
		}

		internal void Receive(Vector2 position, Vector2 velocity, float rotation, float angularVelocity)
		{
			if (!this.m_Initialized || !IsFinite(position) || !IsFinite(velocity) || !IsFinite(rotation) || !IsFinite(angularVelocity))
			{
				return;
			}
			float now = Time.unscaledTime;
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
			if (!IsFinite(rb.position) || !IsFinite(velocity) || !IsFinite(rb.rotation) || !IsFinite(angularVelocity))
			{
				return;
			}
			Packet packet = new Packet(PacketType.RigidbodySync);
			packet.Write(this.NetworkPhysicalObject.UniqueObject.ID);
			packet.Write(rb.position);
			packet.Write(velocity);
			packet.Write(rb.rotation);
			packet.Write(angularVelocity);
			packet.SendToEveryone(reliable ? 1 : 0, 1);
		}

		private bool m_Initialized;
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
