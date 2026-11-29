using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000074 RID: 116
	internal class PersonSyncHandler : PacketHandler
	{
		// Token: 0x17000075 RID: 117
		// (get) Token: 0x060002CD RID: 717 RVA: 0x0000CDC6 File Offset: 0x0000AFC6
		internal override PacketType Type
		{
			get
			{
				return PacketType.PersonSync;
			}
		}

		// Token: 0x060002CE RID: 718 RVA: 0x0000CDCC File Offset: 0x0000AFCC
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			float num2 = packet.ReadFloat();
			float num3 = packet.ReadFloat();
			float num4 = packet.ReadFloat();
			float num5 = packet.ReadFloat();
			float num6 = packet.ReadFloat();
			PersonSync personSync;
			if (PersonSync.TryGet(num, out personSync))
			{
				personSync.Receive(num2, num3, num4, num5, num6);
			}
		}
	}
}
