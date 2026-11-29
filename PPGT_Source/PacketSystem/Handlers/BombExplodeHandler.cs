using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000048 RID: 72
	internal class BombExplodeHandler : PacketHandler
	{
		// Token: 0x17000049 RID: 73
		// (get) Token: 0x06000249 RID: 585 RVA: 0x0000BA8A File Offset: 0x00009C8A
		internal override PacketType Type
		{
			get
			{
				return PacketType.BombExplode;
			}
		}

		// Token: 0x0600024A RID: 586 RVA: 0x0000BA90 File Offset: 0x00009C90
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			CoroutineHost.DelayedCoroutine(PPGT.Syncing.RigidbodySync.PlaybackBufferDelay, delegate
			{
				UniqueObject uniqueObject;
				if (!UniqueObject.Base.TryGetValue(num, out uniqueObject) || uniqueObject == null)
				{
					return;
				}
				uniqueObject.transform.position = vector;
				AtomBombBehaviour atomBombBehaviour;
				if (uniqueObject.TryGetComponent<AtomBombBehaviour>(out atomBombBehaviour) && atomBombBehaviour != null)
				{
					UnityEngine.Object.Instantiate<GameObject>(atomBombBehaviour.ExplosionPrefab, atomBombBehaviour.transform.position, Quaternion.identity);
					UnityEngine.Object.Destroy(atomBombBehaviour.gameObject);
					return;
				}
				SeismicChargeBehaviour seismicChargeBehaviour;
				if (uniqueObject.TryGetComponent<SeismicChargeBehaviour>(out seismicChargeBehaviour) && seismicChargeBehaviour != null)
				{
					UnityEngine.Object.Instantiate<GameObject>(seismicChargeBehaviour.ExplosionPrefab, seismicChargeBehaviour.transform.position, Quaternion.identity);
					UnityEngine.Object.Destroy(seismicChargeBehaviour.gameObject);
				}
			});
		}
	}
}
