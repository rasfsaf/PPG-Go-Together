using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000082 RID: 130
	internal class TransformSyncHandler : PacketHandler
	{
		// Token: 0x17000083 RID: 131
		// (get) Token: 0x060002F8 RID: 760 RVA: 0x0000D3C3 File Offset: 0x0000B5C3
		internal override PacketType Type
		{
			get
			{
				return PacketType.TransformSync;
			}
		}

		// Token: 0x060002F9 RID: 761 RVA: 0x0000D3C8 File Offset: 0x0000B5C8
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			float num2 = packet.ReadFloat();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject))
			{
				networkPhysicalObject.TransformSync.Receive(vector, num2);
			}
		}
	}
}
