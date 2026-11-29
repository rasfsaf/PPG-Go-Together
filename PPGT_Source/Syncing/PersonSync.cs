using System;
using System.Collections;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x0200002A RID: 42
	[SkipSerialisation]
	[RequireComponent(typeof(UniqueObject), typeof(PersonBehaviour))]
	internal class PersonSync : MonoBehaviour
	{
		// Token: 0x1700002F RID: 47
		// (get) Token: 0x06000185 RID: 389 RVA: 0x000092C6 File Offset: 0x000074C6
		// (set) Token: 0x06000186 RID: 390 RVA: 0x000092CE File Offset: 0x000074CE
		public PersonBehaviour PersonBehaviour { get; private set; }

		// Token: 0x06000187 RID: 391 RVA: 0x000092D8 File Offset: 0x000074D8
		private void Awake()
		{
			this.m_UniqueObject = base.GetComponent<UniqueObject>();
			this.PersonBehaviour = base.GetComponent<PersonBehaviour>();
			this.m_TargetConsciousness = (this.m_LastConsciousness = this.PersonBehaviour.Consciousness);
			this.m_TargetShock = (this.m_LastShock = (this.m_TargetShock = this.PersonBehaviour.ShockLevel));
			this.m_TargetPain = (this.m_LastPain = this.PersonBehaviour.PainLevel);
			this.m_TargetAdrenaline = (this.m_LastAdrenaline = this.PersonBehaviour.AdrenalineLevel);
			this.m_TargetOxygen = (this.m_LastOxygen = this.PersonBehaviour.OxygenLevel);
			if (LobbyManager.LobbyIsExists)
			{
				base.StartCoroutine(this.SendPacket());
			}
			PersonSync.Base[this.m_UniqueObject.ID] = this;
		}

		// Token: 0x06000188 RID: 392 RVA: 0x000093BC File Offset: 0x000075BC
		private void Update()
		{
			if (this.lastOverridePoseIndex != this.PersonBehaviour.OverridePoseIndex)
			{
				this.lastOverridePoseIndex = this.PersonBehaviour.OverridePoseIndex;
				Packet packet = new Packet(PacketType.PersonPose);
				packet.Write(this.m_UniqueObject.ID);
				packet.Write(this.PersonBehaviour.OverridePoseIndex);
				packet.SendToEveryone(1);
			}
		}

		private bool IsOwner()
		{
			if (!LobbyManager.LobbyIsExists) return true;
			NetworkPhysicalObject npo = this.GetComponentInChildren<NetworkPhysicalObject>();
			return npo != null ? npo.IsMine : LobbyManager.IsHost;
		}

		// Token: 0x06000189 RID: 393 RVA: 0x0000941C File Offset: 0x0000761C
		private void LateUpdate()
		{
			if (LobbyManager.LobbyIsExists && !this.IsOwner())
			{
				this.PersonBehaviour.Consciousness = this.m_TargetConsciousness;
				this.PersonBehaviour.ShockLevel = this.m_TargetShock;
				this.PersonBehaviour.PainLevel = this.m_TargetPain;
				this.PersonBehaviour.AdrenalineLevel = this.m_TargetAdrenaline;
				this.PersonBehaviour.OxygenLevel = this.m_TargetOxygen;
			}
		}

		// Token: 0x0600018A RID: 394 RVA: 0x0000948C File Offset: 0x0000768C
		private void OnDestroy()
		{
			PersonSync.Base.Remove(this.m_UniqueObject.ID);
		}

		// Token: 0x0600018B RID: 395 RVA: 0x000094A4 File Offset: 0x000076A4
		internal static bool TryGet(uint id, out PersonSync obj)
		{
			return PersonSync.Base.TryGetValue(id, out obj);
		}

		// Token: 0x0600018C RID: 396 RVA: 0x000094B2 File Offset: 0x000076B2
		internal void Receive(float consciousness, float shock, float pain, float adrenaline, float oxygen)
		{
			this.m_TargetConsciousness = consciousness;
			this.m_TargetShock = shock;
			this.m_TargetPain = pain;
			this.m_TargetAdrenaline = adrenaline;
			this.m_TargetOxygen = oxygen;
		}

		// Token: 0x0600018D RID: 397 RVA: 0x000094D9 File Offset: 0x000076D9
		internal void ReceivePose(int pose)
		{
			this.PersonBehaviour.OverridePoseIndex = pose;
			this.lastOverridePoseIndex = pose;
		}

		// Token: 0x0600018E RID: 398 RVA: 0x000094EE File Offset: 0x000076EE
		private IEnumerator SendPacket()
		{
			for (;;)
			{
				if (LobbyManager.LobbyIsExists && this.IsOwner())
				{
					if (!ModUtils.Approximately(this.PersonBehaviour.Consciousness, this.m_LastConsciousness, 0.001f) || !ModUtils.Approximately(this.PersonBehaviour.ShockLevel, this.m_LastShock, 0.001f) || !ModUtils.Approximately(this.PersonBehaviour.PainLevel, this.m_LastPain, 0.001f) || !ModUtils.Approximately(this.PersonBehaviour.AdrenalineLevel, this.m_LastAdrenaline, 0.001f) || !ModUtils.Approximately(this.PersonBehaviour.OxygenLevel, this.m_LastOxygen, 0.001f))
					{
						Packet packet = new Packet(PacketType.PersonSync);
						packet.Write(this.m_UniqueObject.ID);
						packet.Write(this.PersonBehaviour.Consciousness);
						packet.Write(this.PersonBehaviour.ShockLevel);
						packet.Write(this.PersonBehaviour.PainLevel);
						packet.Write(this.PersonBehaviour.AdrenalineLevel);
						packet.Write(this.PersonBehaviour.OxygenLevel);
						packet.SendToEveryone(0, 1);
						this.m_LastConsciousness = this.PersonBehaviour.Consciousness;
						this.m_LastShock = this.PersonBehaviour.ShockLevel;
						this.m_LastPain = this.PersonBehaviour.PainLevel;
						this.m_LastAdrenaline = this.PersonBehaviour.AdrenalineLevel;
						this.m_LastOxygen = this.PersonBehaviour.OxygenLevel;
					}
				}
				yield return new WaitForSecondsRealtime(Settings.EntitiesPacketPerSecTime);
			}
		}

		// Token: 0x0400009C RID: 156
		private static readonly Dictionary<uint, PersonSync> Base = new Dictionary<uint, PersonSync>();

		// Token: 0x0400009D RID: 157
		internal int lastOverridePoseIndex;

		// Token: 0x0400009E RID: 158
		private float m_LastAdrenaline;

		// Token: 0x0400009F RID: 159
		private float m_LastConsciousness;

		// Token: 0x040000A0 RID: 160
		private float m_LastOxygen;

		// Token: 0x040000A1 RID: 161
		private float m_LastPain;

		// Token: 0x040000A2 RID: 162
		private float m_LastShock;

		// Token: 0x040000A3 RID: 163
		private float m_TargetAdrenaline;

		// Token: 0x040000A4 RID: 164
		private float m_TargetConsciousness;

		// Token: 0x040000A5 RID: 165
		private float m_TargetOxygen;

		// Token: 0x040000A6 RID: 166
		private float m_TargetPain;

		// Token: 0x040000A7 RID: 167
		private float m_TargetShock;

		// Token: 0x040000A8 RID: 168
		private UniqueObject m_UniqueObject;
	}
}
