using System;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200003A RID: 58
	internal class ContraptionChunkHandler : PacketHandler
	{
		// Token: 0x1700003B RID: 59
		// (get) Token: 0x0600021F RID: 543 RVA: 0x0000B3A0 File Offset: 0x000095A0
		internal override PacketType Type
		{
			get
			{
				return PacketType.ContraptionChunk;
			}
		}

		// Token: 0x06000220 RID: 544 RVA: 0x0000B3A4 File Offset: 0x000095A4
		internal override void Handle(Packet packet)
		{
			int num = packet.ReadInt();
			ContraptionChunkBuilder.ReceiveChunk(packet.ReadBytes(num));
		}
	}
}
