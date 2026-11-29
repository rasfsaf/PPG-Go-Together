using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000040 RID: 64
	internal class ObjectIgniteAtHandler : PacketHandler
	{
		// Token: 0x17000041 RID: 65
		// (get) Token: 0x06000231 RID: 561 RVA: 0x0000B522 File Offset: 0x00009722
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectIgniteAt;
			}
		}

		// Token: 0x06000232 RID: 562 RVA: 0x0000B528 File Offset: 0x00009728
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			bool flag = packet.ReadBool();
			Vector2 vector = packet.ReadVector2();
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
							networkPhysicalObject.PhysicalBehaviour.LocalFirePropagationMap.IgniteAt(vector);
						}
					}
				}
			});
		}
	}
}
