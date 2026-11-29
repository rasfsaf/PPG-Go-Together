using System;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000043 RID: 67
	internal class SpawnContraptionCompleteHandler : PacketHandler
	{
		// Token: 0x17000044 RID: 68
		// (get) Token: 0x0600023A RID: 570 RVA: 0x0000B63F File Offset: 0x0000983F
		internal override PacketType Type
		{
			get
			{
				return PacketType.SpawnContraptionComplete;
			}
		}

		// Token: 0x0600023B RID: 571 RVA: 0x0000B643 File Offset: 0x00009843
		internal override void Handle(Packet packet)
		{
			ContraptionChunkBuilder.IncrementLoadedMembersCount();
		}
	}
}
