using System;
using PPGT.UI;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200003D RID: 61
	internal class SpawnContraptionHandler : PacketHandler
	{
		// Token: 0x1700003E RID: 62
		// (get) Token: 0x06000228 RID: 552 RVA: 0x0000B420 File Offset: 0x00009620
		internal override PacketType Type
		{
			get
			{
				return PacketType.SpawnContraption;
			}
		}

		// Token: 0x06000229 RID: 553 RVA: 0x0000B423 File Offset: 0x00009623
		internal override void Handle(Packet packet)
		{
			WaitLoadingScreen.Show(false);
		}
	}
}
