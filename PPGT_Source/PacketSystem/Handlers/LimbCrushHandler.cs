using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200005C RID: 92
	internal class LimbCrushHandler : PacketHandler
	{
		// Token: 0x1700005D RID: 93
		// (get) Token: 0x06000285 RID: 645 RVA: 0x0000C476 File Offset: 0x0000A676
		internal override PacketType Type
		{
			get
			{
				return PacketType.LimbCrush;
			}
		}

		// Token: 0x06000286 RID: 646 RVA: 0x0000C47C File Offset: 0x0000A67C
		internal override void Handle(Packet packet)
		{
			LimbSync limbSync;
			if (LimbSync.TryGet(packet.ReadUInt(), out limbSync))
			{
				limbSync.LimbBehavour.Crush();
			}
		}
	}
}
