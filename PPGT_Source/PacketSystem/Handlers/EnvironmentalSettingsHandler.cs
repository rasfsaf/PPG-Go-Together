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
				MapConfig mapConfig = UnityEngine.Object.FindObjectOfType<MapConfig>();
				if (mapConfig != null)
				{
					EnvironmentalSettings env = mapConfig.Settings != null ? mapConfig.Settings : new EnvironmentalSettings();
					env.Floodlights = flag;
					env.Rain = flag2;
					env.Snow = flag3;
					env.Fog = flag4;
					env.Gravity = num;
					env.Ambient_temperature = num2;
					mapConfig.ApplySettings(env);
				}
			}
			catch
			{
			}
		}
	}
}
