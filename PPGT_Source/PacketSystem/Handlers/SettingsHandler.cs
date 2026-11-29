using System;
using PPGT.LobbySystem;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200007B RID: 123
	internal class SettingsHandler : PacketHandler
	{
		// Token: 0x1700007C RID: 124
		// (get) Token: 0x060002E2 RID: 738 RVA: 0x0000CF8F File Offset: 0x0000B18F
		internal override PacketType Type
		{
			get
			{
				return PacketType.Settings;
			}
		}

		// Token: 0x060002E3 RID: 739 RVA: 0x0000CF94 File Offset: 0x0000B194
		internal override void Handle(Packet packet)
		{
			bool flag = packet.ReadBool();
			bool flag2 = packet.ReadBool();
			bool flag3 = packet.ReadBool();
			bool flag4 = packet.ReadBool();
			ushort num = packet.ReadUShort();
			ushort num2 = packet.ReadUShort();
			ushort num3 = packet.ReadUShort();
			Settings.Apply(flag, flag2, flag3, flag4, num, num2, num3);
		}
	}
}
