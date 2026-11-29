using System;
using PPGT.PacketSystem;
using UnityEngine;
using UnityEngine.Events;

namespace PPGT.LobbySystem
{
	// Token: 0x02000084 RID: 132
	internal static class Settings
	{
		// Token: 0x1700008B RID: 139
		// (get) Token: 0x06000315 RID: 789 RVA: 0x0000DDBB File Offset: 0x0000BFBB
		// (set) Token: 0x06000316 RID: 790 RVA: 0x0000DDC2 File Offset: 0x0000BFC2
		internal static bool ShowCursors { get; private set; } = true;

		// Token: 0x1700008C RID: 140
		// (get) Token: 0x06000317 RID: 791 RVA: 0x0000DDCA File Offset: 0x0000BFCA
		// (set) Token: 0x06000318 RID: 792 RVA: 0x0000DDD1 File Offset: 0x0000BFD1
		internal static bool CanSpawnObjects { get; private set; } = true;

		// Token: 0x1700008D RID: 141
		// (get) Token: 0x06000319 RID: 793 RVA: 0x0000DDD9 File Offset: 0x0000BFD9
		// (set) Token: 0x0600031A RID: 794 RVA: 0x0000DDE0 File Offset: 0x0000BFE0
		internal static bool CanDragObjects { get; private set; } = true;

		// Token: 0x1700008E RID: 142
		// (get) Token: 0x0600031B RID: 795 RVA: 0x0000DDE8 File Offset: 0x0000BFE8
		// (set) Token: 0x0600031C RID: 796 RVA: 0x0000DDEF File Offset: 0x0000BFEF
		internal static bool CanTogglePauseAndSlowmotion { get; private set; } = true;

		// Token: 0x1700008F RID: 143
		// (get) Token: 0x0600031D RID: 797 RVA: 0x0000DDF7 File Offset: 0x0000BFF7
		// (set) Token: 0x0600031E RID: 798 RVA: 0x0000DDFE File Offset: 0x0000BFFE
		internal static ushort ObjectsPacketPerSec
		{
			get
			{
				return Settings._ObjectsPacketPerSec;
			}
			set
			{
				Settings._ObjectsPacketPerSec = value;
				Settings.ObjectsPacketPerSecTime = 1f / (float)value;
			}
		}

		// Token: 0x17000090 RID: 144
		// (get) Token: 0x0600031F RID: 799 RVA: 0x0000DE13 File Offset: 0x0000C013
		// (set) Token: 0x06000320 RID: 800 RVA: 0x0000DE1A File Offset: 0x0000C01A
		internal static ushort PropertiesPacketPerSec
		{
			get
			{
				return Settings._PropertiesPacketPerSec;
			}
			set
			{
				Settings._PropertiesPacketPerSec = value;
				Settings.PropertiesPacketPerSecTime = 1f / (float)value;
			}
		}

		// Token: 0x17000091 RID: 145
		// (get) Token: 0x06000321 RID: 801 RVA: 0x0000DE2F File Offset: 0x0000C02F
		// (set) Token: 0x06000322 RID: 802 RVA: 0x0000DE36 File Offset: 0x0000C036
		internal static ushort EntitiesPacketPerSec
		{
			get
			{
				return Settings._EntitiesPacketPerSec;
			}
			set
			{
				Settings._EntitiesPacketPerSec = value;
				Settings.EntitiesPacketPerSecTime = 1f / (float)value;
			}
		}

		// Token: 0x17000092 RID: 146
		// (get) Token: 0x06000323 RID: 803 RVA: 0x0000DE4B File Offset: 0x0000C04B
		// (set) Token: 0x06000324 RID: 804 RVA: 0x0000DE52 File Offset: 0x0000C052
		internal static float ObjectsPacketPerSecTime { get; private set; } = 1f / (float)Settings._ObjectsPacketPerSec;

		// Token: 0x17000093 RID: 147
		// (get) Token: 0x06000325 RID: 805 RVA: 0x0000DE5A File Offset: 0x0000C05A
		// (set) Token: 0x06000326 RID: 806 RVA: 0x0000DE61 File Offset: 0x0000C061
		internal static float PropertiesPacketPerSecTime { get; private set; } = 1f / (float)Settings._PropertiesPacketPerSec;

		// Token: 0x17000094 RID: 148
		// (get) Token: 0x06000327 RID: 807 RVA: 0x0000DE69 File Offset: 0x0000C069
		// (set) Token: 0x06000328 RID: 808 RVA: 0x0000DE70 File Offset: 0x0000C070
		internal static float EntitiesPacketPerSecTime { get; private set; } = 1f / (float)Settings._EntitiesPacketPerSec;

		// Token: 0x06000329 RID: 809 RVA: 0x0000DE78 File Offset: 0x0000C078
		internal static void Apply(bool showCursors, bool canSpawnObjects, bool canDragObjects, bool canTogglePauseAndSlowmotion, ushort objectsPacketPerSec, ushort propertiesPacketPerSec, ushort entitiesPacketPerSec)
		{
			Settings.ShowCursors = showCursors;
			Settings.CanSpawnObjects = canSpawnObjects;
			Settings.CanDragObjects = canDragObjects;
			Settings.CanTogglePauseAndSlowmotion = canTogglePauseAndSlowmotion;
			Settings.ObjectsPacketPerSec = objectsPacketPerSec;
			Settings.PropertiesPacketPerSec = propertiesPacketPerSec;
			Settings.EntitiesPacketPerSec = entitiesPacketPerSec;
			Settings.OnApply.Invoke();
		}

		internal static ushort GetPhysicsMatchedRate()
		{
			float fixedDt = Mathf.Max(Time.fixedDeltaTime, 0.005f);
			return (ushort)Mathf.Clamp(Mathf.RoundToInt(1f / fixedDt), 20, 90);
		}

		// Token: 0x0600032A RID: 810 RVA: 0x0000DEB4 File Offset: 0x0000C0B4
		internal static void Load()
		{
			if (!PlayerPrefs.HasKey("ShowCursors"))
			{
				PlayerPrefs.SetInt("ShowCursors", 1);
			}
			else
			{
				Settings.ShowCursors = PlayerPrefs.GetInt("ShowCursors") == 1;
			}
			if (!PlayerPrefs.HasKey("CanSpawnObjects"))
			{
				PlayerPrefs.SetInt("CanSpawnObjects", 1);
			}
			else
			{
				Settings.CanSpawnObjects = PlayerPrefs.GetInt("CanSpawnObjects") == 1;
			}
			if (!PlayerPrefs.HasKey("CanDragObjects"))
			{
				PlayerPrefs.SetInt("CanDragObjects", 1);
			}
			else
			{
				Settings.CanDragObjects = PlayerPrefs.GetInt("CanDragObjects") == 1;
			}
			if (!PlayerPrefs.HasKey("CanTogglePauseAndSlowmotion"))
			{
				PlayerPrefs.SetInt("CanTogglePauseAndSlowmotion", 1);
			}
			else
			{
				Settings.CanTogglePauseAndSlowmotion = PlayerPrefs.GetInt("CanTogglePauseAndSlowmotion") == 1;
			}
			if (!PlayerPrefs.HasKey("ObjectsPacketPerSec"))
			{
				Settings.ObjectsPacketPerSec = Settings.GetPhysicsMatchedRate();
				PlayerPrefs.SetInt("ObjectsPacketPerSec", (int)Settings.ObjectsPacketPerSec);
			}
			else
			{
				int savedRate = PlayerPrefs.GetInt("ObjectsPacketPerSec");
				Settings.ObjectsPacketPerSec = (ushort)(savedRate < 1 || savedRate > 120 ? Settings.GetPhysicsMatchedRate() : savedRate);
			}
			if (!PlayerPrefs.HasKey("PropertiesPacketPerSec"))
			{
				PlayerPrefs.SetInt("PropertiesPacketPerSec", (int)Settings.PropertiesPacketPerSec);
			}
			else
			{
				Settings.PropertiesPacketPerSec = (ushort)PlayerPrefs.GetInt("PropertiesPacketPerSec");
			}
			if (!PlayerPrefs.HasKey("EntitiesPacketPerSec"))
			{
				PlayerPrefs.SetInt("EntitiesPacketPerSec", (int)Settings.EntitiesPacketPerSec);
				return;
			}
			Settings.EntitiesPacketPerSec = (ushort)PlayerPrefs.GetInt("EntitiesPacketPerSec");
		}

		// Token: 0x0600032B RID: 811 RVA: 0x0000DFF4 File Offset: 0x0000C1F4
		internal static void Save()
		{
			PlayerPrefs.SetInt("ShowCursors", Settings.ShowCursors ? 1 : 0);
			PlayerPrefs.SetInt("CanSpawnObjects", Settings.CanSpawnObjects ? 1 : 0);
			PlayerPrefs.SetInt("CanDragObjects", Settings.CanDragObjects ? 1 : 0);
			PlayerPrefs.SetInt("CanTogglePauseAndSlowmotion", Settings.CanTogglePauseAndSlowmotion ? 1 : 0);
			PlayerPrefs.SetInt("ObjectsPacketPerSec", (int)Settings.ObjectsPacketPerSec);
			PlayerPrefs.SetInt("PropertiesPacketPerSec", (int)Settings.PropertiesPacketPerSec);
			PlayerPrefs.SetInt("EntitiesPacketPerSec", (int)Settings.EntitiesPacketPerSec);
		}

		// Token: 0x0600032C RID: 812 RVA: 0x0000E082 File Offset: 0x0000C282
		internal static void SendPacketToEveryone()
		{
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost)
			{
				Settings.GetPacket().SendToEveryone(1);
			}
		}

		// Token: 0x0600032D RID: 813 RVA: 0x0000E09D File Offset: 0x0000C29D
		internal static void SendPacketTo(uint playerId)
		{
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost)
			{
				Settings.GetPacket().SendTo(playerId, 1);
			}
		}

		// Token: 0x0600032E RID: 814 RVA: 0x0000E0BC File Offset: 0x0000C2BC
		private static Packet GetPacket()
		{
			Packet packet = new Packet(PacketType.Settings);
			packet.Write(Settings.ShowCursors);
			packet.Write(Settings.CanSpawnObjects);
			packet.Write(Settings.CanDragObjects);
			packet.Write(Settings.CanTogglePauseAndSlowmotion);
			packet.Write(Settings.ObjectsPacketPerSec);
			packet.Write(Settings.PropertiesPacketPerSec);
			packet.Write(Settings.EntitiesPacketPerSec);
			return packet;
		}

		// Token: 0x04000156 RID: 342
		internal static readonly UnityEvent OnApply = new UnityEvent();

		// Token: 0x04000157 RID: 343
		private static ushort _ObjectsPacketPerSec = 60;

		// Token: 0x04000158 RID: 344
		private static ushort _PropertiesPacketPerSec = 20;

		// Token: 0x04000159 RID: 345
		private static ushort _EntitiesPacketPerSec = 20;
	}
}
