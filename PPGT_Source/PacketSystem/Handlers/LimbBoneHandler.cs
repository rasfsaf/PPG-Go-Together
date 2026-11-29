using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200005B RID: 91
	internal class LimbBoneHandler : PacketHandler
	{
		// Token: 0x1700005C RID: 92
		// (get) Token: 0x06000282 RID: 642 RVA: 0x0000C445 File Offset: 0x0000A645
		internal override PacketType Type
		{
			get
			{
				return PacketType.LimbBone;
			}
		}

		// Token: 0x06000283 RID: 643 RVA: 0x0000C44C File Offset: 0x0000A64C
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			bool flag = packet.ReadBool();
			LimbSync limbSync;
			if (LimbSync.TryGet(num, out limbSync))
			{
				limbSync.ReceiveBone(flag);
			}
		}
	}
}
