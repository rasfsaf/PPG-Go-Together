using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200005E RID: 94
	internal class LimbSyncHandler : PacketHandler
	{
		// Token: 0x1700005F RID: 95
		// (get) Token: 0x0600028B RID: 651 RVA: 0x0000C4E4 File Offset: 0x0000A6E4
		internal override PacketType Type
		{
			get
			{
				return PacketType.LimbSync;
			}
		}

		// Token: 0x0600028C RID: 652 RVA: 0x0000C4E8 File Offset: 0x0000A6E8
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			float num2 = packet.ReadFloat();
			float num3 = packet.ReadFloat();
			float num4 = packet.ReadFloat();
			LimbSync limbSync;
			if (LimbSync.TryGet(num, out limbSync))
			{
				limbSync.Receive(num2, num3, num4);
			}
		}
	}
}
