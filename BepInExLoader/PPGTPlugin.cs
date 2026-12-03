using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PPGT.BepInEx
{
	[BepInPlugin("com.ppgt.together", "Go Together", "2.1.0")]
	public class PPGTPlugin : BaseUnityPlugin
	{
		private ConfigEntry<bool> _enableLegacyMods;
		private static bool _initialized;
		private static readonly Dictionary<Assembly, ModMetaData> _assemblyToMeta = new Dictionary<Assembly, ModMetaData>();

		internal static bool TryGetModMetaForAssembly(Assembly asm, out ModMetaData meta)
		{
			if (asm != null && _assemblyToMeta.TryGetValue(asm, out meta) && meta != null)
			{
				return true;
			}
			meta = null;
			return false;
		}

		private void Awake()
		{
			if (_initialized)
			{
				return;
			}
			_initialized = true;

			_enableLegacyMods = Config.Bind(
				"LegacyMods",
				"EnableLegacyMods",
				true,
				"Load pre-1.28 compiled C# mods from CompiledModAssemblies + Mods/1118200.");

			string pluginDir = Path.GetDirectoryName(Info.Location) ?? AppDomain.CurrentDomain.BaseDirectory;
			Logger.LogInfo($"[PPGT.BepInEx] Initializing from: {pluginDir}");

			ModMetaData ppgtMeta = null;
			try
			{
				ppgtMeta = LoadPPGT(pluginDir);
			}
			catch (Exception ex)
			{
				Logger.LogError($"[PPGT.BepInEx] Failed to load PPGT.dll: {ex}");
			}

			try
			{
				PerformanceBooster.Initialize(Config, Logger);
			}
			catch (Exception ex)
			{
				Logger.LogWarning($"[PPGT.BepInEx] PerformanceBooster init failed: {ex.Message}");
			}

			if (_enableLegacyMods.Value)
			{
				LegacyModBridge.Initialize(Logger, ppgtMeta);
			}
			else if (ppgtMeta != null)
			{
				LegacyModRegistry.Initialize(Logger, ppgtMeta);
				LegacyModRegistry.RegisterMod(ppgtMeta);
				LegacyModRegistry.NotifyModListChanged();
			}
		}

		private ModMetaData LoadPPGT(string pluginDir)
		{
			string ppgtDll = Path.Combine(pluginDir, "PPGT.dll");
			if (!File.Exists(ppgtDll))
			{
				throw new FileNotFoundException("PPGT.dll not found next to PPGT.BepInEx.dll", ppgtDll);
			}

			ModMetaData meta = BuildModMeta(pluginDir);
			RegisterModMetadata(meta, null);

			Assembly ppgtAsm = Assembly.LoadFrom(ppgtDll);
			RegisterModMetadata(meta, ppgtAsm);

			Type entrypoint = ppgtAsm.GetType("PPGT.Entrypoint");
			if (entrypoint == null)
			{
				throw new InvalidOperationException("PPGT.Entrypoint type not found in PPGT.dll");
			}

			MethodInfo loadMethod = entrypoint.GetMethod("Load", BindingFlags.Public | BindingFlags.Static);
			if (loadMethod == null)
			{
				throw new InvalidOperationException("PPGT.Entrypoint.Load() not found in PPGT.dll");
			}

			SetModApiMetadata(meta);
			loadMethod.Invoke(null, null);
			Logger.LogInfo($"[PPGT.BepInEx] PPGT.Entrypoint.Load() completed (v{meta.ModVersion}).");
			return meta;
		}

		private static ModMetaData BuildModMeta(string pluginDir)
		{
			string modJsonPath = Path.Combine(pluginDir, "mod.json");
			ModMetaData meta = null;
			if (File.Exists(modJsonPath))
			{
				try
				{
					meta = JsonConvert.DeserializeObject<ModMetaData>(File.ReadAllText(modJsonPath));
				}
				catch
				{
					meta = null;
				}
			}

			if (meta == null)
			{
				meta = new ModMetaData
				{
					Name = "Go Together",
					Author = "20iq",
					ModVersion = "2.1.0",
					EntryPoint = "PPGT.Mod"
				};
			}

			meta.Active = true;
			meta.MetaLocation = pluginDir;
			meta.MetaPath = modJsonPath;
			return meta;
		}

		internal static void SetModApiMetadata(ModMetaData meta)
		{
			Type modApiType = typeof(ModAPI);
			FieldInfo validField = modApiType.GetField("metaDataIsValid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			FieldInfo metaField = modApiType.GetField("metadata", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			if (metaField != null)
			{
				metaField.SetValue(null, meta);
			}
			if (validField != null)
			{
				validField.SetValue(null, meta != null);
			}
		}

		internal static void RegisterModMetadata(ModMetaData meta, Assembly asm)
		{
			if (meta == null)
			{
				return;
			}

			meta.Name ??= "Mod";
			meta.Author ??= string.Empty;
			meta.GameVersion ??= "1.28";
			meta.ModVersion ??= "1.0";
			meta.Description ??= string.Empty;
			meta.Errors ??= string.Empty;

			if (ModLoader.LoadedMods != null && !ModLoader.LoadedMods.Contains(meta))
			{
				ModLoader.LoadedMods.Add(meta);
			}

			if (asm != null)
			{
				_assemblyToMeta[asm] = meta;
				if (ModLoader.ModScripts != null)
				{
					var script = new ModScript
					{
						LoadedAssembly = asm
					};
					ModLoader.ModScripts[meta] = script;
				}
			}
		}
	}
}
