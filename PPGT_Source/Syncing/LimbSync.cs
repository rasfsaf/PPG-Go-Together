using System;
using System.Collections;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x02000027 RID: 39
	[SkipSerialisation]
	[RequireComponent(typeof(UniqueObject), typeof(LimbBehaviour))]
	internal class LimbSync : MonoBehaviour
	{
		// Token: 0x17000026 RID: 38
		// (get) Token: 0x0600015C RID: 348 RVA: 0x00008D3D File Offset: 0x00006F3D
		// (set) Token: 0x0600015D RID: 349 RVA: 0x00008D45 File Offset: 0x00006F45
		internal UniqueObject UniqueObject { get; private set; }

		// Token: 0x17000027 RID: 39
		// (get) Token: 0x0600015E RID: 350 RVA: 0x00008D4E File Offset: 0x00006F4E
		// (set) Token: 0x0600015F RID: 351 RVA: 0x00008D56 File Offset: 0x00006F56
		internal LimbBehaviour LimbBehavour { get; private set; }

		internal NetworkPhysicalObject NetworkPhysicalObject { get; private set; }

		private bool IsOwner()
		{
			if (!LobbyManager.LobbyIsExists) return true;
			return this.NetworkPhysicalObject != null ? this.NetworkPhysicalObject.IsMine : LobbyManager.IsHost;
		}

		// Token: 0x06000160 RID: 352 RVA: 0x00008D60 File Offset: 0x00006F60
		private void Awake()
		{
			this.UniqueObject = base.GetComponent<UniqueObject>();
			this.LimbBehavour = base.GetComponent<LimbBehaviour>();
			this.NetworkPhysicalObject = base.GetComponent<NetworkPhysicalObject>();
			this.LimbBehavour.PhysicalBehaviour.OnDisintegration += delegate(object sender, EventArgs args)
			{
				Packet packet = new Packet(PacketType.LimbCrush);
				packet.Write(this.UniqueObject.ID);
				packet.SendToEveryone(1);
			};
			this.m_TargetHealth = (this.m_LastHealth = this.LimbBehavour.InitialHealth);
			this.m_TargetNumbness = (this.m_LastNumbness = this.LimbBehavour.Numbness);
			this.m_TargetBleedingRate = (this.m_LastBleedingRate = this.LimbBehavour.CirculationBehaviour.BleedingRate);
			if (LobbyManager.LobbyIsExists)
			{
				base.StartCoroutine(this.SendPacket());
			}
			LimbSync.Base[this.UniqueObject.ID] = this;
		}

		// Token: 0x06000161 RID: 353 RVA: 0x00008E28 File Offset: 0x00007028
		private void Update()
		{
			if (this.LimbBehavour.Broken != this.m_Broken)
			{
				this.m_Broken = this.LimbBehavour.Broken;
				Packet packet = new Packet(PacketType.LimbBone);
				packet.Write(this.UniqueObject.ID);
				packet.Write(this.m_Broken);
				packet.SendToEveryone(1);
			}
			if (LobbyManager.LobbyIsExists && !this.IsOwner())
			{
				this.LimbBehavour.Health = this.m_TargetHealth;
				this.LimbBehavour.Numbness = this.m_TargetNumbness;
				this.LimbBehavour.CirculationBehaviour.BleedingRate = this.m_TargetBleedingRate;
				this.LimbBehavour.RegenerationSpeed = 0f;
				this.LimbBehavour.BreakingThreshold = float.PositiveInfinity;
			}
		}

		// Token: 0x06000162 RID: 354 RVA: 0x00008EE9 File Offset: 0x000070E9
		private void OnDestroy()
		{
			LimbSync.Base.Remove(this.UniqueObject.ID);
		}

		// Token: 0x06000163 RID: 355 RVA: 0x00008F01 File Offset: 0x00007101
		internal static bool TryGet(uint id, out LimbSync obj)
		{
			return LimbSync.Base.TryGetValue(id, out obj);
		}

		// Token: 0x06000164 RID: 356 RVA: 0x00008F0F File Offset: 0x0000710F
		internal void ReceiveBone(bool broken)
		{
			this.m_Broken = broken;
			if (broken)
			{
				if (!this.LimbBehavour.Broken)
				{
					this.LimbBehavour.BreakBone();
					return;
				}
			}
			else if (this.LimbBehavour.Broken)
			{
				this.LimbBehavour.HealBone();
			}
		}

		// Token: 0x06000165 RID: 357 RVA: 0x00008F4C File Offset: 0x0000714C
		internal void Receive(float health, float numbness, float bleedingRate)
		{
			this.LimbBehavour.Health = health;
			this.m_TargetHealth = health;
			this.LimbBehavour.Numbness = numbness;
			this.m_TargetNumbness = numbness;
			this.LimbBehavour.CirculationBehaviour.BleedingRate = bleedingRate;
			this.m_TargetBleedingRate = bleedingRate;
		}

		// Token: 0x06000166 RID: 358 RVA: 0x00008F9D File Offset: 0x0000719D
		private IEnumerator SendPacket()
		{
			for (;;)
			{
				if (LobbyManager.LobbyIsExists && this.IsOwner())
				{
					if (!ModUtils.Approximately(this.LimbBehavour.Health, this.m_LastHealth, 0.001f) || !ModUtils.Approximately(this.LimbBehavour.Numbness, this.m_LastNumbness, 0.001f) || !ModUtils.Approximately(this.LimbBehavour.CirculationBehaviour.BleedingRate, this.m_LastBleedingRate, 0.001f))
					{
						Packet packet = new Packet(PacketType.LimbSync);
						packet.Write(this.UniqueObject.ID);
						packet.Write(this.LimbBehavour.Health);
						packet.Write(this.LimbBehavour.Numbness);
						packet.Write(this.LimbBehavour.CirculationBehaviour.BleedingRate);
						packet.SendToEveryone(0, 1);
						this.m_LastHealth = this.LimbBehavour.Health;
						this.m_LastNumbness = this.LimbBehavour.Numbness;
						this.m_LastBleedingRate = this.LimbBehavour.CirculationBehaviour.BleedingRate;
					}
				}
				yield return new WaitForSecondsRealtime(Settings.EntitiesPacketPerSecTime);
			}
		}

		// Token: 0x04000089 RID: 137
		private static readonly Dictionary<uint, LimbSync> Base = new Dictionary<uint, LimbSync>();

		// Token: 0x0400008A RID: 138
		private bool m_Broken;

		// Token: 0x0400008B RID: 139
		private float m_LastBleedingRate;

		// Token: 0x0400008C RID: 140
		private float m_TargetBleedingRate;

		// Token: 0x0400008D RID: 141
		private float m_LastHealth;

		// Token: 0x0400008E RID: 142
		private float m_TargetHealth;

		// Token: 0x0400008F RID: 143
		private float m_LastNumbness;

		// Token: 0x04000090 RID: 144
		private float m_TargetNumbness;
	}
}
