using System;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200003E RID: 62
	internal class GameSettingsHandler : PacketHandler
	{
		// Token: 0x1700003F RID: 63
		// (get) Token: 0x0600022B RID: 555 RVA: 0x0000B42B File Offset: 0x0000962B
		internal override PacketType Type
		{
			get
			{
				return PacketType.GameSettings;
			}
		}

		// Token: 0x0600022C RID: 556 RVA: 0x0000B430 File Offset: 0x00009630
		internal override void Handle(Packet packet)
		{
			byte b = packet.ReadByte();
			int num = packet.ReadInt();
			bool flag = packet.ReadBool();
			bool flag2 = packet.ReadBool();
			float num2 = packet.ReadFloat();
			bool flag3 = packet.ReadBool();
			bool flag4 = packet.ReadBool();
			float num3 = packet.ReadFloat();
			bool flag5 = packet.ReadBool();
			bool flag6 = packet.ReadBool();
			bool flag7 = packet.ReadBool();
			bool flag8 = packet.ReadBool();
			float num4 = packet.ReadFloat();
			GameSettings.Receive(b, num, flag, flag2, num2, flag3, flag4, num3, flag5, flag6, flag7, flag8, num4);
		}
	}
}
