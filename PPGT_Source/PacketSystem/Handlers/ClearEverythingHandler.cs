using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200004B RID: 75
	internal class ClearEverythingHandler : PacketHandler
	{
		// Token: 0x1700004C RID: 76
		// (get) Token: 0x06000252 RID: 594 RVA: 0x0000BC7A File Offset: 0x00009E7A
		internal override PacketType Type
		{
			get
			{
				return PacketType.ClearEverything;
			}
		}

		// Token: 0x06000253 RID: 595 RVA: 0x0000BC80 File Offset: 0x00009E80
		internal override void Handle(Packet packet)
		{
			ClearButtonBehaviour clearButtonBehaviour = UnityEngine.Object.FindObjectOfType<ClearButtonBehaviour>();
			EnvironmentalSettings settings = null;
			if (MapConfig.Instance)
			{
				settings = CloneUtil.ShallowClone<EnvironmentalSettings>(MapConfig.Instance.Settings);
				MapLightBehaviour.StartEnabled = settings.Floodlights;
			}
			ObjectPoolBehaviour[] array = UnityEngine.Object.FindObjectsOfType<ObjectPoolBehaviour>();
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Clear();
			}
			foreach (GameObject gameObject in UnityEngine.Object.FindObjectsOfType<GameObject>())
			{
				if (Utils.HasLayer(clearButtonBehaviour.ToRemove, gameObject.layer))
				{
					UnityEngine.Object.Destroy(gameObject);
				}
			}
			DecalControllerBehaviour[] array3 = UnityEngine.Object.FindObjectsOfType<DecalControllerBehaviour>();
			for (int k = 0; k < array3.Length; k++)
			{
				array3[k].Clear();
			}
			UndoControllerBehaviour.ClearHistory();
			if (AmbientTemperatureGridBehaviour.Instance)
			{
				AmbientTemperatureGridBehaviour.Instance.World.Clear();
			}
			UnityEngine.Object.FindObjectOfType<MapLoaderBehaviour>().Load();
			clearButtonBehaviour.StartCoroutine(Utils.NextFrameCoroutine(delegate
			{
				if (MapConfig.Instance)
				{
					settings.CopyTo(MapConfig.Instance.Settings);
					MapConfig.Instance.ApplySettings(MapConfig.Instance.Settings);
				}
				if (EnvironmentSettingsController.Main)
				{
					EnvironmentSettingsController.Main.Start();
				}
				if (MapConfig.Instance)
				{
					foreach (MapLightBehaviour mapLightBehaviour in UnityEngine.Object.FindObjectsOfType<MapLightBehaviour>())
					{
						if (mapLightBehaviour.enabled)
						{
							if (MapConfig.Instance.Settings.Floodlights)
							{
								mapLightBehaviour.ActivateInstantly();
							}
							else
							{
								mapLightBehaviour.DeactivateInstantly();
							}
						}
					}
				}
			}));
			NotificationControllerBehaviour.Show("Cleared room");
		}
	}
}
