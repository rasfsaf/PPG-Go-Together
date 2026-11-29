using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000041 RID: 65
	internal class ObjectIgniteHandler : PacketHandler
	{
		// Token: 0x17000042 RID: 66
		// (get) Token: 0x06000234 RID: 564 RVA: 0x0000B599 File Offset: 0x00009799
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectIgnite;
			}
		}

		// Token: 0x06000235 RID: 565 RVA: 0x0000B5A0 File Offset: 0x000097A0
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			bool flag = packet.ReadBool();
			CoroutineHost.DelayedCoroutine(RigidbodySync.PlaybackBufferDelay, delegate
			{
				NetworkPhysicalObject networkPhysicalObject;
				if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject) && networkPhysicalObject != null && networkPhysicalObject.PhysicalBehaviour != null)
				{
					using (Patcher.BeginRemoteFireScope())
					{
						networkPhysicalObject.PhysicalBehaviour.SendMessage("IgniteInternal", flag, SendMessageOptions.DontRequireReceiver);
						if (networkPhysicalObject.PhysicalBehaviour.OnFire && networkPhysicalObject.PhysicalBehaviour.LocalFirePropagationMap)
						{
							networkPhysicalObject.PhysicalBehaviour.LocalFirePropagationMap.Points[UnityEngine.Random.Range(0, networkPhysicalObject.PhysicalBehaviour.LocalFirePropagationMap.Points.Length)].FireIntensity = 1f;
						}
					}
				}
			});
		}
	}
}
