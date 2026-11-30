using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000078 RID: 120
	internal class RigidbodySyncHandler : PacketHandler
	{
		// Token: 0x17000079 RID: 121
		// (get) Token: 0x060002D9 RID: 729 RVA: 0x0000CE95 File Offset: 0x0000B095
		internal override PacketType Type
		{
			get
			{
				return PacketType.RigidbodySync;
			}
		}

		// Token: 0x060002DA RID: 730 RVA: 0x0000CE9C File Offset: 0x0000B09C
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			Vector2 vector2 = packet.ReadVector2();
			float num2 = packet.ReadFloat();
			float num3 = packet.ReadFloat();
			bool hasSeq = packet.UnreadLength >= 2;
			ushort seq = hasSeq ? packet.ReadUShort() : (ushort)0;
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject) && !networkPhysicalObject.IsMine)
			{
				networkPhysicalObject.RigidbodySync.Receive(vector, vector2, num2, num3, seq, hasSeq);
			}
		}
	}
}
