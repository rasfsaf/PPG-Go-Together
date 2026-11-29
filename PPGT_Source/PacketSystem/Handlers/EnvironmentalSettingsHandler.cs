using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000058 RID: 88
	internal class EnvironmentalSettingsHandler : PacketHandler
	{
		// Token: 0x17000059 RID: 89
		// (get) Token: 0x06000279 RID: 633 RVA: 0x0000C380 File Offset: 0x0000A580
		internal override PacketType Type
		{
			get
			{
				return PacketType.EnvironmentalSettings;
			}
		}

		// Token: 0x0600027A RID: 634 RVA: 0x0000C384 File Offset: 0x0000A584
		internal override void Handle(Packet packet)
		{
			bool flag = packet.ReadBool();
			bool flag2 = packet.ReadBool();
			bool flag3 = packet.ReadBool();
			bool flag4 = packet.ReadBool();
			float num = packet.ReadFloat();
			float num2 = packet.ReadFloat();
			try
			{
				UnityEngine.Object.FindObjectOfType<MapConfig>().ApplySettings(new EnvironmentalSettings
				{
					Floodlights = flag,
					Rain = flag2,
					Snow = flag3,
					Fog = flag4,
					Gravity = num,
					Ambient_temperature = num2
				});
			}
			catch
			{
			}
		}
	}
}
