using System;
using System.Collections;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x0200002B RID: 43
	[SkipSerialisation]
	internal class PhysicalPropertiesSync : MonoBehaviour
	{
		// Token: 0x17000030 RID: 48
		// (get) Token: 0x06000191 RID: 401 RVA: 0x00009509 File Offset: 0x00007709
		// (set) Token: 0x06000192 RID: 402 RVA: 0x00009511 File Offset: 0x00007711
		internal NetworkPhysicalObject NetworkPhysicalObject { get; private set; }

		// Token: 0x06000193 RID: 403 RVA: 0x0000951C File Offset: 0x0000771C
		private void Update()
		{
			if (this.m_Initialized && this.m_HasActiveLerp && LobbyManager.LobbyIsExists && !LobbyManager.IsHost)
			{
				float num = Mathf.Clamp01((Time.unscaledTime - this.m_ReceiveTime) * (float)Settings.PropertiesPacketPerSec);
				if (num >= 1f)
				{
					this.NetworkPhysicalObject.PhysicalBehaviour.Temperature = this.m_TargetTemperature;
					this.NetworkPhysicalObject.PhysicalBehaviour.Charge = this.m_TargetCharge;
					this.NetworkPhysicalObject.PhysicalBehaviour.BurnIntensity = this.m_TargetBurnIntensity;
					this.m_HasActiveLerp = false;
				}
				else
				{
					this.NetworkPhysicalObject.PhysicalBehaviour.Temperature = Mathf.Lerp(this.m_ReceivedTemperature, this.m_TargetTemperature, num);
					this.NetworkPhysicalObject.PhysicalBehaviour.Charge = Mathf.Lerp(this.m_ReceivedCharge, this.m_TargetCharge, num);
					this.NetworkPhysicalObject.PhysicalBehaviour.BurnIntensity = Mathf.Lerp(this.m_ReceivedBurnIntensity, this.m_TargetBurnIntensity, num);
				}
			}
		}

		// Token: 0x06000194 RID: 404 RVA: 0x000095C0 File Offset: 0x000077C0
		internal void Initialize(NetworkPhysicalObject networkPhysicalObject)
		{
			if (this.m_Initialized)
			{
				return;
			}
			this.NetworkPhysicalObject = networkPhysicalObject;
			this.m_ReceivedTemperature = (this.m_TargetTemperature = (this.m_LastTemperature = this.NetworkPhysicalObject.PhysicalBehaviour.Temperature));
			this.m_ReceivedCharge = (this.m_TargetCharge = (this.m_LastCharge = this.NetworkPhysicalObject.PhysicalBehaviour.Charge));
			this.m_ReceivedBurnIntensity = (this.m_TargetBurnIntensity = (this.m_LastBurnIntensity = this.NetworkPhysicalObject.PhysicalBehaviour.BurnIntensity));
			this.m_LastOnFire = this.NetworkPhysicalObject.PhysicalBehaviour.OnFire;
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost)
			{
				base.StartCoroutine(this.SendPacket());
			}
			this.m_Initialized = true;
		}

		// Token: 0x06000195 RID: 405 RVA: 0x00009678 File Offset: 0x00007878
		internal void Receive(float temperature, float charge, float burnIntensity, bool onFire)
		{
			this.m_ReceivedTemperature = this.m_TargetTemperature;
			this.m_TargetTemperature = temperature;
			this.m_ReceivedCharge = this.m_TargetCharge;
			this.m_TargetCharge = charge;
			this.m_ReceivedBurnIntensity = this.m_TargetBurnIntensity;
			this.m_TargetBurnIntensity = burnIntensity;
			this.m_ReceiveTime = Time.unscaledTime;
			this.m_HasActiveLerp = true;

			PhysicalBehaviour pb = this.NetworkPhysicalObject != null ? this.NetworkPhysicalObject.PhysicalBehaviour : null;
			if (pb != null && pb.OnFire != onFire)
			{
				using (Patcher.BeginRemoteFireScope())
				{
					if (onFire)
					{
						pb.SendMessage("IgniteInternal", true, SendMessageOptions.DontRequireReceiver);
					}
					else
					{
						pb.Extinguish();
					}
				}
			}
		}

		// Token: 0x06000196 RID: 406 RVA: 0x000096C9 File Offset: 0x000078C9
		private IEnumerator SendPacket()
		{
			for (;;)
			{
				if (this.m_Initialized && LobbyManager.LobbyIsExists && LobbyManager.IsHost)
				{
					PhysicalBehaviour pb = this.NetworkPhysicalObject.PhysicalBehaviour;
					if (!ModUtils.Approximately(this.m_LastTemperature, pb.Temperature, 0.1f) || !ModUtils.Approximately(this.m_LastCharge, pb.Charge, 0.01f) || !ModUtils.Approximately(this.m_LastBurnIntensity, pb.BurnIntensity, 0.01f) || this.m_LastOnFire != pb.OnFire)
					{
						Packet packet = new Packet(PacketType.ObjectPhysProperties);
						packet.Write(this.NetworkPhysicalObject.UniqueObject.ID);
						packet.Write(pb.Temperature);
						packet.Write(pb.Charge);
						packet.Write(pb.BurnIntensity);
						packet.Write(pb.OnFire);
						packet.SendToEveryone(0, 1);
						this.m_LastTemperature = pb.Temperature;
						this.m_LastCharge = pb.Charge;
						this.m_LastBurnIntensity = pb.BurnIntensity;
						this.m_LastOnFire = pb.OnFire;
					}
					yield return new WaitForSecondsRealtime(Settings.PropertiesPacketPerSecTime);
				}
				yield return null;
			}
		}

		private bool m_LastOnFire;

		// Token: 0x040000AA RID: 170
		private bool m_Initialized;
		private bool m_HasActiveLerp;

		// Token: 0x040000AB RID: 171
		private float m_LastBurnIntensity;

		// Token: 0x040000AC RID: 172
		private float m_ReceivedBurnIntensity;

		// Token: 0x040000AD RID: 173
		private float m_TargetBurnIntensity;

		// Token: 0x040000AE RID: 174
		private float m_LastCharge;

		// Token: 0x040000AF RID: 175
		private float m_ReceivedCharge;

		// Token: 0x040000B0 RID: 176
		private float m_TargetCharge;

		// Token: 0x040000B1 RID: 177
		private float m_LastTemperature;

		// Token: 0x040000B2 RID: 178
		private float m_ReceivedTemperature;

		// Token: 0x040000B3 RID: 179
		private float m_TargetTemperature;

		// Token: 0x040000B4 RID: 180
		private float m_ReceiveTime;
	}
}
