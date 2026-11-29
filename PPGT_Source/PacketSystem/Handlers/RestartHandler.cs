using System;
using PPGT.LobbySystem;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000042 RID: 66
	internal class RestartHandler : PacketHandler
	{
		// Token: 0x17000043 RID: 67
		// (get) Token: 0x06000237 RID: 567 RVA: 0x0000B630 File Offset: 0x00009830
		internal override PacketType Type
		{
			get
			{
				return PacketType.Restart;
			}
		}

		// Token: 0x06000238 RID: 568 RVA: 0x0000B633 File Offset: 0x00009833
		internal override void Handle(Packet packet)
		{
			LobbyManager.LoadedMembers.Clear();
		}
	}
}
