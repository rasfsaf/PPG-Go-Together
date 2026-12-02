using System;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	[SkipSerialisation]
	internal class TransformScaleSync : MonoBehaviour
	{
		internal NetworkPhysicalObject NetworkPhysicalObject { get; private set; }

		private void Start()
		{
			if (this.m_Initialized)
			{
				this.m_ReceivedScale = (this.m_TargetScale = (this.m_LastScale = this.NetworkPhysicalObject.transform.localScale));
				this.m_CanSendPacket = true;
			}
		}

		private void Update()
		{
			if (!this.m_Initialized)
			{
				return;
			}

			if (this.NetworkPhysicalObject.IsMine)
			{
				this.m_TargetScale = (this.m_ReceivedScale = this.NetworkPhysicalObject.transform.localScale);
				if (this.m_CanSendPacket && LobbyManager.LobbyIsExists)
				{
					this.m_SendTimer += Time.unscaledDeltaTime;
					if (this.m_SendTimer >= Settings.ObjectsPacketPerSecTime)
					{
						this.m_SendTimer = 0f;
						Vector2 scale = this.NetworkPhysicalObject.transform.localScale;
						if (!ModUtils.Approximately(this.m_LastScale.x, scale.x, 0.001f) || !ModUtils.Approximately(this.m_LastScale.y, scale.y, 0.001f))
						{
							Packet packet = new Packet(PacketType.TransformScaleSync);
							packet.Write(this.NetworkPhysicalObject.UniqueObject.ID);
							packet.Write(scale);
							packet.SendToEveryone(0, 1);
							this.m_LastScale = scale;
						}
					}
				}
				return;
			}

			if (this.m_HasActiveLerp)
			{
				float num = Mathf.Clamp01((Time.unscaledTime - this.m_ReceiveTime) * (float)Settings.ObjectsPacketPerSec);
				Vector2 nextScale = num >= 1f
					? this.m_TargetScale
					: Vector2.Lerp(this.m_ReceivedScale, this.m_TargetScale, num);
				Vector3 currentScale = base.transform.localScale;
				if (!ModUtils.Approximately(currentScale.x, nextScale.x, 0.0001f) || !ModUtils.Approximately(currentScale.y, nextScale.y, 0.0001f))
				{
					base.transform.localScale = nextScale;
				}
				if (num >= 1f)
				{
					this.m_HasActiveLerp = false;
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
			this.m_Initialized = true;
		}

		internal void Receive(Vector2 scale)
		{
			this.m_ReceivedScale = this.m_TargetScale;
			this.m_TargetScale = scale;
			this.m_ReceiveTime = Time.unscaledTime;
			this.m_HasActiveLerp = true;
		}

		internal void StartPacketSending()
		{
			this.m_SendTimer = Settings.ObjectsPacketPerSecTime;
		}

		internal void StopPacketSending()
		{
			this.m_SendTimer = 0f;
		}

		private bool m_CanSendPacket;
		private bool m_Initialized;
		private bool m_HasActiveLerp;
		private float m_SendTimer;
		private Vector2 m_LastScale;
		private Vector2 m_ReceivedScale;
		private Vector2 m_TargetScale;
		private float m_ReceiveTime;
	}
}
