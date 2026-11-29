using System;
using System.Linq;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000079 RID: 121
	internal class SceneSwitchHandler : PacketHandler
	{
		// Token: 0x1700007A RID: 122
		// (get) Token: 0x060002DC RID: 732 RVA: 0x0000CEE4 File Offset: 0x0000B0E4
		internal override PacketType Type
		{
			get
			{
				return PacketType.SceneSwitch;
			}
		}

		// Token: 0x060002DD RID: 733 RVA: 0x0000CEE8 File Offset: 0x0000B0E8
		internal override void Handle(Packet packet)
		{
			string sceneName = packet.ReadString();
			string mapName = packet.ReadString();
			MapLoaderBehaviour.CurrentMap = MapRegistry.GetAllMaps().FirstOrDefault<Map>((Map m) => m.name == mapName);
			SceneSwitchBehaviour sceneSwitchBehaviour = UnityEngine.Object.FindObjectsOfType<SceneSwitchBehaviour>(true).FirstOrDefault<SceneSwitchBehaviour>((SceneSwitchBehaviour ssb) => ssb.SceneName == sceneName);
			if (sceneSwitchBehaviour == null)
			{
				return;
			}
			sceneSwitchBehaviour.Switch();
		}
	}
}
