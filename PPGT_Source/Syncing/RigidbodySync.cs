using System;
using PPGT.LobbySystem;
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
				this.m_ReceiveTime = Time.unscaledTime;
			}
		}

		private float m_PredictiveWakeupUntil;
		private float m_SpawnGraceUntil;

		internal void TriggerPredictiveWakeup(float durationSec = 0.12f)
		{
			float until = Time.unscaledTime + durationSec;
			if (until > this.m_PredictiveWakeupUntil)
			{
				this.m_PredictiveWakeupUntil = until;
			}
			Rigidbody2D rb = this.NetworkPhysicalObject != null && this.NetworkPhysicalObject.PhysicalBehaviour != null
				? this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody
				: null;
			if (rb != null && rb.bodyType == RigidbodyType2D.Kinematic && this.GetComponent<FreezeBehaviour>() == null)
			{
				rb.bodyType = RigidbodyType2D.Dynamic;
				rb.WakeUp();
			}
		}

		private void SyncProxyBodyType(Rigidbody2D rb)
		{
			if (rb == null || rb.bodyType == RigidbodyType2D.Static || this.GetComponent<FreezeBehaviour>() != null)
			{
				return;
			}
			bool hasJointOrLimb = this.GetComponent<Joint2D>() != null || this.GetComponent<LimbBehaviour>() != null;
			bool shouldBeDynamic = this.NetworkPhysicalObject.IsMine
				|| hasJointOrLimb
				|| Time.unscaledTime < this.m_PredictiveWakeupUntil
				|| Time.unscaledTime < this.m_SpawnGraceUntil;
			if (shouldBeDynamic)
			{
				if (rb.bodyType == RigidbodyType2D.Kinematic)
				{
					rb.bodyType = RigidbodyType2D.Dynamic;
					rb.WakeUp();
				}
			}
			else if (rb.bodyType == RigidbodyType2D.Dynamic)
			{
				rb.bodyType = RigidbodyType2D.Kinematic;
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

			this.SyncProxyBodyType(rb);

			if (this.NetworkPhysicalObject.IsMine)
			{
				IslandAuthority.CheckLookaheadMerge(this.NetworkPhysicalObject, rb);
				this.m_SendTimer += Time.fixedUnscaledDeltaTime;
				if (this.m_SendTimer >= Settings.ObjectsPacketPerSecTime)
				{
					this.m_SendTimer = 0f;
					this.SendStateIfChanged(rb);
				}
				return;
			}

			if (rb.bodyType == RigidbodyType2D.Static)
			{
				return;
			}

			float interval = Mathf.Max(Settings.ObjectsPacketPerSecTime * 1.35f, 0.02f);
			float elapsed = Time.unscaledTime - this.m_ReceiveTime;
			Vector2 nextPos;
			float nextRot;
			Vector2 nextVel;
			float nextAngVel;

			if (elapsed <= interval)
			{
				float num = Mathf.Clamp01(elapsed / interval);
				nextPos = Vector2.Lerp(this.m_ReceivedPosition, this.m_TargetPosition, num);
				nextRot = Mathf.LerpAngle(this.m_ReceivedRotation, this.m_TargetRotation, num);
				nextVel = Vector2.Lerp(this.m_ReceivedVelocity, this.m_TargetVelocity, num);
				nextAngVel = Mathf.Lerp(this.m_ReceivedAngularVelocity, this.m_TargetAngularVelocity, num);
			}
			else if (elapsed <= 0.20f)
			{
				// Gentle velocity coasting on jitter without snapping
				float overshoot = elapsed - interval;
				float damping = Mathf.Clamp01(1f - overshoot * 5f);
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

			if (elapsed <= 0.25f && rb.bodyType == RigidbodyType2D.Dynamic && rb.IsSleeping())
			{
				rb.WakeUp();
			}

			rb.position = nextPos;
			rb.rotation = nextRot;
			rb.velocity = nextVel;
			rb.angularVelocity = nextAngVel;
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
			this.m_SpawnGraceUntil = Time.unscaledTime + 0.5f;
			this.m_Initialized = true;
		}

		internal void Receive(Vector2 position, Vector2 velocity, float rotation, float angularVelocity)
		{
			if (!this.m_Initialized)
			{
				return;
			}
			Rigidbody2D rb = this.NetworkPhysicalObject.PhysicalBehaviour != null ? this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody : null;
			if (rb != null)
			{
				this.m_ReceivedPosition = rb.position;
				this.m_ReceivedVelocity = rb.velocity;
				this.m_ReceivedRotation = rb.rotation;
				this.m_ReceivedAngularVelocity = rb.angularVelocity;
			}
			else
			{
				this.m_ReceivedPosition = this.m_TargetPosition;
				this.m_ReceivedVelocity = this.m_TargetVelocity;
				this.m_ReceivedRotation = this.m_TargetRotation;
				this.m_ReceivedAngularVelocity = this.m_TargetAngularVelocity;
			}
			this.m_TargetPosition = position;
			this.m_TargetVelocity = velocity;
			this.m_TargetRotation = rotation;
			this.m_TargetAngularVelocity = angularVelocity;
			this.m_ReceiveTime = Time.unscaledTime;
		}

		internal void StartPacketSending()
		{
			this.m_SendTimer = Settings.ObjectsPacketPerSecTime;
			Rigidbody2D rb = this.NetworkPhysicalObject != null && this.NetworkPhysicalObject.PhysicalBehaviour != null
				? this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody
				: null;
			if (rb != null)
			{
				this.SyncProxyBodyType(rb);
			}
		}

		internal void StopPacketSending()
		{
			this.m_WasMoving = false;
			this.m_SendTimer = 0f;
			Rigidbody2D rb = this.NetworkPhysicalObject != null && this.NetworkPhysicalObject.PhysicalBehaviour != null
				? this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody
				: null;
			if (rb != null)
			{
				this.SyncProxyBodyType(rb);
			}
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
			Packet packet = new Packet(PacketType.RigidbodySync);
			packet.Write(this.NetworkPhysicalObject.UniqueObject.ID);
			packet.Write(rb.position);
			packet.Write(velocity);
			packet.Write(rb.rotation);
			packet.Write(angularVelocity);
			packet.SendToEveryone(reliable ? 1 : 0, 1);
		}

		private bool m_Initialized;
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
