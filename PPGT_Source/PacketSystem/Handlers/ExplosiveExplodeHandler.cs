using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000055 RID: 85
	internal class ExplosiveExplodeHandler : PacketHandler
	{
		// Token: 0x17000056 RID: 86
		// (get) Token: 0x06000270 RID: 624 RVA: 0x0000C13C File Offset: 0x0000A33C
		internal override PacketType Type
		{
			get
			{
				return PacketType.ExplosiveExplode;
			}
		}

		// Token: 0x06000271 RID: 625 RVA: 0x0000C140 File Offset: 0x0000A340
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
				ExplosiveBehaviour explosiveBehaviour = uniqueObject.GetComponent<ExplosiveBehaviour>() ?? uniqueObject.GetComponentInChildren<ExplosiveBehaviour>();
				if (explosiveBehaviour != null)
				{
					explosiveBehaviour.transform.position = vector;
					explosiveBehaviour.ForceImmediateExplosion();
				}
			});
		}
	}
}
