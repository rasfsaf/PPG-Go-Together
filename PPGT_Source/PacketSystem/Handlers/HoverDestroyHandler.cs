using System;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000059 RID: 89
	internal class HoverDestroyHandler : PacketHandler
	{
		// Token: 0x1700005A RID: 90
		// (get) Token: 0x0600027C RID: 636 RVA: 0x0000C410 File Offset: 0x0000A610
		internal override PacketType Type
		{
			get
			{
				return PacketType.HoverDestroy;
			}
		}

		// Token: 0x0600027D RID: 637 RVA: 0x0000C414 File Offset: 0x0000A614
		internal override void Handle(Packet packet)
		{
			HoverBase.Destroy(packet.ReadUInt());
		}
	}
}
