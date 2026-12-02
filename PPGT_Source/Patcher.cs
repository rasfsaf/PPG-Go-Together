using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Ceras;
using HarmonyLib;
using Newtonsoft.Json;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using PPGT.Protocol;
using PPGT.Syncing;
using PPGT.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PPGT
{
	// Token: 0x02000010 RID: 16
	[HarmonyPatch]
	internal static class Patcher
	{
		// Token: 0x1700000F RID: 15
		// (get) Token: 0x06000058 RID: 88 RVA: 0x00003B55 File Offset: 0x00001D55
		// (set) Token: 0x06000059 RID: 89 RVA: 0x00003B5C File Offset: 0x00001D5C
		internal static int SelectedToolIndex { get; private set; }

		// Token: 0x17000010 RID: 16
		// (get) Token: 0x0600005A RID: 90 RVA: 0x00003B64 File Offset: 0x00001D64
		// (set) Token: 0x0600005B RID: 91 RVA: 0x00003B6B File Offset: 0x00001D6B
		internal static int SelectedPowerIndex { get; private set; }

		// Token: 0x17000011 RID: 17
		// (get) Token: 0x0600005C RID: 92 RVA: 0x00003B73 File Offset: 0x00001D73
		// (set) Token: 0x0600005D RID: 93 RVA: 0x00003B7A File Offset: 0x00001D7A
		internal static CerasSerializer Serializer { get; private set; }

		// Token: 0x17000012 RID: 18
		// (get) Token: 0x0600005E RID: 94 RVA: 0x00003B82 File Offset: 0x00001D82
		// (set) Token: 0x0600005F RID: 95 RVA: 0x00003B89 File Offset: 0x00001D89
		internal static SettingCategory ActiveSettingCategory { get; private set; }

		// Token: 0x06000060 RID: 96 RVA: 0x00003B94 File Offset: 0x00001D94
		internal static bool TryPatch(out string err)
		{
			bool flag;
			try
			{
				new Harmony("ppgt").PatchAll();
				err = null;
				flag = true;
			}
			catch (Exception ex)
			{
				err = ex.Message + ": " + ex.InnerException.Message;
				flag = false;
			}
			return flag;
		}

		// Token: 0x06000061 RID: 97 RVA: 0x00003BEC File Offset: 0x00001DEC
		[HarmonyPatch(typeof(ContraptionSerialiser), "Initialise")]
		[HarmonyPostfix]
		private static void Postfix(CerasSerializer ___cerasSerializer)
		{
			Patcher.Serializer = ___cerasSerializer;
		}

		// Token: 0x06000062 RID: 98 RVA: 0x00003BF4 File Offset: 0x00001DF4
		[HarmonyPatch(typeof(SceneSwitchBehaviour), "Switch")]
		[HarmonyPrefix]
		private static bool Prefix(SceneSwitchBehaviour __instance)
		{
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost)
			{
				if (!LobbyManager.IsAllInitialized)
				{
					PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message("Failed to load the map!", "Not all members are loaded.", null, null));
					if (UnityEngine.Object.FindObjectOfType<MenuController>().CurrentPage.name == "Map Selection")
					{
						MenuController.SetPage("Main");
					}
					return false;
				}
				LobbyManager.SetMapRunning(true);
				Packet packet = new Packet(PacketType.SceneSwitch);
				packet.Write(__instance.SceneName);
				packet.Write(MapLoaderBehaviour.CurrentMap.name);
				packet.SendToEveryone(1);
			}
			return true;
		}

		// Token: 0x06000063 RID: 99 RVA: 0x00003CA4 File Offset: 0x00001EA4
		[HarmonyPatch(typeof(CatalogBehaviour), "Spawn", new Type[]
		{
			typeof(SpawnableAsset),
			typeof(bool)
		})]
		[HarmonyPrefix]
		private static bool Prefix(SpawnableAsset e, bool flipped, ref bool __state)
		{
			__state = false;
			if (LobbyManager.LobbyIsExists)
			{
				if (!LobbyManager.IsHost && !Settings.CanSpawnObjects)
				{
					return false;
				}
				uint baseId = UniqueObject.BeginPlayerScope();
				__state = true;
				Packet packet = new Packet(PacketType.SpawnObject);
				packet.Write(baseId);
				packet.Write(e.name);
				packet.Write(flipped);
				packet.Write(Global.main.MousePosition);
				packet.SendToEveryone(1);
			}
			return true;
		}

		[HarmonyPatch(typeof(CatalogBehaviour), "Spawn", new Type[]
		{
			typeof(SpawnableAsset),
			typeof(bool)
		})]
		[HarmonyPostfix]
		[HarmonyPriority(Priority.Last)]
		private static void PostfixSpawnScope(bool __state)
		{
			if (__state)
			{
				UniqueObject.EndScope();
			}
		}

		// Token: 0x06000064 RID: 100 RVA: 0x00003CF8 File Offset: 0x00001EF8
		[HarmonyPatch(typeof(Global), "TogglePaused")]
		[HarmonyPrefix]
		private static bool Prefix2()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost || Settings.CanTogglePauseAndSlowmotion;
		}

		// Token: 0x06000065 RID: 101 RVA: 0x00003CF8 File Offset: 0x00001EF8
		[HarmonyPatch(typeof(Global), "ToggleSlowmotion")]
		[HarmonyPrefix]
		private static bool Prefix3()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost || Settings.CanTogglePauseAndSlowmotion;
		}

		// Token: 0x06000066 RID: 102 RVA: 0x00003D0F File Offset: 0x00001F0F
		[HarmonyPatch(typeof(DragTool), "OnSelect")]
		[HarmonyPrefix]
		private static bool Prefix4()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost || Settings.CanDragObjects;
		}

		[HarmonyPatch(typeof(DragTool), "OnSelect")]
		[HarmonyPostfix]
		private static void PostfixDragOnSelect()
		{
			if (LobbyManager.LobbyIsExists && !LobbyManager.IsHost && Settings.CanDragObjects)
			{
				DraggingSync.BeginGlobalDrag();
			}
		}

		// Token: 0x06000067 RID: 103 RVA: 0x00003D26 File Offset: 0x00001F26
		[HarmonyPatch(typeof(CatalogBehaviour), "PerformInstantiation", new Type[]
		{
			typeof(SpawnableAsset),
			typeof(Vector3),
			typeof(bool),
			typeof(float)
		}, new ArgumentType[]
		{
			ArgumentType.Normal,
			ArgumentType.Normal,
			ArgumentType.Ref,
			ArgumentType.Normal
		})]
		[HarmonyPostfix]
		private static void Postfix(GameObject __result)
		{
			if (__result != null)
			{
				ModUtils.MakeSyncable(__result);
			}
		}

		// Token: 0x06000068 RID: 104 RVA: 0x00003D2E File Offset: 0x00001F2E
		[HarmonyPatch(typeof(ToolControllerBehaviour), "SetTool")]
		[HarmonyPostfix]
		private static void Postfix(int index, ToolTab tab)
		{
			Patcher.SelectedToolIndex = (((int)tab == 0) ? index : (-1));
		}

		// Token: 0x06000069 RID: 105 RVA: 0x00003D3C File Offset: 0x00001F3C
		[HarmonyPatch(typeof(ToolControllerBehaviour), "SetTool")]
		[HarmonyPostfix]
		private static void Postfix0(int index, ToolTab tab)
		{
			Patcher.SelectedPowerIndex = (((int)tab == 1) ? index : (-1));
		}

		// Token: 0x0600006A RID: 106 RVA: 0x00003D4B File Offset: 0x00001F4B
		[HarmonyPatch(typeof(ContextMenuBehaviour), "NoCollideAction")]
		[HarmonyPrefix]
		private static void Prefix(ContextMenuBehaviour __instance, ref bool __state)
		{
			__state = __instance.isNoCollide;
		}

		// Token: 0x0600006B RID: 107 RVA: 0x00003D58 File Offset: 0x00001F58
		[HarmonyPatch(typeof(ContextMenuBehaviour), "NoCollideAction")]
		[HarmonyPostfix]
		private static void Postfix(bool __state)
		{
			using (IEnumerator<PhysicalBehaviour> enumerator = SelectionController.Main.SelectedObjects.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					UniqueObject uniqueObject;
					if (enumerator.Current.TryGetComponent<UniqueObject>(out uniqueObject))
					{
						Packet packet = new Packet(PacketType.ObjectToggleCollision);
						packet.Write(uniqueObject.ID);
						packet.Write(__state);
						packet.SendToEveryone(1);
					}
				}
			}
		}

		// Token: 0x0600006C RID: 108 RVA: 0x00003DCC File Offset: 0x00001FCC
		[HarmonyPatch(typeof(SelectionController), "UserDeleteSelection")]
		[HarmonyPrefix]
		private static void Postfix1()
		{
			Packet packet = new Packet(PacketType.ObjectDelete);
			List<Transform> list = new List<Transform>();
			List<uint> list2 = new List<uint>();
			foreach (PhysicalBehaviour physicalBehaviour in SelectionController.Main.SelectedObjects)
			{
				UniqueObject uniqueObject;
				if (!list.Contains(physicalBehaviour.transform.root) && physicalBehaviour.transform.root.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					list.Add(physicalBehaviour.transform.root);
					list2.Add(uniqueObject.ID);
				}
			}
			packet.Write(list2.Count);
			foreach (uint num in list2)
			{
				packet.Write(num);
			}
			packet.SendToEveryone(2, 1);
		}

		// Token: 0x0600006D RID: 109 RVA: 0x00003EC8 File Offset: 0x000020C8
		[HarmonyPatch(typeof(ObjectCreationAction), "Undo")]
		[HarmonyPostfix]
		private static void Postfix0(ObjectCreationAction __instance)
		{
			List<uint> list = new List<uint>();
			foreach (UnityEngine.Object @object in __instance.RelevantObjects)
			{
				GameObject gameObject = @object as GameObject;
				UniqueObject uniqueObject;
				if (gameObject != null && gameObject.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					list.Add(uniqueObject.ID);
				}
			}
			Packet packet = new Packet(PacketType.ObjectCreationUndo);
			packet.Write(list.Count);
			foreach (uint num in list)
			{
				packet.Write(num);
			}
			packet.SendToEveryone(2, 1);
		}

		// Token: 0x0600006E RID: 110 RVA: 0x00003F98 File Offset: 0x00002198
		[HarmonyPatch(typeof(PasteLoadAction), "Undo")]
		[HarmonyPostfix]
		private static void Prefix(PasteLoadAction __instance, string ___displayName)
		{
			List<uint> list = new List<uint>();
			foreach (UnityEngine.Object @object in __instance.RelevantObjects)
			{
				GameObject gameObject = @object as GameObject;
				UniqueObject uniqueObject;
				if (gameObject != null && gameObject.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					list.Add(uniqueObject.ID);
				}
			}
			Packet packet = new Packet(PacketType.ObjectPasteUndo);
			packet.Write(___displayName);
			packet.Write(list.Count);
			foreach (uint num in list)
			{
				packet.Write(num);
			}
			packet.SendToEveryone(2, 1);
		}

		// Token: 0x0600006F RID: 111 RVA: 0x0000406C File Offset: 0x0000226C
		[HarmonyPatch(typeof(ClearButtonBehaviour), "ClearEverything")]
		[HarmonyPostfix]
		private static void Postfix()
		{
			new Packet(PacketType.ClearEverything).SendToEveryone(1);
		}

		// Token: 0x06000070 RID: 112 RVA: 0x0000407B File Offset: 0x0000227B
		[HarmonyPatch(typeof(ClearDebrisBehaviour), "Clear")]
		[HarmonyPostfix]
		private static void Postfix0()
		{
			new Packet(PacketType.ClearDebris).SendToEveryone(1);
		}

		// Token: 0x06000071 RID: 113 RVA: 0x0000408C File Offset: 0x0000228C
		[HarmonyPatch(typeof(MapConfig), "ApplySettings")]
		[HarmonyPostfix]
		private static void Postfix(EnvironmentalSettings settings)
		{
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost)
			{
				Packet packet = new Packet(PacketType.EnvironmentalSettings);
				packet.Write(settings.Floodlights);
				packet.Write(settings.Rain);
				packet.Write(settings.Snow);
				packet.Write(settings.Fog);
				packet.Write(settings.Gravity);
				packet.Write(settings.Ambient_temperature);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x06000072 RID: 114 RVA: 0x000040FC File Offset: 0x000022FC
		[HarmonyPatch(typeof(PersonBehaviour), "Awake")]
		[HarmonyPrefix]
		private static void Prefix(PersonBehaviour __instance, ref bool __state)
		{
			__state = __instance.RandomisedSize;
			__instance.RandomisedSize = false;
		}

		// Token: 0x06000073 RID: 115 RVA: 0x00004110 File Offset: 0x00002310
		[HarmonyPatch(typeof(PersonBehaviour), "Awake")]
		[HarmonyPostfix]
		private static void Postfix(PersonBehaviour __instance, bool __state)
		{
			__instance.RandomisedSize = __state;
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && __state && __instance.TryGetComponent<UniqueObject>(out uniqueObject))
			{
				float num = UnityEngine.Random.Range(1.59f, 2f) / 2f / 0.82397f;
				Packet packet = new Packet(PacketType.PersonScale);
				packet.Write(uniqueObject.ID);
				packet.Write(num);
				packet.SendToEveryone(1);
				__instance.transform.localScale = new Vector3(num, num, 1f);
			}
		}

		// Token: 0x06000074 RID: 116 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DestroyableBehaviour), "Update")]
		[HarmonyPrefix]
		private static bool Prefix10()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x06000075 RID: 117 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DestroyableBehaviour), "EvaluateCollision")]
		[HarmonyPrefix]
		private static bool Prefix11()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x06000076 RID: 118 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DestroyableBehaviour), "OnFragmentHit")]
		[HarmonyPrefix]
		private static bool Prefix12()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x06000077 RID: 119 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DestroyableBehaviour), "Shot")]
		[HarmonyPrefix]
		private static bool Prefix13()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x06000078 RID: 120 RVA: 0x0000419C File Offset: 0x0000239C
		[HarmonyPatch(typeof(DestroyableBehaviour), "OnDebrisCreated")]
		[HarmonyPrefix]
		private static void Prefix(DestroyableBehaviour __instance, GameObject createdDebris)
		{
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost)
			{
				uint baseId = UniqueObject.BeginScope(13U);
				try
				{
					ModUtils.MakeSyncable(createdDebris);
				}
				finally
				{
					UniqueObject.EndScope();
				}
				UniqueObject uniqueObject;
				if (__instance.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					Packet packet = new Packet(PacketType.DestroyableBreak);
					packet.Write(uniqueObject.ID);
					packet.Write(baseId);
					packet.SendToEveryone(1);
				}
			}
			else
			{
				ModUtils.MakeSyncable(createdDebris);
			}
		}

		// Token: 0x06000079 RID: 121 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(ExplosiveBehaviour), "Use")]
		[HarmonyPrefix]
		private static bool Prefix14()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x0600007A RID: 122 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(ExplosiveBehaviour), "FixedUpdate")]
		[HarmonyPrefix]
		private static bool Prefix15()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x0600007B RID: 123 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(ExplosiveBehaviour), "Shot")]
		[HarmonyPrefix]
		private static bool Prefix16()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x0600007C RID: 124 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(ExplosiveBehaviour), "OnCollisionEnter2D")]
		[HarmonyPrefix]
		private static bool Prefix17()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x0600007D RID: 125 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(ExplosiveBehaviour), "OnFragmentHit")]
		[HarmonyPrefix]
		private static bool Prefix18()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x0600007E RID: 126 RVA: 0x000041E0 File Offset: 0x000023E0
		[HarmonyPatch(typeof(ExplosiveBehaviour), "Start")]
		[HarmonyPrefix]
		private static void Prefix(ExplosiveBehaviour __instance)
		{
			if (__instance.OnExplode == null)
			{
				__instance.OnExplode = new UnityEvent();
			}
			__instance.OnExplode.AddListener(delegate
			{
				UniqueObject uniqueObject;
				if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && __instance.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					Packet packet = new Packet(PacketType.ExplosiveExplode);
					packet.Write(uniqueObject.ID);
					packet.Write(__instance.transform.position);
					packet.SendToEveryone(1);
				}
			});
			if (__instance.OnArm == null)
			{
				__instance.OnArm = new UnityEvent();
			}
			__instance.OnArm.AddListener(delegate
			{
				UniqueObject uniqueObject2;
				if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && __instance.TryGetComponent<UniqueObject>(out uniqueObject2))
				{
					Packet packet2 = new Packet(PacketType.ExplosiveArmed);
					packet2.Write(uniqueObject2.ID);
					packet2.SendToEveryone(1);
				}
			});
		}

		// Token: 0x0600007F RID: 127 RVA: 0x0000426C File Offset: 0x0000246C
		[HarmonyPatch(typeof(AtomBombBehaviour), "Use")]
		[HarmonyPostfix]
		private static void Postfix(AtomBombBehaviour __instance)
		{
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && __instance.TryGetComponent<UniqueObject>(out uniqueObject))
			{
				Packet packet = new Packet(PacketType.BombExplode);
				packet.Write(uniqueObject.ID);
				packet.Write(__instance.transform.position);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x06000080 RID: 128 RVA: 0x000042BC File Offset: 0x000024BC
		[HarmonyPatch(typeof(SeismicChargeBehaviour), "Use")]
		[HarmonyPostfix]
		private static void Postfix(SeismicChargeBehaviour __instance)
		{
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && __instance.TryGetComponent<UniqueObject>(out uniqueObject))
			{
				Packet packet = new Packet(PacketType.BombExplode);
				packet.Write(uniqueObject.ID);
				packet.Write(__instance.transform.position);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x06000081 RID: 129 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(AOEPowerTool), "OnFixedHold")]
		[HarmonyPrefix]
		private static bool Prefix28()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x06000082 RID: 130 RVA: 0x0000430C File Offset: 0x0000250C
		private static void SendCreateDistanceWirePacket(DistanceWireTool distanceWireTool, Vector2 startPos, Vector2 endPos, PhysicalBehaviour from, Rigidbody2D to)
		{
			Packet packet = new Packet(PacketType.CreateDistanceWire);
			UniqueObject uniqueObject = null;
			UniqueObject uniqueObject2 = null;
			bool flag = from != null && from.TryGetComponent<UniqueObject>(out uniqueObject);
			bool flag2 = to != null && to.TryGetComponent<UniqueObject>(out uniqueObject2);
			packet.Write(WireCreator.DistanceWire.GetType(distanceWireTool));
			packet.Write(startPos);
			packet.Write(endPos);
			packet.Write(flag);
			packet.Write(flag2);
			if (flag)
			{
				packet.Write(uniqueObject.ID);
			}
			if (flag2)
			{
				packet.Write(uniqueObject2.ID);
			}
			packet.SendToEveryone(1);
		}

		// Token: 0x06000083 RID: 131 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(EnergyWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(EnergyWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000084 RID: 132 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(BloodWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(BloodWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000085 RID: 133 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(RopeTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(RopeTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000086 RID: 134 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(CableWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(CableWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000087 RID: 135 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(CopperWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(CopperWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000088 RID: 136 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(RigidWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(RigidWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000089 RID: 137 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(WoodStrutTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(WoodStrutTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x0600008A RID: 138 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(HeatPipeTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(HeatPipeTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		[HarmonyPatch(typeof(ChainWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(ChainWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x0600008B RID: 139 RVA: 0x000043A1 File Offset: 0x000025A1
		[HarmonyPatch(typeof(UseWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(UseWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateDistanceWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x0600008C RID: 140 RVA: 0x000043B0 File Offset: 0x000025B0
		private static void SendCreateFixedWirePacket(FixedWireTool fixedWireTool, Vector2 startPos, Vector2 endPos, PhysicalBehaviour from, Rigidbody2D to)
		{
			Packet packet = new Packet(PacketType.CreateFixedWire);
			UniqueObject uniqueObject = null;
			UniqueObject uniqueObject2 = null;
			bool flag = from != null && from.TryGetComponent<UniqueObject>(out uniqueObject);
			bool flag2 = to != null && to.TryGetComponent<UniqueObject>(out uniqueObject2);
			packet.Write(WireCreator.FixedWire.GetType(fixedWireTool));
			packet.Write(startPos);
			packet.Write(endPos);
			packet.Write(flag);
			packet.Write(flag2);
			if (flag)
			{
				packet.Write(uniqueObject.ID);
			}
			if (flag2)
			{
				packet.Write(uniqueObject2.ID);
			}
			packet.SendToEveryone(1);
		}

		// Token: 0x0600008D RID: 141 RVA: 0x00004445 File Offset: 0x00002645
		[HarmonyPatch(typeof(FixedCableTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(FixedCableTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateFixedWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x0600008E RID: 142 RVA: 0x00004445 File Offset: 0x00002645
		[HarmonyPatch(typeof(WoodenBindingTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(WoodenBindingTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateFixedWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x0600008F RID: 143 RVA: 0x00004445 File Offset: 0x00002645
		[HarmonyPatch(typeof(SteelBindingTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(SteelBindingTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateFixedWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000090 RID: 144 RVA: 0x00004454 File Offset: 0x00002654
		private static void SendCreateSpringWirePacket(SpringJointWireTool springJointWireTool, Vector2 startPos, Vector2 endPos, PhysicalBehaviour from, Rigidbody2D to)
		{
			Packet packet = new Packet(PacketType.CreateSpringWire);
			UniqueObject uniqueObject = null;
			UniqueObject uniqueObject2 = null;
			bool flag = from != null && from.TryGetComponent<UniqueObject>(out uniqueObject);
			bool flag2 = to != null && to.TryGetComponent<UniqueObject>(out uniqueObject2);
			packet.Write(WireCreator.SpringWire.GetType(springJointWireTool));
			packet.Write(startPos);
			packet.Write(endPos);
			packet.Write(flag);
			packet.Write(flag2);
			if (flag)
			{
				packet.Write(uniqueObject.ID);
			}
			if (flag2)
			{
				packet.Write(uniqueObject2.ID);
			}
			packet.SendToEveryone(1);
		}

		// Token: 0x06000091 RID: 145 RVA: 0x000044E9 File Offset: 0x000026E9
		[HarmonyPatch(typeof(SpringWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(SpringWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateSpringWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000092 RID: 146 RVA: 0x000044E9 File Offset: 0x000026E9
		[HarmonyPatch(typeof(StrongSpringWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(StrongSpringWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateSpringWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		// Token: 0x06000093 RID: 147 RVA: 0x000044E9 File Offset: 0x000026E9
		[HarmonyPatch(typeof(BandageWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(BandageWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateSpringWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		[HarmonyPatch(typeof(DestructibleSpringWireTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(DestructibleSpringWireTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			Patcher.SendCreateSpringWirePacket(__instance, ___startPos, ___endPos, ___ActiveSingleSelected, ___endBody);
		}

		[HarmonyPatch(typeof(SliderTool), "OnJointCreate")]
		[HarmonyPostfix]
		private static void Postfix(SliderTool __instance, Vector2 ___startPos, Vector2 ___endPos, PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			if (!LobbyManager.LobbyIsExists)
			{
				return;
			}
			Packet packet = new Packet(PacketType.CreateSliderWire);
			UniqueObject uoFrom = null;
			UniqueObject uoTo = null;
			bool hasFrom = ___ActiveSingleSelected != null && ___ActiveSingleSelected.TryGetComponent<UniqueObject>(out uoFrom);
			bool hasTo = ___endBody != null && ___endBody.TryGetComponent<UniqueObject>(out uoTo);
			packet.Write(___startPos);
			packet.Write(___endPos);
			packet.Write(hasFrom);
			packet.Write(hasTo);
			if (hasFrom)
			{
				packet.Write(uoFrom.ID);
			}
			if (hasTo)
			{
				packet.Write(uoTo.ID);
			}
			packet.SendToEveryone(1);
		}

		// Token: 0x06000094 RID: 148 RVA: 0x000044F6 File Offset: 0x000026F6
		[HarmonyPatch(typeof(WireBehaviour), "Awake")]
		[HarmonyPostfix]
		private static void Postfix0(WireBehaviour __instance)
		{
			if (!SyncCore.IsSavingContraption())
			{
				HoverBase.Add(__instance);
			}
		}

		// Token: 0x06000095 RID: 149 RVA: 0x000044F6 File Offset: 0x000026F6
		[HarmonyPatch(typeof(PinBehaviour), "Awake")]
		[HarmonyPostfix]
		private static void Postfix0(PinBehaviour __instance)
		{
			if (!SyncCore.IsSavingContraption())
			{
				HoverBase.Add(__instance);
			}
		}

		// Token: 0x06000096 RID: 150 RVA: 0x000044F6 File Offset: 0x000026F6
		[HarmonyPatch(typeof(LinkDeviceBehaviour), "Awake")]
		[HarmonyPostfix]
		private static void Postfix0(LinkDeviceBehaviour __instance)
		{
			if (!SyncCore.IsSavingContraption())
			{
				HoverBase.Add(__instance);
			}
		}

		// Token: 0x06000097 RID: 151 RVA: 0x000044F6 File Offset: 0x000026F6
		[HarmonyPatch(typeof(SerpentineBeltBehaviour), "Awake")]
		[HarmonyPostfix]
		private static void Postfix0(SerpentineBeltBehaviour __instance)
		{
			if (!SyncCore.IsSavingContraption())
			{
				HoverBase.Add(__instance);
			}
		}

		// Token: 0x06000098 RID: 152 RVA: 0x00004525 File Offset: 0x00002725
		[HarmonyPatch(typeof(Hover), "OnDestroy")]
		[HarmonyPostfix]
		private static void Postfix(Hover __instance)
		{
			HoverBase.Remove(__instance);
		}

		// Token: 0x06000099 RID: 153 RVA: 0x00004530 File Offset: 0x00002730
		[HarmonyPatch(typeof(PinTool), "OnSelect")]
		[HarmonyPostfix]
		private static void Postfix(PinTool __instance)
		{
			if (!LobbyManager.LobbyIsExists)
			{
				return;
			}
			NetworkPhysicalObject firstFound = null;
			NetworkPhysicalObject secondFound = null;
			Collider2D[] array = new Collider2D[8];
			int num = Physics2D.OverlapPointNonAlloc(Global.main.MousePosition, array);
			for (int i = 0; i < num; i++)
			{
				NetworkPhysicalObject networkPhysicalObject;
				if (array[i].TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject) && !Utils.HasComponent<Optout>(networkPhysicalObject.gameObject))
				{
					if (!firstFound || firstFound == networkPhysicalObject)
					{
						firstFound = networkPhysicalObject;
					}
					else
					{
						if (secondFound && !(secondFound == networkPhysicalObject))
						{
							return;
						}
						secondFound = networkPhysicalObject;
					}
				}
			}
			Vector2 vector = GetPinPos(firstFound, secondFound);
			Packet packet = new Packet(PacketType.CreatePin);
			packet.Write(__instance is WoodPinTool);
			packet.Write(vector);
			packet.Write(firstFound);
			packet.Write(secondFound);
			if (firstFound)
			{
				packet.Write(firstFound.UniqueObject.ID);
			}
			if (secondFound)
			{
				packet.Write(secondFound.UniqueObject.ID);
			}
			packet.SendToEveryone(1);
		}

		// Token: 0x0600009A RID: 154 RVA: 0x0000467C File Offset: 0x0000287C
		[HarmonyPatch(typeof(SerpentineBeltTool), "GetEndObject")]
		[HarmonyPostfix]
		private static void Postfix(PhysicalBehaviour ___ActiveSingleSelected, Rigidbody2D ___endBody)
		{
			if (!LobbyManager.LobbyIsExists || ___ActiveSingleSelected == null || ___endBody == null)
			{
				return;
			}
			NetworkPhysicalObject networkPhysicalObject;
			NetworkPhysicalObject networkPhysicalObject2;
			if (___ActiveSingleSelected.TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject) && ___endBody.TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject2))
			{
				Packet packet = new Packet(PacketType.CreateSerpentineBelt);
				packet.Write(networkPhysicalObject.UniqueObject.ID);
				packet.Write(networkPhysicalObject2.UniqueObject.ID);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x0600009B RID: 155 RVA: 0x000046CC File Offset: 0x000028CC
		[HarmonyPatch(typeof(PhaseLinkTool), "OnLinkCreate")]
		[HarmonyPostfix]
		private static void Postfix(PhysicalBehaviour a, PhysicalBehaviour b, Vector2 ___startPos)
		{
			NetworkPhysicalObject networkPhysicalObject;
			NetworkPhysicalObject networkPhysicalObject2;
			if (a && b && a.TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject) && b.TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject2))
			{
				Packet packet = new Packet(PacketType.CreateLink);
				packet.Write(networkPhysicalObject.UniqueObject.ID);
				packet.Write(networkPhysicalObject2.UniqueObject.ID);
				Vector2 vector = networkPhysicalObject.transform.InverseTransformPoint(___startPos);
				Vector2 vector2 = b.transform.InverseTransformPoint(WireSnapController.GetTransformedWorldEndPoint(Global.main.MousePosition, ___startPos));
				packet.Write(vector);
				packet.Write(vector2);
				packet.SendToEveryone(1);
			}
		}

		[HarmonyPatch(typeof(Utils.Activations), "SendOnce")]
		[HarmonyPrefix]
		private static void PrefixSendOnce(ActivationPropagation a, IUseEmitter target)
		{
			if (!LobbyManager.LobbyIsExists || ActivationSync.IsApplyingRemote)
			{
				return;
			}
			GameObject go = (target as Component)?.gameObject ?? a.Target;
			ActivationSync.EmitOnce(go, a.Channel);
		}

		[HarmonyPatch(typeof(Utils.Activations), "SendContinuous")]
		[HarmonyPrefix]
		private static void PrefixSendContinuous(ActivationPropagation a, IUseEmitter target)
		{
			if (!LobbyManager.LobbyIsExists || ActivationSync.IsApplyingRemote)
			{
				return;
			}
			GameObject go = (target as Component)?.gameObject ?? a.Target;
			ActivationSync.EmitContinuous(go, a.Channel);
		}

		[HarmonyPatch(typeof(PhysicalBehaviour), "ForceSendUse")]
		[HarmonyPrefix]
		private static void PrefixForceSendUse(PhysicalBehaviour __instance)
		{
			if (!LobbyManager.LobbyIsExists || ActivationSync.IsApplyingRemote || __instance == null)
			{
				return;
			}
			ActivationSync.EmitOnce(__instance.gameObject, 0);
		}

		// Token: 0x0600009C RID: 156 RVA: 0x00004788 File Offset: 0x00002988
		[HarmonyPatch(typeof(ContextMenuBehaviour), "ActivateAction")]
		[HarmonyPrefix]
		private static void Prefix()
		{
			if (LobbyManager.LobbyIsExists && !ActivationSync.IsApplyingRemote)
			{
				foreach (PhysicalBehaviour physicalBehaviour in SelectionController.Main.SelectedObjects)
				{
					if (physicalBehaviour != null)
					{
						ActivationSync.EmitOnce(physicalBehaviour.gameObject, 0);
					}
				}
			}
		}

		[HarmonyPatch(typeof(ContextMenuBehaviour), "FreezeAction")]
		[HarmonyPrefix]
		private static void PrefixFreezeAction(ContextMenuBehaviour __instance, ref bool __state)
		{
			__state = !__instance.isFrozen;
		}

		[HarmonyPatch(typeof(ContextMenuBehaviour), "FreezeAction")]
		[HarmonyPostfix]
		private static void PostfixFreezeAction(bool __state)
		{
			if (!LobbyManager.LobbyIsExists || FreezeSync.IsApplyingRemote)
			{
				return;
			}
			foreach (PhysicalBehaviour pb in SelectionController.Main.SelectedObjects)
			{
				if (pb != null)
				{
					FreezeSync.EmitFreeze(pb.gameObject, __state);
				}
			}
		}

		// Token: 0x0600009D RID: 157 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(LimbBehaviour), "Damage")]
		[HarmonyPrefix]
		private static bool Prefix29()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x0600009E RID: 158 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(LimbBehaviour), "Shot")]
		[HarmonyPrefix]
		private static bool Prefix7()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x0600009F RID: 159 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(LimbBehaviour), "ExitShot")]
		[HarmonyPrefix]
		private static bool Prefix6()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000A0 RID: 160 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(CirculationBehaviour), "Shot")]
		[HarmonyPrefix]
		private static bool Prefix8()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000A1 RID: 161 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(CirculationBehaviour), "ExitShot")]
		[HarmonyPrefix]
		private static bool Prefix9()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000A2 RID: 162 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(SkinMaterialHandler), "AddDamagePoint")]
		[HarmonyPrefix]
		private static bool Prefix0()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost || PPGT.PacketSystem.Handlers.SkinDamageHandler.ApplyingRemoteSkinDamage;
		}

		// Token: 0x060000A3 RID: 163 RVA: 0x0000480C File Offset: 0x00002A0C
		[HarmonyPatch(typeof(SkinMaterialHandler), "AddDamagePoint")]
		[HarmonyPostfix]
		private static void Postfix(SkinMaterialHandler __instance, DamageType type, Vector2 globalPosition, float intensity)
		{
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && __instance.TryGetComponent<UniqueObject>(out uniqueObject))
			{
				Packet packet = new Packet(PacketType.SkinDamage);
				Vector2 vector = __instance.transform.InverseTransformPoint(globalPosition);
				packet.Write(uniqueObject.ID);
				packet.Write((ushort)type);
				packet.Write(vector);
				packet.Write(intensity);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000A4 RID: 164 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(CirculationBehaviour), "CreateBleedingParticle")]
		[HarmonyPrefix]
		private static bool Prefix1()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000A5 RID: 165 RVA: 0x00004878 File Offset: 0x00002A78
		[HarmonyPatch(typeof(CirculationBehaviour), "CreateBleedingParticle")]
		[HarmonyPostfix]
		private static void Postfix(CirculationBehaviour __instance, Vector2 worldPosition, Vector2 direction)
		{
			LimbSync limbSync;
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && __instance.TryGetComponent<LimbSync>(out limbSync))
			{
				Packet packet = new Packet(PacketType.BleedingParticle);
				Vector2 vector = __instance.Limb.PhysicalBehaviour.spriteRenderer.bounds.ClosestPoint(worldPosition);
				packet.Write(limbSync.UniqueObject.ID);
				packet.Write(vector);
				packet.Write(direction);
				packet.SendToEveryone(0, 1);
			}
		}

		// Token: 0x060000A6 RID: 166 RVA: 0x000048F4 File Offset: 0x00002AF4
		[HarmonyPatch(typeof(ObjectStateConverter), "Convert", new Type[]
		{
			typeof(IEnumerable<ObjectState>),
			typeof(Vector3),
			typeof(bool)
		})]
		[HarmonyPrefix]
		private static void PrefixConvert(ref bool __state)
		{
			__state = LobbyManager.LobbyIsExists && !ContraptionChunkBuilder.IsSpawningRemoteContraption && !SyncCore.IsSavingContraption();
			if (__state)
			{
				WaitLoadingScreen.Show(false);
				new Packet(PacketType.SpawnContraption).SendToEveryone(0);
				ContraptionChunkBuilder.PendingOutgoingBaseId = UniqueObject.BeginPlayerScope();
			}
		}

		// Token: 0x060000A7 RID: 167 RVA: 0x0000494C File Offset: 0x00002B4C
		[HarmonyPatch(typeof(ObjectStateConverter), "Convert", new Type[]
		{
			typeof(IEnumerable<ObjectState>),
			typeof(Vector3),
			typeof(bool)
		})]
		[HarmonyPostfix]
		private static void PostfixConvert(IEnumerable<ObjectState> objectStates, Vector3 newOrigin, bool flipped, GameObject[] __result, bool __state)
		{
			if (__state)
			{
				try
				{
					if (__result != null)
					{
						for (int i = 0; i < __result.Length; i++)
						{
							if (__result[i] != null)
							{
								SyncCore.EnsureSyncable(__result[i]);
							}
						}
					}
				}
				finally
				{
					UniqueObject.EndScope();
				}
				try
				{
					ContraptionChunkBuilder.SendContraption(objectStates, newOrigin, flipped, ContraptionChunkBuilder.PendingOutgoingBaseId);
				}
				catch (Exception ex)
				{
					ModUtils.Log("SendContraption failed: {0}", ex);
					CoroutineHost.NextFrameCoroutine(new Action(WaitLoadingScreen.Hide));
				}
			}
		}

		// Token: 0x060000A8 RID: 168 RVA: 0x0000498C File Offset: 0x00002B8C
		[HarmonyPatch(typeof(GripBehaviour), "Attach")]
		[HarmonyPostfix]
		private static void Postfix(GripBehaviour __instance, PhysicalBehaviour phys, Vector2 otherLocalHoldingPosition)
		{
			UniqueObject uniqueObject;
			UniqueObject uniqueObject2;
			if (LobbyManager.LobbyIsExists && __instance.TryGetComponent<UniqueObject>(out uniqueObject) && phys.TryGetComponent<UniqueObject>(out uniqueObject2) && !SyncCore.IsSavingContraption())
			{
				Packet packet = new Packet(PacketType.ObjectGripAttach);
				packet.Write(uniqueObject.ID);
				packet.Write(uniqueObject2.ID);
				packet.Write(otherLocalHoldingPosition);
				packet.Write(phys.transform.position);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000A9 RID: 169 RVA: 0x00004A20 File Offset: 0x00002C20
		[HarmonyPatch(typeof(GripBehaviour), "DropObject")]
		[HarmonyPostfix]
		private static void Postfix(GripBehaviour __instance)
		{
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && __instance.TryGetComponent<UniqueObject>(out uniqueObject) && !SyncCore.IsSavingContraption())
			{
				Packet packet = new Packet(PacketType.ObjectGripDrop);
				packet.Write(uniqueObject.ID);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000AA RID: 170 RVA: 0x00004A80 File Offset: 0x00002C80
		[HarmonyPatch(typeof(DialogBox), "Start")]
		[HarmonyPostfix]
		private static void Postfix(DialogBox __instance)
		{
			if (LobbyManager.LobbyIsExists)
			{
				TextMeshProUGUI[] componentsInChildren = __instance.GetComponentsInChildren<TextMeshProUGUI>();
				int i = 0;
				while (i < componentsInChildren.Length)
				{
					TextMeshProUGUI textMeshProUGUI = componentsInChildren[i];
					if (textMeshProUGUI.text == "Apply")
					{
						Button button;
						if (!textMeshProUGUI.transform.parent.TryGetComponent<Button>(out button))
						{
							break;
						}
						if (__instance.Title == "Angle in degrees")
						{
							if (!LobbyManager.IsHost)
							{
								button.onClick.AddListener(delegate
								{
									foreach (PhysicalBehaviour physicalBehaviour in Patcher.LastSelectedObjects)
									{
										UniqueObject uniqueObject;
										if (physicalBehaviour && physicalBehaviour.TryGetComponent<UniqueObject>(out uniqueObject))
										{
											Packet packet = new Packet(PacketType.ObjectRotation);
											packet.Write(uniqueObject.ID);
											packet.Write(physicalBehaviour.transform.eulerAngles.z);
											packet.SendToHost(1);
										}
									}
								});
								return;
							}
							break;
						}
						else
						{
							if (!(__instance.Title == "Selection target temperature"))
							{
								button.onClick.AddListener(delegate
								{
									foreach (PhysicalBehaviour physicalBehaviour2 in Patcher.LastSelectedObjects)
									{
										UniqueObject uniqueObject2;
										if (physicalBehaviour2 && physicalBehaviour2.TryGetComponent<UniqueObject>(out uniqueObject2))
										{
											ObjectFieldsData objectFieldsData = ModUtils.Convert(physicalBehaviour2.gameObject);
											byte[] array = Patcher.Serializer.Serialize<ObjectFieldsData>(objectFieldsData);
											Packet packet2 = new Packet(PacketType.ObjectFields);
											packet2.Write(uniqueObject2.ID);
											packet2.Write(array.Length);
											packet2.Write(array);
											packet2.SendToEveryone(1);
										}
									}
								});
								return;
							}
							if (!LobbyManager.IsHost)
							{
								button.onClick.AddListener(delegate
								{
									foreach (PhysicalBehaviour physicalBehaviour3 in Patcher.LastSelectedObjects)
									{
										NetworkPhysicalObject networkPhysicalObject;
										if (physicalBehaviour3 && physicalBehaviour3.TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject))
										{
											Packet packet3 = new Packet(PacketType.ObjectTemperature);
											packet3.Write(networkPhysicalObject.UniqueObject.ID);
											packet3.Write(networkPhysicalObject.PhysicalBehaviour.Temperature);
											packet3.SendToHost(1);
										}
									}
								});
								return;
							}
							break;
						}
					}
					else
					{
						i++;
					}
				}
			}
		}

		// Token: 0x060000AB RID: 171 RVA: 0x00004B98 File Offset: 0x00002D98
		[HarmonyPatch(typeof(ColorpickerDialogBehaviour), "Apply")]
		[HarmonyPostfix]
		private static void Postfix2()
		{
			if (LobbyManager.LobbyIsExists)
			{
				foreach (PhysicalBehaviour physicalBehaviour in Patcher.LastSelectedObjects)
				{
					UniqueObject uniqueObject;
					if (physicalBehaviour && physicalBehaviour.TryGetComponent<UniqueObject>(out uniqueObject))
					{
						ObjectFieldsData objectFieldsData = ModUtils.Convert(physicalBehaviour.gameObject);
						byte[] array = Patcher.Serializer.Serialize<ObjectFieldsData>(objectFieldsData);
						Packet packet = new Packet(PacketType.ObjectFields);
						packet.Write(uniqueObject.ID);
						packet.Write(array.Length);
						packet.Write(array);
						packet.SendToEveryone(1);
					}
				}
			}
		}

		// Token: 0x060000AC RID: 172 RVA: 0x00004C44 File Offset: 0x00002E44
		[HarmonyPatch(typeof(ContextMenuBehaviour), "Show")]
		[HarmonyPrefix]
		private static void Prefix5()
		{
			if (LobbyManager.LobbyIsExists)
			{
				Patcher.LastSelectedObjects = new List<PhysicalBehaviour>(SelectionController.Main.SelectedObjects);
			}
		}

		// Token: 0x060000AD RID: 173 RVA: 0x00004C64 File Offset: 0x00002E64
		[HarmonyPatch(typeof(ContextMenuBehaviour), "CreateDynamicButtons")]
		[HarmonyPostfix]
		private static void Postfix3()
		{
			if (LobbyManager.LobbyIsExists)
			{
				foreach (GameObject gameObject in (typeof(ContextMenuBehaviour).GetField("dynamicButtons", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(UnityEngine.Object.FindObjectOfType<ContextMenuBehaviour>(true)) as List<GameObject>))
				{
					TextMeshProUGUI componentInChildren = gameObject.GetComponentInChildren<TextMeshProUGUI>();
					Button button;
					if (gameObject.TryGetComponent<Button>(out button) && componentInChildren && !Patcher.IgnoredContextNames.Contains(componentInChildren.text))
					{
						button.onClick.AddListener(delegate
						{
							foreach (PhysicalBehaviour physicalBehaviour in Patcher.LastSelectedObjects)
							{
								UniqueObject uniqueObject;
								if (physicalBehaviour && physicalBehaviour.TryGetComponent<UniqueObject>(out uniqueObject))
								{
									ObjectFieldsData objectFieldsData = ModUtils.Convert(physicalBehaviour.gameObject);
									byte[] array = Patcher.Serializer.Serialize<ObjectFieldsData>(objectFieldsData);
									Packet packet = new Packet(PacketType.ObjectFields);
									packet.Write(uniqueObject.ID);
									packet.Write(array.Length);
									packet.Write(array);
									packet.SendToEveryone(1);
								}
							}
						});
					}
				}
			}
		}

		// Token: 0x060000AE RID: 174 RVA: 0x00004D30 File Offset: 0x00002F30
		[HarmonyPatch(typeof(MapLoaderBehaviour), "InstantiateMap")]
		[HarmonyPostfix]
		private static void Postfix4()
		{
			if (LobbyManager.LobbyIsExists)
			{
				Global.main.StartCoroutine(Utils.NextFrameCoroutine(delegate
				{
					SyncCore.ResetSceneState();
					PhysicalBehaviour[] array = UnityEngine.Object.FindObjectsOfType<PhysicalBehaviour>();
					Array.Sort(array, (a, b) => string.CompareOrdinal(GetTransformPathKey(a.transform), GetTransformPathKey(b.transform)));
					for (int i = 0; i < array.Length; i++)
					{
						SyncCore.EnsureSyncable(array[i].gameObject);
					}
				}));
			}
		}

		private static string GetTransformPathKey(Transform t)
		{
			string path = t.GetSiblingIndex().ToString("D5");
			Transform cur = t.parent;
			while (cur != null)
			{
				path = cur.GetSiblingIndex().ToString("D5") + "/" + path;
				cur = cur.parent;
			}
			return path;
		}

		// Token: 0x060000AF RID: 175 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DamagableMachineryBehaviour), "Shot")]
		[HarmonyPrefix]
		private static bool Prefix19()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000B0 RID: 176 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DamagableMachineryBehaviour), "Stabbed")]
		[HarmonyPrefix]
		private static bool Prefix20()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000B1 RID: 177 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DamagableMachineryBehaviour), "OnFragmentHit")]
		[HarmonyPrefix]
		private static bool Prefix21()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000B2 RID: 178 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DamagableMachineryBehaviour), "Break")]
		[HarmonyPrefix]
		private static bool Prefix22()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		private static uint s_LastEmpFrame;
		private static readonly System.Collections.Generic.HashSet<uint> s_EmpFrameIds = new System.Collections.Generic.HashSet<uint>();

		[HarmonyPatch(typeof(DamagableMachineryBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(JavelinMissileBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(CarBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(LaserTurretBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(SentryTurretBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(StickyGrenadeBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(TelevisionBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(BatteryAttachmentBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(CathodeLightBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(BulbBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(GlowtubeBehaviour), "OnEMPHit")]
		[HarmonyPatch(typeof(LimbBehaviour), "OnEMPHit")]
		[HarmonyPrefix]
		private static bool PrefixEmpHit(Component __instance)
		{
			if (!LobbyManager.LobbyIsExists)
			{
				return true;
			}
			if (PPGT.PacketSystem.Handlers.ObjectEmpHitHandler.ApplyingRemoteEmp)
			{
				return true;
			}
			if (!LobbyManager.IsHost)
			{
				return false;
			}
			if (__instance != null)
			{
				UniqueObject uo = __instance.GetComponent<UniqueObject>() ?? __instance.GetComponentInParent<UniqueObject>();
				if (uo != null)
				{
					uint frame = (uint)Time.frameCount;
					if (s_LastEmpFrame != frame)
					{
						s_LastEmpFrame = frame;
						s_EmpFrameIds.Clear();
					}
					if (s_EmpFrameIds.Add(uo.ID))
					{
						Packet packet = new Packet(PacketType.ObjectEmpHit);
						packet.Write(uo.ID);
						packet.SendToEveryone(1);
					}
				}
			}
			return true;
		}

		// Token: 0x060000B4 RID: 180 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(DamagableMachineryBehaviour), "FixedUpdate")]
		[HarmonyPrefix]
		private static bool Prefix24()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000B5 RID: 181 RVA: 0x00004D68 File Offset: 0x00002F68
		[HarmonyPatch(typeof(DamagableMachineryBehaviour), "SetAsBroken")]
		[HarmonyPrefix]
		private static void Prefix(DamagableMachineryBehaviour __instance)
		{
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && __instance.TryGetComponent<UniqueObject>(out uniqueObject))
			{
				Packet packet = new Packet(PacketType.MachineryDestroy);
				packet.Write(uniqueObject.ID);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000B6 RID: 182 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(PhysicalBehaviour), "HandleStabbing")]
		[HarmonyPrefix]
		private static bool Prefix25()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000B7 RID: 183 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(PhysicalBehaviour), "DoStab")]
		[HarmonyPrefix]
		private static bool Prefix26()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000B8 RID: 184 RVA: 0x0000418A File Offset: 0x0000238A
		[HarmonyPatch(typeof(PhysicalBehaviour), "HandleStabRelease")]
		[HarmonyPrefix]
		private static bool Prefix27()
		{
			return !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
		}

		// Token: 0x060000B9 RID: 185 RVA: 0x00004DA8 File Offset: 0x00002FA8
		[HarmonyPatch(typeof(PhysicalBehaviour), "DoStab")]
		[HarmonyPrefix]
		private static void Prefix(PhysicalBehaviour __instance, PhysicalBehaviour other, SharpAxis incomingSharpAxis, PhysicalBehaviour.Penetration penetration)
		{
			UniqueObject uniqueObject;
			UniqueObject uniqueObject2;
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && __instance.TryGetComponent<UniqueObject>(out uniqueObject) && other.TryGetComponent<UniqueObject>(out uniqueObject2))
			{
				Packet packet = new Packet(PacketType.Stabbed);
				packet.Write(uniqueObject.ID);
				packet.Write(uniqueObject2.ID);
				packet.Write(incomingSharpAxis.Axis);
				packet.Write(incomingSharpAxis.LowerLimit);
				packet.Write(incomingSharpAxis.UpperLimit);
				packet.Write(incomingSharpAxis.LooseUpperLimit);
				packet.Write(incomingSharpAxis.LooseLowerLimit);
				packet.Write(penetration.CurrentConnectedAnchor);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000BA RID: 186 RVA: 0x00004E4C File Offset: 0x0000304C
		[HarmonyPatch(typeof(PhysicalBehaviour), "DestroyStabJoint")]
		[HarmonyPrefix]
		private static void Prefix(PhysicalBehaviour __instance, PhysicalBehaviour.Penetration penetration)
		{
			UniqueObject uniqueObject;
			if (LobbyManager.LobbyIsExists && LobbyManager.IsHost && __instance.TryGetComponent<UniqueObject>(out uniqueObject) && __instance.penetrations.Contains(penetration))
			{
				Packet packet = new Packet(PacketType.UnStabbed);
				packet.Write(uniqueObject.ID);
				packet.Write(__instance.penetrations.IndexOf(penetration));
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000BB RID: 187 RVA: 0x00004EAC File Offset: 0x000030AC
		[HarmonyPatch(typeof(DragTool), "OnHold")]
		[HarmonyPostfix]
		private static void Postfix5()
		{
			if (!Global.main.UILock && InputSystem.Up("activateDirect"))
			{
				ActivationSync.StopAllContinuous();
			}
		}

		// Token: 0x060000BC RID: 188 RVA: 0x00004FC0 File Offset: 0x000031C0
		[HarmonyPatch(typeof(DragTool), "OnDeselect")]
		[HarmonyPostfix]
		private static void Postfix6()
		{
			if (LobbyManager.LobbyIsExists && !LobbyManager.IsHost)
			{
				DraggingSync.EndGlobalDrag();
			}
			ActivationSync.StopAllContinuous();
		}

		[HarmonyPatch(typeof(CatalogBehaviour), "Update")]
		[HarmonyPrefix]
		private static bool Prefix30()
		{
			return !LobbyManager.LobbyIsExists || !WaitLoadingScreen.Active;
		}

		// Token: 0x060000C0 RID: 192 RVA: 0x00005147 File Offset: 0x00003347
		[HarmonyPatch(typeof(Global), "SetPausedMenu")]
		[HarmonyPrefix]
		private static bool Prefix31(bool value)
		{
			return !value || !LobbyManager.LobbyIsExists || !WaitLoadingScreen.Active;
		}

		// Token: 0x060000C1 RID: 193 RVA: 0x00005134 File Offset: 0x00003334
		[HarmonyPatch(typeof(Global), "TogglePaused")]
		[HarmonyPrefix]
		private static bool Prefix31()
		{
			return !LobbyManager.LobbyIsExists || !WaitLoadingScreen.Active;
		}

		// Token: 0x060000C2 RID: 194 RVA: 0x00005134 File Offset: 0x00003334
		[HarmonyPatch(typeof(Global), "ToggleSlowmotion")]
		[HarmonyPrefix]
		private static bool Prefix32()
		{
			return !LobbyManager.LobbyIsExists || !WaitLoadingScreen.Active;
		}

		// Token: 0x060000C3 RID: 195 RVA: 0x0000515F File Offset: 0x0000335F
		[HarmonyPatch(typeof(ToolControllerBehaviour), "HandleToolSelectionInput")]
		[HarmonyPrefix]
		private static bool Prefix33()
		{
			return !LobbyManager.LobbyIsExists || (!PPGT.UI.DialogBox.IsAnyOpen && !ChatUI.IsTyping);
		}

		// Token: 0x060000C4 RID: 196 RVA: 0x0000515F File Offset: 0x0000335F
		[HarmonyPatch(typeof(ToolControllerBehaviour), "Update")]
		[HarmonyPrefix]
		private static bool Prefix34()
		{
			return !LobbyManager.LobbyIsExists || (!PPGT.UI.DialogBox.IsAnyOpen && !ChatUI.IsTyping);
		}

		// Token: 0x060000C5 RID: 197 RVA: 0x0000515F File Offset: 0x0000335F
		[HarmonyPatch(typeof(CatalogBehaviour), "Update")]
		[HarmonyPrefix]
		private static bool Prefix35()
		{
			return !LobbyManager.LobbyIsExists || (!PPGT.UI.DialogBox.IsAnyOpen && !ChatUI.IsTyping);
		}

		[HarmonyPatch(typeof(Global), "get_ActiveUiBlock")]
		[HarmonyPostfix]
		private static void PostfixActiveUiBlock(ref bool __result)
		{
			if (ChatUI.IsTyping)
			{
				__result = true;
			}
		}

		[HarmonyPatch(typeof(CatalogBehaviour), "Populate")]
		[HarmonyPostfix]
		[HarmonyPriority(Priority.Last)]
		private static void PostfixCatalogPopulate(CatalogBehaviour __instance)
		{
			Entrypoint.DumpCatalogFromInstance(__instance);
		}

		// Token: 0x060000C6 RID: 198 RVA: 0x00005174 File Offset: 0x00003374
		[HarmonyPatch(typeof(UserPreferenceManager), "Save")]
		[HarmonyPrefix]
		private static bool Prefix36()
		{
			if (!LobbyManager.LobbyIsExists)
			{
				return true;
			}
			if (LobbyManager.IsHost)
			{
				GameSettings.SendPacket();
				return true;
			}
			Preferences current = UserPreferenceManager.Current;
			current.CollisionQuality = (CollisionQuality)GameSettings.LocalSettings.CollisionQuality;
			current.PhysicsIterations = GameSettings.LocalSettings.PhysicsIterations;
			current.StopAnimationOnDamage = GameSettings.LocalSettings.StopAnimationOnDamage;
			current.DropOnDeath = GameSettings.LocalSettings.DropOnDeath;
			current.SlowMotionSpeed = GameSettings.LocalSettings.SlowMotionSpeed;
			current.AmbientTemperatureTransfer = GameSettings.LocalSettings.AmbientTemperatureTransfer;
			current.ProceduralFragments = GameSettings.LocalSettings.ProceduralFragments;
			current.FragilityMultiplier = GameSettings.LocalSettings.FragilityMultiplier;
			current.LimbCrushing = GameSettings.LocalSettings.LimbCrushing;
			current.BrainDamage = GameSettings.LocalSettings.BrainDamage;
			current.AutoHealWounds = GameSettings.LocalSettings.AutoHealWounds;
			current.DismembermentLooseTissue = GameSettings.LocalSettings.DismembermentLooseTissue;
			current.CrushForceMultiplier = GameSettings.LocalSettings.CrushForceMultiplier;
			if ((int)UserPreferenceManager.Current.WindowMode == 0)
			{
				UserPreferenceManager.Current.Resolution = new Vector2Int?(new Vector2Int(Screen.width, Screen.height));
			}
			string text = JsonConvert.SerializeObject(UserPreferenceManager.Current, new JsonSerializerSettings
			{
				Formatting = Formatting.Indented,
				MissingMemberHandling = MissingMemberHandling.Ignore
			});
			try
			{
				File.WriteAllText("config.json", text);
			}
			catch (Exception ex)
			{
				Debug.LogError("Failed to save preferences file: " + ex.Message);
			}
			return false;
		}

		// Token: 0x060000C7 RID: 199 RVA: 0x000052F0 File Offset: 0x000034F0
		[HarmonyPatch(typeof(SettingsTabsController), "SetCategory")]
		[HarmonyPostfix]
		private static void Postfix8()
		{
			if (LobbyManager.LobbyIsExists && !LobbyManager.IsHost)
			{
				GameSettings.DeactivateSettingTemplates();
			}
		}

		// Token: 0x060000C8 RID: 200 RVA: 0x00005305 File Offset: 0x00003505
		[HarmonyPatch(typeof(SettingsTabsController), "SetCategory")]
		[HarmonyPrefix]
		private static void Prefix(SettingCategory cat)
		{
			Patcher.ActiveSettingCategory = cat;
		}

		private static int _remoteJointSnapDepth;

		internal static bool IsApplyingRemoteJointSnap => _remoteJointSnapDepth > 0;

		internal static IDisposable BeginRemoteJointSnapScope()
		{
			_remoteJointSnapDepth++;
			return new RemoteJointSnapScope();
		}

		private sealed class RemoteJointSnapScope : IDisposable
		{
			private bool _disposed;
			public void Dispose()
			{
				if (!_disposed)
				{
					_disposed = true;
					if (_remoteJointSnapDepth > 0) _remoteJointSnapDepth--;
				}
			}
		}

		[HarmonyPatch(typeof(GoreStringBehaviour), "DestroyJoint")]
		[HarmonyPostfix]
		private static void PostfixGoreDestroyJoint(GoreStringBehaviour __instance)
		{
			if (!LobbyManager.LobbyIsExists || !LobbyManager.IsHost || IsApplyingRemoteJointSnap || __instance == null)
			{
				return;
			}
			UniqueObject uo = __instance.GetComponent<UniqueObject>() ?? __instance.GetComponentInParent<UniqueObject>();
			if (uo != null)
			{
				Packet packet = new Packet(PacketType.JointSnap);
				packet.Write((byte)0);
				packet.Write(uo.ID);
				packet.Write(0U);
				packet.SendToEveryone(1);
			}
		}

		[HarmonyPatch(typeof(WireBehaviour), "JointBroken")]
		[HarmonyPostfix]
		private static void PostfixWireJointBroken(WireBehaviour __instance)
		{
			if (!LobbyManager.LobbyIsExists || !LobbyManager.IsHost || IsApplyingRemoteJointSnap || __instance == null)
			{
				return;
			}
			UniqueObject uoA = __instance.GetComponent<UniqueObject>() ?? __instance.GetComponentInParent<UniqueObject>();
			if (uoA != null)
			{
				UniqueObject uoB = __instance.otherPhysicalBehaviour != null
					? (__instance.otherPhysicalBehaviour.GetComponent<UniqueObject>() ?? __instance.otherPhysicalBehaviour.GetComponentInParent<UniqueObject>())
					: null;
				Packet packet = new Packet(PacketType.JointSnap);
				packet.Write((byte)1);
				packet.Write(uoA.ID);
				packet.Write(uoB != null ? uoB.ID : 0U);
				packet.SendToEveryone(1);
			}
		}

		private static int _remoteFirearmDepth;

		internal static bool IsApplyingRemoteFirearmShoot => _remoteFirearmDepth > 0;

		internal static IDisposable BeginRemoteFirearmScope()
		{
			_remoteFirearmDepth++;
			return new RemoteFirearmScope();
		}

		private sealed class RemoteFirearmScope : IDisposable
		{
			private bool _disposed;
			public void Dispose()
			{
				if (!_disposed)
				{
					_disposed = true;
					if (_remoteFirearmDepth > 0) _remoteFirearmDepth--;
				}
			}
		}

		[HarmonyPatch(typeof(FirearmBehaviour), "Shoot")]
		[HarmonyPrefix]
		private static bool PrefixFirearmShoot(FirearmBehaviour __instance)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemoteFirearmShoot || __instance == null)
			{
				return true;
			}
			NetworkPhysicalObject npo = __instance.GetComponent<NetworkPhysicalObject>() ?? __instance.GetComponentInParent<NetworkPhysicalObject>();
			if (npo == null || npo.UniqueObject == null)
			{
				return true;
			}
			if (npo.IsMine)
			{
				Packet packet = new Packet(PacketType.FirearmShoot);
				packet.Write(npo.UniqueObject.ID);
				packet.SendToEveryone(1);
				return true;
			}
			return false;
		}

		private static int _remoteFireDepth;

		internal static bool IsApplyingRemoteFire => _remoteFireDepth > 0;

		internal static IDisposable BeginRemoteFireScope()
		{
			_remoteFireDepth++;
			return new RemoteFireScope();
		}

		private sealed class RemoteFireScope : IDisposable
		{
			private bool _disposed;
			public void Dispose()
			{
				if (!_disposed)
				{
					_disposed = true;
					if (_remoteFireDepth > 0) _remoteFireDepth--;
				}
			}
		}

		// Token: 0x060000C9 RID: 201 RVA: 0x00005310 File Offset: 0x00003510
		[HarmonyPatch(typeof(PhysicalBehaviour), "Ignite", new Type[] { typeof(bool) })]
		[HarmonyPrefix]
		private static bool Prefix(PhysicalBehaviour __instance, bool ignoreFlammability)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemoteFire)
			{
				return true;
			}
			if (LobbyManager.IsHost)
			{
				UniqueObject uniqueObject;
				if (__instance.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					Packet packet = new Packet(PacketType.ObjectIgnite);
					packet.Write(uniqueObject.ID);
					packet.Write(ignoreFlammability);
					packet.SendToEveryone(0);
				}
				return true;
			}
			return false;
		}

		// Token: 0x060000CA RID: 202 RVA: 0x00005364 File Offset: 0x00003564
		[HarmonyPatch(typeof(PhysicalBehaviour), "Ignite", new Type[]
		{
			typeof(bool),
			typeof(Vector2)
		})]
		[HarmonyPrefix]
		private static bool Prefix(PhysicalBehaviour __instance, bool ignoreFlammability, Vector2 position)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemoteFire)
			{
				return true;
			}
			if (LobbyManager.IsHost)
			{
				UniqueObject uniqueObject;
				if (__instance.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					Packet packet = new Packet(PacketType.ObjectIgniteAt);
					packet.Write(uniqueObject.ID);
					packet.Write(ignoreFlammability);
					packet.Write(position);
					packet.SendToEveryone(0);
				}
				return true;
			}
			return false;
		}

		[HarmonyPatch(typeof(PhysicalBehaviour), "Ignite", new Type[] { typeof(Vector2) })]
		[HarmonyPrefix]
		private static bool PrefixIgniteAtPos(PhysicalBehaviour __instance, Vector2 position)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemoteFire)
			{
				return true;
			}
			if (LobbyManager.IsHost)
			{
				UniqueObject uniqueObject;
				if (__instance.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					Packet packet = new Packet(PacketType.ObjectIgniteAt);
					packet.Write(uniqueObject.ID);
					packet.Write(false);
					packet.Write(position);
					packet.SendToEveryone(0);
				}
				return true;
			}
			return false;
		}

		[HarmonyPatch(typeof(PhysicalBehaviour), "Extinguish")]
		[HarmonyPrefix]
		private static bool PrefixExtinguish(PhysicalBehaviour __instance)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemoteFire)
			{
				return true;
			}
			if (LobbyManager.IsHost)
			{
				UniqueObject uniqueObject;
				if (__instance.TryGetComponent<UniqueObject>(out uniqueObject))
				{
					Packet packet = new Packet(PacketType.ObjectExtinguish);
					packet.Write(uniqueObject.ID);
					packet.SendToEveryone(0);
				}
				return true;
			}
			return false;
		}

		// Token: 0x060000CB RID: 203 RVA: 0x000053BC File Offset: 0x000035BC
		[HarmonyPatch(typeof(ContextMenuBehaviour), "IgniteAction")]
		[HarmonyPrefix]
		private static bool Prefix(ContextMenuBehaviour __instance)
		{
			if (LobbyManager.LobbyIsExists && !LobbyManager.IsHost && __instance.isOpen && __instance.HasObject)
			{
				bool flag = !__instance.isOnFire;
				foreach (PhysicalBehaviour physicalBehaviour in SelectionController.Main.SelectedObjects)
				{
					UniqueObject uniqueObject;
					if (physicalBehaviour && physicalBehaviour.Properties.Flammability > 1E-45f && physicalBehaviour.TryGetComponent<UniqueObject>(out uniqueObject))
					{
						if (flag)
						{
							Packet packet = new Packet(PacketType.ObjectIgniteAction);
							packet.Write(true);
							packet.Write(uniqueObject.ID);
							packet.Write(Global.main.MousePosition);
							packet.SendToHost(0);
						}
						else
						{
							Packet packet2 = new Packet(PacketType.ObjectIgniteAction);
							packet2.Write(false);
							packet2.Write(uniqueObject.ID);
							packet2.SendToHost(0);
						}
					}
				}
				__instance.Hide();
				return false;
			}
			return true;
		}

		// Token: 0x060000CC RID: 204 RVA: 0x000054C8 File Offset: 0x000036C8
		[HarmonyPatch(typeof(Global), "AddAudioSource")]
		[HarmonyPrefix]
		private static void Prefix0(AudioSource a)
		{
			if (LobbyManager.LobbyIsExists)
			{
				TimeSync.AddAudioSource(a);
			}
		}

		// Token: 0x060000CD RID: 205 RVA: 0x000054D7 File Offset: 0x000036D7
		[HarmonyPatch(typeof(Global), "RemoveAudioSource")]
		[HarmonyPrefix]
		private static void Prefix1(AudioSource audioSource)
		{
			if (LobbyManager.LobbyIsExists)
			{
				TimeSync.RemoveAudioSource(audioSource);
			}
		}

		// Token: 0x060000CE RID: 206 RVA: 0x000054E8 File Offset: 0x000036E8
		[HarmonyPatch(typeof(CatalogBehaviour), "ShowContraptionOutline")]
		[HarmonyPostfix]
		private static void Postfix(bool flipped, ContraptionMetaData ___SelectedContraptionMetaData)
		{
			if (LobbyManager.LobbyIsExists && ___SelectedContraptionMetaData != null && !string.IsNullOrEmpty(___SelectedContraptionMetaData.PathToOutlineFile))
			{
				ContraptionOutline contraptionOutline = ContraptionOutlineSerialiser.LoadOutline(___SelectedContraptionMetaData.PathToOutlineFile);
				if (contraptionOutline == null)
				{
					return;
				}
				byte[] array = Patcher.Serializer.Serialize<ContraptionOutline>(contraptionOutline);
				if (array.Length > 524288)
				{
					return;
				}
				Packet packet = new Packet(PacketType.ShowContraptionOutline);
				packet.WritePlayerId(LobbyManager.MyPlayerId);
				packet.Write(flipped);
				packet.Write(array.Length);
				packet.Write(array);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000CF RID: 207 RVA: 0x00005543 File Offset: 0x00003743
		[HarmonyPatch(typeof(CatalogBehaviour), "HideContraptionOutline")]
		[HarmonyPostfix]
		private static void Postfix7()
		{
			if (LobbyManager.LobbyIsExists)
			{
				Packet packet = new Packet(PacketType.HideContraptionOutline);
				packet.WritePlayerId(LobbyManager.MyPlayerId);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060000D0 RID: 208 RVA: 0x00005564 File Offset: 0x00003764
		[HarmonyPatch(typeof(DragTool), "Update")]
		[HarmonyPostfix]
		private static void Postfix9()
		{
			if (LobbyManager.LobbyIsExists && !DialogBox.IsAnyDialogboxOpen && !Global.ActiveUiBlock && !TriggerEditorBehaviour.IsBeingEdited && !Global.main.GetPausedMenu())
			{
				if (InputSystem.Down("paste") && ClipboardControllerBehaviour.Main.ObjectStateInClipboard != null && ClipboardControllerBehaviour.Main.ObjectStateInClipboard.Any && ClipboardControllerBehaviour.Main.ObjectStateInClipboard.Outline != null)
				{
					byte[] array = Patcher.Serializer.Serialize<ContraptionOutline>(ClipboardControllerBehaviour.Main.ObjectStateInClipboard.Outline);
					if (array.Length <= 524288)
					{
						Packet packet = new Packet(PacketType.ShowContraptionOutline);
						packet.WritePlayerId(LobbyManager.MyPlayerId);
						packet.Write(false);
						packet.Write(array.Length);
						packet.Write(array);
						packet.SendToEveryone(1);
					}
				}
				if (InputSystem.Up("paste") && ClipboardControllerBehaviour.Main.ObjectStateInClipboard != null && ClipboardControllerBehaviour.Main.ObjectStateInClipboard.Any)
				{
					Packet packet2 = new Packet(PacketType.HideContraptionOutline);
					packet2.WritePlayerId(LobbyManager.MyPlayerId);
					packet2.SendToEveryone(1);
				}
			}
		}

		// Token: 0x060000D2 RID: 210 RVA: 0x00005680 File Offset: 0x00003880
		private static Vector2 GetPinPos(NetworkPhysicalObject firstFound, NetworkPhysicalObject secondFound)
		{
			Vector2 vector = Global.main.MousePosition;
			if (InputSystem.Held("snapToCenter"))
			{
				if (firstFound)
				{
					vector = firstFound.PhysicalBehaviour.GetWorldCenterOfMass();
				}
				else if (secondFound)
				{
					vector = secondFound.PhysicalBehaviour.GetWorldCenterOfMass();
				}
			}
			return vector;
		}

		// Token: 0x0400002F RID: 47
		private static List<PhysicalBehaviour> LastSelectedObjects;

		// Token: 0x04000031 RID: 49
		private static readonly List<string> IgnoredContextNames = new List<string> { "Set temperature", "Set angle", "Next texture", "Previous texture" };
	}
}
