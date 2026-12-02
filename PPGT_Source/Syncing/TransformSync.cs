using System;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	[SkipSerialisation]
	internal class TransformSync : MonoBehaviour
	{
		internal NetworkPhysicalObject NetworkPhysicalObject { get; private set; }

		private void Update()
		{
			if (!this.m_Initialized)
			{
				return;
			}

			bool shouldUseTransformSync = Global.main.Paused || this.NetworkPhysicalObject.RigidbodySync == null;
			if (!shouldUseTransformSync)
			{
				if (this.m_HasReceivedWhilePaused)
				{
					this.m_HasReceivedWhilePaused = false;
					this.m_LastPosition = (this.m_TargetPosition = (this.m_ReceivedPosition = this.NetworkPhysicalObject.transform.position));
					this.m_LastRotation = (this.m_TargetRotation = (this.m_ReceivedRotation = this.NetworkPhysicalObject.transform.rotation.eulerAngles.z));
					this.m_ReceiveTime = Time.unscaledTime;
				}
				return;
			}

			if (this.NetworkPhysicalObject.IsMine)
			{
				this.m_SendTimer += Time.unscaledDeltaTime;
				if (this.m_SendTimer >= Settings.ObjectsPacketPerSecTime)
				{
					this.m_SendTimer = 0f;
					Vector2 pos = this.NetworkPhysicalObject.transform.position;
					float rot = this.NetworkPhysicalObject.transform.rotation.eulerAngles.z;
					if (!ModUtils.Approximately(this.m_LastPosition.x, pos.x, 0.001f)
						|| !ModUtils.Approximately(this.m_LastPosition.y, pos.y, 0.001f)
						|| !ModUtils.Approximately(this.m_LastRotation, rot, 0.001f))
					{
						this.SendTransformPacket(pos, rot, reliable: false);
						this.m_LastPosition = pos;
						this.m_LastRotation = rot;
					}
				}
				return;
			}

			if (this.m_HasReceivedWhilePaused)
			{
				float num = Mathf.Clamp01((Time.unscaledTime - this.m_ReceiveTime) * (float)Settings.ObjectsPacketPerSec);
				Vector2 pos = Vector2.Lerp(this.m_ReceivedPosition, this.m_TargetPosition, num);
				float rot = Mathf.LerpAngle(this.m_ReceivedRotation, this.m_TargetRotation, num);
				base.transform.position = pos;
				base.transform.rotation = Quaternion.Euler(0f, 0f, rot);
				if (this.NetworkPhysicalObject.PhysicalBehaviour != null && this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody != null)
				{
					this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody.position = pos;
					this.NetworkPhysicalObject.PhysicalBehaviour.rigidbody.rotation = rot;
				}
			}
		}

		internal void Initialize(NetworkPhysicalObject networkPhysicalObject)
		{
			if (this.m_Initialized)
			{
				return;
			}
			this.NetworkPhysicalObject = networkPhysicalObject;
			this.m_ReceivedPosition = (this.m_TargetPosition = (this.m_LastPosition = this.NetworkPhysicalObject.transform.position));
			this.m_ReceivedRotation = (this.m_TargetRotation = (this.m_LastRotation = this.NetworkPhysicalObject.transform.rotation.eulerAngles.z));
			this.m_Initialized = true;
		}

		internal void Receive(Vector2 position, float rotation)
		{
			this.m_ReceivedPosition = this.m_TargetPosition;
			this.m_TargetPosition = position;
			this.m_ReceivedRotation = this.m_TargetRotation;
			this.m_TargetRotation = rotation;
			this.m_ReceiveTime = Time.unscaledTime;
			this.m_HasReceivedWhilePaused = true;
		}

		internal void StartPacketSending()
		{
			this.m_SendTimer = Settings.ObjectsPacketPerSecTime;
		}

		internal void StopPacketSending()
		{
			this.m_SendTimer = 0f;
		}

		internal void ForcedSend()
		{
			if (this.m_Initialized)
			{
				Vector2 pos = this.NetworkPhysicalObject.transform.position;
				float rot = this.NetworkPhysicalObject.transform.rotation.eulerAngles.z;
				this.SendTransformPacket(pos, rot, reliable: true);
				this.m_LastPosition = pos;
				this.m_LastRotation = rot;
			}
		}

		private void SendTransformPacket(Vector2 pos, float rot, bool reliable)
		{
			if (!LobbyManager.LobbyIsExists || this.NetworkPhysicalObject.UniqueObject == null)
			{
				return;
			}
			Packet packet = new Packet(PacketType.TransformSync);
			packet.Write(this.NetworkPhysicalObject.UniqueObject.ID);
			packet.Write(pos);
			packet.Write(rot);
			packet.SendToEveryone(reliable ? 1 : 0, 1);
		}

		private bool m_Initialized;
		private Vector2 m_LastPosition;
		private Vector2 m_ReceivedPosition;
		private Vector2 m_TargetPosition;
		private float m_LastRotation;
		private float m_ReceivedRotation;
		private float m_TargetRotation;
		private float m_ReceiveTime;
		private float m_SendTimer;
		private bool m_HasReceivedWhilePaused;
	}
}
