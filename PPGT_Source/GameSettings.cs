using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT
{
	// Token: 0x02000008 RID: 8
	internal class GameSettings
	{
		// Token: 0x0600001F RID: 31 RVA: 0x00002AC0 File Offset: 0x00000CC0
		internal GameSettings(Preferences preferences)
		{
			this.CollisionQuality = (byte)preferences.CollisionQuality;
			this.PhysicsIterations = preferences.PhysicsIterations;
			this.StopAnimationOnDamage = preferences.StopAnimationOnDamage;
			this.DropOnDeath = preferences.DropOnDeath;
			this.SlowMotionSpeed = preferences.SlowMotionSpeed;
			this.AmbientTemperatureTransfer = preferences.AmbientTemperatureTransfer;
			this.ProceduralFragments = preferences.ProceduralFragments;
			this.FragilityMultiplier = preferences.FragilityMultiplier;
			this.LimbCrushing = preferences.LimbCrushing;
			this.BrainDamage = preferences.BrainDamage;
			this.AutoHealWounds = preferences.AutoHealWounds;
			this.DismembermentLooseTissue = preferences.DismembermentLooseTissue;
			this.CrushForceMultiplier = preferences.CrushForceMultiplier;
		}

		// Token: 0x06000020 RID: 32 RVA: 0x00002B70 File Offset: 0x00000D70
		internal GameSettings(byte collisionQuality, int physicsIterations, bool stopAnimationOnDamage, bool dropOnDeath, float slowMotionSpeed, bool ambientTemperatureTransfer, bool proceduralFragments, float fragilityMultiplier, bool limbCrushing, bool brainDamage, bool autoHealWounds, bool dismembermentLooseTissue, float crushForceMultiplier)
		{
			this.CollisionQuality = collisionQuality;
			this.PhysicsIterations = physicsIterations;
			this.StopAnimationOnDamage = stopAnimationOnDamage;
			this.DropOnDeath = dropOnDeath;
			this.SlowMotionSpeed = slowMotionSpeed;
			this.AmbientTemperatureTransfer = ambientTemperatureTransfer;
			this.ProceduralFragments = proceduralFragments;
			this.FragilityMultiplier = fragilityMultiplier;
			this.LimbCrushing = limbCrushing;
			this.BrainDamage = brainDamage;
			this.AutoHealWounds = autoHealWounds;
			this.DismembermentLooseTissue = dismembermentLooseTissue;
			this.CrushForceMultiplier = crushForceMultiplier;
		}

		// Token: 0x17000006 RID: 6
		// (get) Token: 0x06000021 RID: 33 RVA: 0x00002BE8 File Offset: 0x00000DE8
		private static SettingsTabsController CachedTabsController
		{
			get
			{
				if (GameSettings.TabsController == null)
				{
					GameSettings.TabsController = UnityEngine.Object.FindObjectOfType<SettingsTabsController>(true);
				}
				return GameSettings.TabsController;
			}
		}

		// Token: 0x17000007 RID: 7
		// (get) Token: 0x06000022 RID: 34 RVA: 0x00002C07 File Offset: 0x00000E07
		private static VideoSettingsInitBehaviour CachedVideoSettingsInit
		{
			get
			{
				if (GameSettings.VideoSettingsInit == null)
				{
					GameSettings.VideoSettingsInit = UnityEngine.Object.FindObjectOfType<VideoSettingsInitBehaviour>(true);
				}
				return GameSettings.VideoSettingsInit;
			}
		}

		// Token: 0x17000008 RID: 8
		// (get) Token: 0x06000023 RID: 35 RVA: 0x00002C26 File Offset: 0x00000E26
		// (set) Token: 0x06000024 RID: 36 RVA: 0x00002C2D File Offset: 0x00000E2D
		internal static GameSettings HostSettings { get; private set; }

		// Token: 0x17000009 RID: 9
		// (get) Token: 0x06000025 RID: 37 RVA: 0x00002C35 File Offset: 0x00000E35
		// (set) Token: 0x06000026 RID: 38 RVA: 0x00002C3C File Offset: 0x00000E3C
		internal static GameSettings LocalSettings { get; private set; }

		// Token: 0x06000027 RID: 39 RVA: 0x00002C44 File Offset: 0x00000E44
		internal static void DeactivateSettingTemplates()
		{
			if (!LobbyManager.IsHost)
			{
				for (int i = 0; i < GameSettings.CachedTabsController.Settings.Length; i++)
				{
					if (GameSettings.CachedTabsController.Settings[i].gameObject.activeSelf)
					{
						string name = GameSettings.CachedTabsController.Settings[i].name;
						if (GameSettings.DeactivatedSettingTemplates.ContainsKey(name))
						{
							GameSettings.CachedTabsController.Settings[i].gameObject.SetActive(false);
						}
					}
				}
			}
		}

		// Token: 0x06000028 RID: 40 RVA: 0x00002CC0 File Offset: 0x00000EC0
		internal static void RegenerateSettings()
		{
			SettingsGeneratorBehaviour settingsGeneratorBehaviour = UnityEngine.Object.FindObjectOfType<SettingsGeneratorBehaviour>(true);
			if (settingsGeneratorBehaviour)
			{
				for (int i = 0; i < settingsGeneratorBehaviour.transform.childCount; i++)
				{
					UnityEngine.Object.Destroy(settingsGeneratorBehaviour.transform.GetChild(i).gameObject);
				}
				settingsGeneratorBehaviour.Generate();
				settingsGeneratorBehaviour.SettingsTabsController.SetCategory(Patcher.ActiveSettingCategory);
			}
		}

		// Token: 0x06000029 RID: 41 RVA: 0x00002D20 File Offset: 0x00000F20
		internal static void Receive(byte collisionQuality, int physicsIterations, bool stopAnimationOnDamage, bool dropOnDeath, float slowMotionSpeed, bool ambientTemperatureTransfer, bool proceduralFragments, float fragilityMultiplier, bool limbCrushing, bool brainDamage, bool autoHealWounds, bool dismembermentLooseTissue, float crushForceMultiplier)
		{
			GameSettings.HostSettings = new GameSettings(collisionQuality, physicsIterations, stopAnimationOnDamage, dropOnDeath, slowMotionSpeed, ambientTemperatureTransfer, proceduralFragments, fragilityMultiplier, limbCrushing, brainDamage, autoHealWounds, dismembermentLooseTissue, crushForceMultiplier);
			GameSettings.ApplyHostSettings();
			GameSettings.CachedVideoSettingsInit.Sync();
		}

		// Token: 0x0600002A RID: 42 RVA: 0x00002D5C File Offset: 0x00000F5C
		internal static void SendPacket()
		{
			Packet packet = new Packet(PacketType.GameSettings);
			packet.Write((byte)UserPreferenceManager.Current.CollisionQuality);
			packet.Write(UserPreferenceManager.Current.PhysicsIterations);
			packet.Write(UserPreferenceManager.Current.StopAnimationOnDamage);
			packet.Write(UserPreferenceManager.Current.DropOnDeath);
			packet.Write(UserPreferenceManager.Current.SlowMotionSpeed);
			packet.Write(UserPreferenceManager.Current.AmbientTemperatureTransfer);
			packet.Write(UserPreferenceManager.Current.ProceduralFragments);
			packet.Write(UserPreferenceManager.Current.FragilityMultiplier);
			packet.Write(UserPreferenceManager.Current.LimbCrushing);
			packet.Write(UserPreferenceManager.Current.BrainDamage);
			packet.Write(UserPreferenceManager.Current.AutoHealWounds);
			packet.Write(UserPreferenceManager.Current.DismembermentLooseTissue);
			packet.Write(UserPreferenceManager.Current.CrushForceMultiplier);
			packet.SendToEveryone(0);
		}

		// Token: 0x0600002B RID: 43 RVA: 0x00002E46 File Offset: 0x00001046
		internal static void SaveLocalSettings()
		{
			GameSettings.LocalSettings = new GameSettings(UserPreferenceManager.Current);
		}

		// Token: 0x0600002C RID: 44 RVA: 0x00002E58 File Offset: 0x00001058
		internal static void ApplyLocalSettings()
		{
			if (GameSettings.LocalSettings == null)
			{
				throw new Exception("Local settings not saved");
			}
			UserPreferenceManager.Current.CollisionQuality = (CollisionQuality)GameSettings.LocalSettings.CollisionQuality;
			UserPreferenceManager.Current.PhysicsIterations = GameSettings.LocalSettings.PhysicsIterations;
			UserPreferenceManager.Current.StopAnimationOnDamage = GameSettings.LocalSettings.StopAnimationOnDamage;
			UserPreferenceManager.Current.StopAnimationOnDamage = GameSettings.LocalSettings.StopAnimationOnDamage;
			UserPreferenceManager.Current.DropOnDeath = GameSettings.LocalSettings.DropOnDeath;
			UserPreferenceManager.Current.SlowMotionSpeed = GameSettings.LocalSettings.SlowMotionSpeed;
			UserPreferenceManager.Current.AmbientTemperatureTransfer = GameSettings.LocalSettings.AmbientTemperatureTransfer;
			UserPreferenceManager.Current.ProceduralFragments = GameSettings.LocalSettings.ProceduralFragments;
			UserPreferenceManager.Current.FragilityMultiplier = GameSettings.LocalSettings.FragilityMultiplier;
			UserPreferenceManager.Current.LimbCrushing = GameSettings.LocalSettings.LimbCrushing;
			UserPreferenceManager.Current.BrainDamage = GameSettings.LocalSettings.BrainDamage;
			UserPreferenceManager.Current.AutoHealWounds = GameSettings.LocalSettings.AutoHealWounds;
			UserPreferenceManager.Current.DismembermentLooseTissue = GameSettings.LocalSettings.DismembermentLooseTissue;
			UserPreferenceManager.Current.CrushForceMultiplier = GameSettings.LocalSettings.CrushForceMultiplier;
		}

		// Token: 0x0600002D RID: 45 RVA: 0x00002F90 File Offset: 0x00001190
		internal static void ApplyHostSettings()
		{
			if (GameSettings.HostSettings == null)
			{
				throw new Exception("Host settings not received");
			}
			UserPreferenceManager.Current.CollisionQuality = (CollisionQuality)GameSettings.HostSettings.CollisionQuality;
			UserPreferenceManager.Current.PhysicsIterations = GameSettings.HostSettings.PhysicsIterations;
			UserPreferenceManager.Current.StopAnimationOnDamage = GameSettings.HostSettings.StopAnimationOnDamage;
			UserPreferenceManager.Current.DropOnDeath = GameSettings.HostSettings.DropOnDeath;
			UserPreferenceManager.Current.SlowMotionSpeed = GameSettings.HostSettings.SlowMotionSpeed;
			UserPreferenceManager.Current.AmbientTemperatureTransfer = GameSettings.HostSettings.AmbientTemperatureTransfer;
			UserPreferenceManager.Current.ProceduralFragments = GameSettings.HostSettings.ProceduralFragments;
			UserPreferenceManager.Current.FragilityMultiplier = GameSettings.HostSettings.FragilityMultiplier;
			UserPreferenceManager.Current.LimbCrushing = GameSettings.HostSettings.LimbCrushing;
			UserPreferenceManager.Current.BrainDamage = GameSettings.HostSettings.BrainDamage;
			UserPreferenceManager.Current.AutoHealWounds = GameSettings.HostSettings.AutoHealWounds;
			UserPreferenceManager.Current.DismembermentLooseTissue = GameSettings.HostSettings.DismembermentLooseTissue;
			UserPreferenceManager.Current.CrushForceMultiplier = GameSettings.HostSettings.CrushForceMultiplier;
		}

		// Token: 0x0400000E RID: 14
		private static SettingsTabsController TabsController;

		// Token: 0x0400000F RID: 15
		private static VideoSettingsInitBehaviour VideoSettingsInit;

		// Token: 0x04000010 RID: 16
		private static readonly Dictionary<string, SettingCategory> DeactivatedSettingTemplates = new Dictionary<string, SettingCategory>
		{
			{ "Collision quality", (SettingCategory)0 },
			{ "Physics iteration count", (SettingCategory)0 },
			{ "Stop animation on damage", (SettingCategory)0 },
			{ "Drop on death", (SettingCategory)0 },
			{ "Slow motion speed modifier", (SettingCategory)0 },
			{ "Ambient temperature transfer", (SettingCategory)0 },
			{ "Procedural fragments", (SettingCategory)1 },
			{ "Fragility multiplier", (SettingCategory)1 },
			{ "Limb crushing", (SettingCategory)1 },
			{ "Brain damage", (SettingCategory)1 },
			{ "Slowly heal injuries", (SettingCategory)1 },
			{ "Dismemberment loose tissue", (SettingCategory)1 },
			{ "Crush force multiplier", (SettingCategory)1 }
		};

		// Token: 0x04000011 RID: 17
		internal readonly bool AmbientTemperatureTransfer;

		// Token: 0x04000012 RID: 18
		internal readonly bool AutoHealWounds;

		// Token: 0x04000013 RID: 19
		internal readonly bool BrainDamage;

		// Token: 0x04000014 RID: 20
		internal readonly byte CollisionQuality;

		// Token: 0x04000015 RID: 21
		internal readonly float CrushForceMultiplier;

		// Token: 0x04000016 RID: 22
		internal readonly bool DismembermentLooseTissue;

		// Token: 0x04000017 RID: 23
		internal readonly bool DropOnDeath;

		// Token: 0x04000018 RID: 24
		internal readonly float FragilityMultiplier;

		// Token: 0x04000019 RID: 25
		internal readonly bool LimbCrushing;

		// Token: 0x0400001A RID: 26
		internal readonly int PhysicsIterations;

		// Token: 0x0400001B RID: 27
		internal readonly bool ProceduralFragments;

		// Token: 0x0400001C RID: 28
		internal readonly float SlowMotionSpeed;

		// Token: 0x0400001D RID: 29
		internal readonly bool StopAnimationOnDamage;
	}
}
