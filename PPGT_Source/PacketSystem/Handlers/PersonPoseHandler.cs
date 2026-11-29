using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000072 RID: 114
	internal class PersonPoseHandler : PacketHandler
	{
		// Token: 0x17000073 RID: 115
		// (get) Token: 0x060002C7 RID: 711 RVA: 0x0000CD41 File Offset: 0x0000AF41
		internal override PacketType Type
		{
			get
			{
				return PacketType.PersonPose;
			}
		}

		// Token: 0x060002C8 RID: 712 RVA: 0x0000CD48 File Offset: 0x0000AF48
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			int num2 = packet.ReadInt();
			PersonSync personSync;
			if (PersonSync.TryGet(num, out personSync))
			{
				personSync.ReceivePose(num2);
			}
		}
	}
}
