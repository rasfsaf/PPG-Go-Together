using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000081 RID: 129
	internal class TransformScaleSyncHandler : PacketHandler
	{
		// Token: 0x17000082 RID: 130
		// (get) Token: 0x060002F5 RID: 757 RVA: 0x0000D38F File Offset: 0x0000B58F
		internal override PacketType Type
		{
			get
			{
				return PacketType.TransformScaleSync;
			}
		}

		// Token: 0x060002F6 RID: 758 RVA: 0x0000D394 File Offset: 0x0000B594
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject))
			{
				networkPhysicalObject.TransformScaleSync.Receive(vector);
			}
		}
	}
}
