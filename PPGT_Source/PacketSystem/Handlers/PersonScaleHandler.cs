using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000073 RID: 115
	internal class PersonScaleHandler : PacketHandler
	{
		// Token: 0x17000074 RID: 116
		// (get) Token: 0x060002CA RID: 714 RVA: 0x0000CD72 File Offset: 0x0000AF72
		internal override PacketType Type
		{
			get
			{
				return PacketType.PersonScale;
			}
		}

		// Token: 0x060002CB RID: 715 RVA: 0x0000CD78 File Offset: 0x0000AF78
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			float num2 = Mathf.Abs(packet.ReadFloat());
			if (UniqueObject.Base.ContainsKey(num))
			{
				UniqueObject.Base[num].transform.localScale *= num2;
			}
		}
	}
}
