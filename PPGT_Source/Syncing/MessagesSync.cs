using System;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x02000028 RID: 40
	[SkipSerialisation]
	[RequireComponent(typeof(UniqueObject))]
	internal class MessagesSync : MonoBehaviour
	{
		// Token: 0x0600016A RID: 362 RVA: 0x00008FD8 File Offset: 0x000071D8
		private void Awake()
		{
			this.m_UniqueObject = base.GetComponent<UniqueObject>();
		}

		// Token: 0x0600016B RID: 363 RVA: 0x00008FE6 File Offset: 0x000071E6
		private void OnUserFreeze()
		{
			FreezeSync.EmitFreeze(base.gameObject, true);
		}

		// Token: 0x0600016C RID: 364 RVA: 0x00009006 File Offset: 0x00007206
		private void OnUserUnfreeze()
		{
			FreezeSync.EmitFreeze(base.gameObject, false);
		}

		// Token: 0x0600016D RID: 365 RVA: 0x00009026 File Offset: 0x00007226
		private void OnMakeWeightless()
		{
			Packet packet = new Packet(PacketType.ObjectWeightless);
			packet.Write(this.m_UniqueObject.ID);
			packet.SendToEveryone(1);
		}

		// Token: 0x0600016E RID: 366 RVA: 0x00009046 File Offset: 0x00007246
		private void OnMakeWeightful()
		{
			Packet packet = new Packet(PacketType.ObjectWeightful);
			packet.Write(this.m_UniqueObject.ID);
			packet.SendToEveryone(1);
		}

		// Token: 0x0600016F RID: 367 RVA: 0x00009068 File Offset: 0x00007268
		private void Lodged(Stabbing stabbing)
		{
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && stabbing.victim.TryGetComponent<UniqueObject>(out uniqueObject))
			{
				Packet packet = new Packet(PacketType.Stabbing);
				packet.Write(this.m_UniqueObject.ID);
				packet.Write(uniqueObject.ID);
				packet.Write(stabbing.normal);
				packet.Write(stabbing.point);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x04000093 RID: 147
		private UniqueObject m_UniqueObject;
	}
}
