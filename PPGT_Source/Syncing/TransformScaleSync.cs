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

			float num = Mathf.Clamp01((Time.unscaledTime - this.m_ReceiveTime) * (float)Settings.ObjectsPacketPerSec);
			base.transform.localScale = Vector2.Lerp(this.m_ReceivedScale, this.m_TargetScale, num);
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
		private float m_SendTimer;
		private Vector2 m_LastScale;
		private Vector2 m_ReceivedScale;
		private Vector2 m_TargetScale;
		private float m_ReceiveTime;
	}
}
