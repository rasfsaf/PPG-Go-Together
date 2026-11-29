using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x02000029 RID: 41
	[SkipSerialisation]
	[RequireComponent(typeof(UniqueObject), typeof(PhysicalBehaviour))]
	internal class NetworkPhysicalObject : MonoBehaviour
	{
		// Token: 0x17000028 RID: 40
		// (get) Token: 0x06000171 RID: 369 RVA: 0x000090D4 File Offset: 0x000072D4
		// (set) Token: 0x06000172 RID: 370 RVA: 0x000090DC File Offset: 0x000072DC
		internal PhysicalBehaviour PhysicalBehaviour { get; private set; }

		// Token: 0x17000029 RID: 41
		// (get) Token: 0x06000173 RID: 371 RVA: 0x000090E5 File Offset: 0x000072E5
		// (set) Token: 0x06000174 RID: 372 RVA: 0x000090ED File Offset: 0x000072ED
		internal UniqueObject UniqueObject { get; private set; }

		// Token: 0x1700002A RID: 42
		// (get) Token: 0x06000175 RID: 373 RVA: 0x000090F6 File Offset: 0x000072F6
		// (set) Token: 0x06000176 RID: 374 RVA: 0x000090FE File Offset: 0x000072FE
		internal RigidbodySync RigidbodySync { get; private set; }

		// Token: 0x1700002B RID: 43
		// (get) Token: 0x06000177 RID: 375 RVA: 0x00009107 File Offset: 0x00007307
		// (set) Token: 0x06000178 RID: 376 RVA: 0x0000910F File Offset: 0x0000730F
		internal TransformSync TransformSync { get; private set; }

		// Token: 0x1700002C RID: 44
		// (get) Token: 0x06000179 RID: 377 RVA: 0x00009118 File Offset: 0x00007318
		// (set) Token: 0x0600017A RID: 378 RVA: 0x00009120 File Offset: 0x00007320
		internal TransformScaleSync TransformScaleSync { get; private set; }

		// Token: 0x1700002D RID: 45
		// (get) Token: 0x0600017B RID: 379 RVA: 0x00009129 File Offset: 0x00007329
		// (set) Token: 0x0600017C RID: 380 RVA: 0x00009131 File Offset: 0x00007331
		internal PhysicalPropertiesSync PhysicalPropertiesSync { get; private set; }
		internal uint OwnerPlayerId { get; private set; }
		internal uint AuthorityEpoch { get; private set; }

		internal void ApplyAuthority(uint ownerPlayerId, uint epoch)
		{
			if (epoch < this.AuthorityEpoch)
			{
				return;
			}
			this.OwnerPlayerId = ownerPlayerId;
			this.AuthorityEpoch = epoch;
			this.IsMine = LobbyManager.LobbyIsExists && ownerPlayerId == LobbyManager.MyPlayerId;
		}

		// Token: 0x1700002E RID: 46
		// (get) Token: 0x0600017D RID: 381 RVA: 0x0000913A File Offset: 0x0000733A
		// (set) Token: 0x0600017E RID: 382 RVA: 0x00009144 File Offset: 0x00007344
		internal bool IsMine
		{
			get
			{
				return this.m_IsMine;
			}
			set
			{
				if (value)
				{
					if (this.RigidbodySync)
					{
						this.RigidbodySync.StartPacketSending();
					}
					this.TransformSync.StartPacketSending();
					this.TransformScaleSync.StartPacketSending();
				}
				else
				{
					if (this.RigidbodySync)
					{
						this.RigidbodySync.StopPacketSending();
					}
					this.TransformSync.StopPacketSending();
					this.TransformScaleSync.StopPacketSending();
				}
				this.m_IsMine = value;
			}
		}

		// Token: 0x0600017F RID: 383 RVA: 0x000091BC File Offset: 0x000073BC
		private void Awake()
		{
			this.UniqueObject = base.GetComponent<UniqueObject>();
			this.PhysicalBehaviour = base.GetComponent<PhysicalBehaviour>();
			if (this.PhysicalBehaviour.rigidbody)
			{
				this.RigidbodySync = Utils.GetOrAddComponent<RigidbodySync>(base.gameObject);
				this.RigidbodySync.Initialize(this);
			}
			this.TransformSync = Utils.GetOrAddComponent<TransformSync>(base.gameObject);
			this.TransformSync.Initialize(this);
			this.TransformScaleSync = Utils.GetOrAddComponent<TransformScaleSync>(base.gameObject);
			this.TransformScaleSync.Initialize(this);
			this.PhysicalPropertiesSync = Utils.GetOrAddComponent<PhysicalPropertiesSync>(base.gameObject);
			this.PhysicalPropertiesSync.Initialize(this);
			this.Register();
			this.OwnerPlayerId = LobbyManager.HostPlayerId;
			this.IsMine = LobbyManager.IsHost;
			IslandAuthority.RegisterSpawnedIsland(this);
		}

		internal void Register()
		{
			if (this.UniqueObject != null && this.UniqueObject.ID != 0U)
			{
				NetworkPhysicalObject.Base[this.UniqueObject.ID] = this;
			}
		}

		// Token: 0x06000180 RID: 384 RVA: 0x00009288 File Offset: 0x00007488
		private void OnDestroy()
		{
			NetworkPhysicalObject.Base.Remove(this.UniqueObject.ID);
		}

		internal static void ClaimAllOnHostMigration()
		{
			foreach (NetworkPhysicalObject npo in NetworkPhysicalObject.Base.Values)
			{
				if (npo != null)
				{
					npo.IsMine = true;
				}
			}
		}

		// Token: 0x06000181 RID: 385 RVA: 0x000092A0 File Offset: 0x000074A0
		internal static ushort CountActiveMineBodies()
		{
			int count = 0;
			foreach (NetworkPhysicalObject npo in NetworkPhysicalObject.Base.Values)
			{
				if (npo != null && npo.IsMine && npo.PhysicalBehaviour != null)
				{
					Rigidbody2D rb = npo.PhysicalBehaviour.rigidbody;
					if (rb != null && !rb.IsSleeping() && rb.bodyType == RigidbodyType2D.Dynamic)
					{
						count++;
						if (count >= ushort.MaxValue) break;
					}
				}
			}
			return (ushort)count;
		}

		internal static bool TryGet(uint id, out NetworkPhysicalObject obj)
		{
			return NetworkPhysicalObject.Base.TryGetValue(id, out obj);
		}

		// Token: 0x06000182 RID: 386 RVA: 0x000092AE File Offset: 0x000074AE
		internal static void Clear()
		{
			NetworkPhysicalObject.Base.Clear();
		}

		// Token: 0x04000094 RID: 148
		private static readonly Dictionary<uint, NetworkPhysicalObject> Base = new Dictionary<uint, NetworkPhysicalObject>();

		// Token: 0x04000095 RID: 149
		private bool m_IsMine;
	}
}
