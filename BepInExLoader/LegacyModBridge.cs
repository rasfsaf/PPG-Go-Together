using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using Mono.Cecil;
using Newtonsoft.Json;

namespace PPGT.BepInEx
{
	internal static class LegacyModBridge
	{
		private static readonly Regex WorkshopIdSuffixRegex = new Regex(@"-(\d+|local)\.dll$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
		private static readonly Dictionary<string, ModMetaData> _assetNameToMeta = new Dictionary<string, ModMetaData>(StringComparer.Ordinal);
		private static readonly Dictionary<string, Action<UnityEngine.GameObject>> _afterSpawnByName = new Dictionary<string, Action<UnityEngine.GameObject>>(StringComparer.Ordinal);
		private static readonly Dictionary<string, Action<UnityEngine.GameObject>> _beforeSpawnByName = new Dictionary<string, Action<UnityEngine.GameObject>>(StringComparer.Ordinal);
		private static readonly FieldInfo _afterSpawnField = typeof(CatalogBehaviour).GetField("afterSpawnByAsset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		private static readonly FieldInfo _beforeSpawnField = typeof(CatalogBehaviour).GetField("beforeSpawnByAsset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		private static readonly FieldInfo _spawnableByNameField = typeof(CatalogBehaviour).GetField("spawnableByName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		private static readonly FieldInfo _modApiMetaValidField = typeof(ModAPI).GetField("metaDataIsValid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
		private sealed class DiscoveredLegacyMod
		{
			public ModMetaData Meta;
			public string DllPath;
			public string DisplayName;
		}

		private static ManualLogSource _logger;
		private static ModMetaData _ppgtMeta;
		private static bool _catalogPatched;
		private static bool _modsLoaded;

		internal static void Initialize(ManualLogSource logger, ModMetaData ppgtMeta)
		{
			_logger = logger;
			_ppgtMeta = ppgtMeta;
			EnsureCatalogPatched(logger);
			DiscoverForRegistry(logger, ppgtMeta);
		}

		private static void DiscoverForRegistry(ManualLogSource logger, ModMetaData ppgtMeta)
		{
			try
			{
				LegacyModRegistry.Initialize(logger, ppgtMeta);
				if (ppgtMeta != null)
				{
					LegacyModRegistry.RegisterMod(ppgtMeta);
				}

				List<DiscoveredLegacyMod> discovered = DiscoverModEntries(logger, out int skipped);
				int registered = 0;
				foreach (DiscoveredLegacyMod entry in discovered)
				{
					if (LegacyModRegistry.RegisterMod(entry.Meta))
					{
						registered++;
					}
				}
				LegacyModRegistry.NotifyModListChanged();
				logger?.LogInfo($"[LegacyModBridge] Registered {registered} legacy mods (+PPGT) in ModLoaderRegistry for Mods UI (skipped={skipped}).");
			}
			catch (Exception ex)
			{
				logger?.LogWarning($"[LegacyModBridge] DiscoverForRegistry failed: {ex.Message}");
			}
		}

		internal static void LoadAll(ManualLogSource logger)
		{
			_logger = logger;
			EnsureCatalogPatched(logger);
			LegacyModRegistry.Initialize(logger, _ppgtMeta);

			int loadedCount = 0;
			int failedCount = 0;
			List<DiscoveredLegacyMod> discovered = DiscoverModEntries(logger, out int skippedCount);

			foreach (DiscoveredLegacyMod entry in discovered)
			{
				try
				{
					LegacyModRegistry.RegisterMod(entry.Meta);
					if (!LegacyModRegistry.IsModEnabled(entry.Meta))
					{
						skippedCount++;
						continue;
					}

					Assembly modAsm = LoadPatchedAssembly(entry.DllPath);
					PPGTPlugin.RegisterModMetadata(entry.Meta, modAsm);

					if (InvokeLegacyEntryPoint(modAsm, entry.Meta, logger))
					{
						loadedCount++;
					}
					else
					{
						failedCount++;
					}
				}
				catch (Exception ex)
				{
					failedCount++;
					logger.LogWarning($"[LegacyModBridge] Failed loading '{entry.DisplayName}': {ex.Message}");
				}
			}

			try
			{
				Type mmType = typeof(CatalogBehaviour).Assembly.GetType("ModificationManager");
				FieldInfo bgField = mmType?.GetField("BackgroundScripts", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
				var bgList = bgField?.GetValue(null) as List<Type>;
				if (bgList != null && bgList.Count > 0)
				{
					int spawnedBg = 0;
					foreach (Type bgType in bgList)
					{
						if (bgType == null || !typeof(UnityEngine.MonoBehaviour).IsAssignableFrom(bgType)) continue;
						if (UnityEngine.Object.FindObjectOfType(bgType) != null) continue;
						var go = new UnityEngine.GameObject("PPGT_ModBg_" + bgType.Name);
						UnityEngine.Object.DontDestroyOnLoad(go);
						go.AddComponent(bgType);
						spawnedBg++;
					}
					if (spawnedBg > 0)
					{
						logger.LogInfo($"[LegacyModBridge] Spawned {spawnedBg} background mod scripts (e.g. Flipping Heck).");
					}
				}
			}
			catch (Exception ex)
			{
				logger.LogWarning($"[LegacyModBridge] BackgroundScripts spawn error: {ex.Message}");
			}

			try
			{
				LegacyModRegistry.NotifyModListChanged();
				typeof(ModLoader).GetMethod("InvokeModListChange", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null);
				foreach (ModListBehaviour mlb in UnityEngine.Object.FindObjectsOfType<ModListBehaviour>(true))
				{
					mlb.Generate();
				}
			}
			catch { }

			logger.LogInfo($"[LegacyModBridge] Legacy mods summary: loaded={loadedCount}, skipped={skippedCount}, failed={failedCount}.");
		}

		private static List<DiscoveredLegacyMod> DiscoverModEntries(ManualLogSource logger, out int skippedCount)
		{
			var results = new List<DiscoveredLegacyMod>();
			skippedCount = 0;

			string gameRoot = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
			string compiledDir = Path.Combine(gameRoot, "CompiledModAssemblies");
			string modsRootDir = Path.Combine(gameRoot, "Mods");
			string modsWorkshopDir = Path.Combine(modsRootDir, "1118200");
			string steamWorkshopDir = Path.GetFullPath(Path.Combine(gameRoot, "..", "..", "workshop", "content", "1118200"));

			var loadedLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			if (Directory.Exists(compiledDir))
			{
				string[] dllFiles = Directory.GetFiles(compiledDir, "*.dll", SearchOption.TopDirectoryOnly);
				foreach (string dllPath in dllFiles)
				{
					string fileName = Path.GetFileName(dllPath);
					// Never load legacy Steamworks PPG Together (2951381040) alongside PPGT v2.
					if (fileName.IndexOf("PPG Together", StringComparison.OrdinalIgnoreCase) >= 0 ||
						fileName.IndexOf("Go Together", StringComparison.OrdinalIgnoreCase) >= 0 ||
						fileName.IndexOf("2951381040", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						skippedCount++;
						continue;
					}

					try
					{
						ModMetaData meta = ResolveMetadata(dllPath, fileName, modsWorkshopDir, steamWorkshopDir, compiledDir);
						if (meta == null)
						{
							skippedCount++;
							continue;
						}

						if (!string.IsNullOrEmpty(meta.MetaLocation))
						{
							loadedLocations.Add(Path.GetFullPath(meta.MetaLocation));
						}

						results.Add(new DiscoveredLegacyMod
						{
							Meta = meta,
							DllPath = dllPath,
							DisplayName = fileName
						});
					}
					catch (Exception ex)
					{
						logger?.LogWarning($"[LegacyModBridge] Failed resolving '{fileName}': {ex.Message}");
					}
				}
			}

			// Recursively scan entire Mods/ folder for any mod.json + precompiled DLL
			DiscoverFromModsDirectory(modsRootDir, loadedLocations, logger, results, ref skippedCount);
			return results;
		}

		private static void DiscoverFromModsDirectory(
			string modsRoot,
			HashSet<string> loadedLocations,
			ManualLogSource logger,
			List<DiscoveredLegacyMod> results,
			ref int skippedCount)
		{
			if (string.IsNullOrEmpty(modsRoot) || !Directory.Exists(modsRoot))
			{
				return;
			}

			foreach (string modJson in Directory.GetFiles(modsRoot, "mod.json", SearchOption.AllDirectories))
			{
				string fullDir = Path.GetFullPath(Path.GetDirectoryName(modJson));
				if (loadedLocations.Contains(fullDir))
				{
					continue;
				}

				try
				{
					ModMetaData meta = JsonConvert.DeserializeObject<ModMetaData>(File.ReadAllText(modJson));
					if (meta == null)
					{
						continue;
					}

					string dirName = Path.GetFileName(fullDir);
					if ((meta.Name != null && (meta.Name.IndexOf("PPG Together", StringComparison.OrdinalIgnoreCase) >= 0 || meta.Name.IndexOf("Go Together", StringComparison.OrdinalIgnoreCase) >= 0)) ||
						string.Equals(dirName, "2951381040", StringComparison.OrdinalIgnoreCase) ||
						string.Equals(meta.UGCIdentity, "2951381040", StringComparison.OrdinalIgnoreCase))
					{
						skippedCount++;
						continue;
					}

					string dllPath = FindModDllInFolder(fullDir, meta);
					if (string.IsNullOrEmpty(dllPath))
					{
						// Source-only mod (.cs scripts) without precompiled DLL: handled by People Playground's native ModLoader.
						continue;
					}

					meta.Active = true;
					meta.MetaLocation = fullDir;
					meta.MetaPath = modJson;
					loadedLocations.Add(fullDir);

					results.Add(new DiscoveredLegacyMod
					{
						Meta = meta,
						DllPath = dllPath,
						DisplayName = meta.Name ?? dirName
					});
				}
				catch (Exception ex)
				{
					logger?.LogWarning($"[LegacyModBridge] Failed inspecting mod in '{fullDir}': {ex.Message}");
				}
			}
		}

		private static string FindModDllInFolder(string modFolder, ModMetaData meta)
		{
			if (!string.IsNullOrWhiteSpace(meta.AssemblyName))
			{
				string candidate = meta.AssemblyName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
					? Path.Combine(modFolder, meta.AssemblyName)
					: Path.Combine(modFolder, meta.AssemblyName + ".dll");
				if (File.Exists(candidate))
				{
					return candidate;
				}
			}

			foreach (string dll in Directory.GetFiles(modFolder, "*.dll", SearchOption.TopDirectoryOnly))
			{
				string fn = Path.GetFileName(dll);
				if (string.Equals(fn, "0Harmony.dll", StringComparison.OrdinalIgnoreCase) ||
					string.Equals(fn, "Newtonsoft.Json.dll", StringComparison.OrdinalIgnoreCase) ||
					fn.StartsWith("System.", StringComparison.OrdinalIgnoreCase) ||
					fn.StartsWith("UnityEngine", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				return dll;
			}

			return null;
		}

		private static Assembly LoadPatchedAssembly(string dllPath)
		{
			byte[] raw = File.ReadAllBytes(dllPath);
			using (var msIn = new MemoryStream(raw))
			{
				var readerParams = new ReaderParameters { ReadSymbols = false };
				using (ModuleDefinition module = ModuleDefinition.ReadModule(msIn, readerParams))
				{
					bool modified = false;
					foreach (TypeReference tr in module.GetTypeReferences())
					{
						if (tr.FullName == "Modification" && tr.Scope != null && tr.Scope.Name == "Assembly-CSharp")
						{
							tr.Name = "SpawnableModification";
							modified = true;
						}
					}

					if (!modified)
					{
						return Assembly.Load(raw);
					}

					using (var msOut = new MemoryStream())
					{
						module.Write(msOut);
						return Assembly.Load(msOut.ToArray());
					}
				}
			}
		}

		private static ModMetaData ResolveMetadata(string dllPath, string fileName, string modsWorkshopDir, string steamWorkshopDir, string compiledDir)
		{
			Match match = WorkshopIdSuffixRegex.Match(fileName);
			string modId = match.Success ? match.Groups[1].Value : null;

			if (!string.IsNullOrEmpty(modId) && !string.Equals(modId, "local", StringComparison.OrdinalIgnoreCase))
			{
				foreach (string root in new[] { modsWorkshopDir, steamWorkshopDir })
				{
					if (string.IsNullOrEmpty(root)) continue;
					string modFolder = Path.Combine(root, modId);
					string modJson = Path.Combine(modFolder, "mod.json");
					if (File.Exists(modJson))
					{
						try
						{
							ModMetaData meta = JsonConvert.DeserializeObject<ModMetaData>(File.ReadAllText(modJson));
							if (meta != null)
							{
								meta.Active = true;
								meta.MetaLocation = modFolder;
								meta.MetaPath = modJson;
								return meta;
							}
						}
						catch
						{
							// Fall through to synthetic metadata.
						}
					}
				}
				// Skip orphaned Workshop DLLs whose asset folder no longer exists on disk.
				return null;
			}

			// For -local.dll mods (e.g. "JUMBLR-TTW United Kingdom-local.dll"), try matching a mod.json folder by Name.
			string baseName = Path.GetFileNameWithoutExtension(dllPath);
			string strippedName = WorkshopIdSuffixRegex.Replace(fileName, string.Empty);
			int dashIdx = strippedName.IndexOf('-');
			string candidateModName = dashIdx >= 0 ? strippedName.Substring(dashIdx + 1) : strippedName;
			string normalizedCandidate = Regex.Replace(candidateModName, @"[^a-zA-Z0-9]+", string.Empty);

			foreach (string root in new[] { modsWorkshopDir, steamWorkshopDir, Path.GetDirectoryName(modsWorkshopDir) })
			{
				if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
				foreach (string dir in Directory.GetDirectories(root))
				{
					string modJson = Path.Combine(dir, "mod.json");
					if (!File.Exists(modJson)) continue;
					try
					{
						ModMetaData meta = JsonConvert.DeserializeObject<ModMetaData>(File.ReadAllText(modJson));
						if (meta == null || string.IsNullOrEmpty(meta.Name)) continue;
						string normalizedMeta = Regex.Replace(meta.Name, @"[^a-zA-Z0-9]+", string.Empty);
						if (string.Equals(normalizedMeta, normalizedCandidate, StringComparison.OrdinalIgnoreCase))
						{
							meta.Active = true;
							meta.MetaLocation = dir;
							meta.MetaPath = modJson;
							return meta;
						}
					}
					catch { }
				}
			}

			return new ModMetaData
			{
				Name = baseName,
				Author = "Legacy",
				ModVersion = "1.0",
				Active = true,
				MetaLocation = compiledDir,
				MetaPath = dllPath
			};
		}

		private static bool InvokeLegacyEntryPoint(Assembly modAsm, ModMetaData meta, ManualLogSource logger)
		{
			PPGTPlugin.SetModApiMetadata(meta);

			Type entryType = null;
			if (!string.IsNullOrWhiteSpace(meta.EntryPoint))
			{
				entryType = modAsm.GetType(meta.EntryPoint, false);
			}

			if (entryType == null)
			{
				Type[] types;
				try
				{
					types = modAsm.GetTypes();
				}
				catch (ReflectionTypeLoadException rtle)
				{
					types = rtle.Types;
				}

				if (types != null)
				{
					foreach (Type t in types)
					{
						if (t == null) continue;
						if (t.GetMethod("Main", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static) != null)
						{
							entryType = t;
							break;
						}
					}
				}
			}

			if (entryType == null)
			{
				logger.LogWarning($"[LegacyModBridge] No Main() entry point found in '{meta.Name}'.");
				return false;
			}

			MethodInfo mainMethod = entryType.GetMethod("Main", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			if (mainMethod == null)
			{
				mainMethod = entryType.GetMethod("OnLoad", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			}

			if (mainMethod == null || mainMethod.GetParameters().Length != 0)
			{
				logger.LogWarning($"[LegacyModBridge] Entry method not invokable in '{meta.Name}'.");
				return false;
			}

			try
			{
				mainMethod.Invoke(null, null);
				return true;
			}
			catch (TargetInvocationException tie)
			{
				logger.LogWarning($"[LegacyModBridge] '{meta.Name}' threw during startup (likely 1.28 API mismatch): {tie.InnerException?.Message ?? tie.Message}");
				return false;
			}
			catch (Exception ex)
			{
				logger.LogWarning($"[LegacyModBridge] '{meta.Name}' failed: {ex.Message}");
				return false;
			}
		}

		private static void EnsureCatalogPatched(ManualLogSource logger)
		{
			if (_catalogPatched) return;
			_catalogPatched = true;
			try
			{
				var harmony = new Harmony("com.ppgt.legacymods.catalog");
				MethodInfo populate = typeof(CatalogBehaviour).GetMethod("Populate", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				MethodInfo postfix = typeof(LegacyModBridge).GetMethod(nameof(PopulatePostfix), BindingFlags.NonPublic | BindingFlags.Static);
				if (populate != null && postfix != null)
				{
					harmony.Patch(populate, postfix: new HarmonyMethod(postfix));
					logger.LogInfo("[LegacyModBridge] Hooked CatalogBehaviour.Populate for legacy mods.");
				}

				MethodInfo performInst = typeof(CatalogBehaviour).GetMethod("PerformInstantiation", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				MethodInfo instPrefix = typeof(LegacyModBridge).GetMethod(nameof(PerformInstantiationPrefix), BindingFlags.NonPublic | BindingFlags.Static);
				if (performInst != null && instPrefix != null)
				{
					harmony.Patch(performInst, prefix: new HarmonyMethod(instPrefix));
					logger.LogInfo("[LegacyModBridge] Hooked CatalogBehaviour.PerformInstantiation (BeforeSpawn).");
				}

				MethodInfo catalogSpawn = typeof(CatalogBehaviour).GetMethod("Spawn", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(SpawnableAsset), typeof(bool) }, null);
				MethodInfo spawnPostfix = typeof(LegacyModBridge).GetMethod(nameof(CatalogSpawnPostfix), BindingFlags.NonPublic | BindingFlags.Static);
				if (catalogSpawn != null && spawnPostfix != null)
				{
					harmony.Patch(catalogSpawn, postfix: new HarmonyMethod(spawnPostfix));
					logger.LogInfo("[LegacyModBridge] Hooked CatalogBehaviour.Spawn (AfterSpawn post-setup).");
				}

				MethodInfo modUtilsSpawn = AccessTools.Method("PPGT.ModUtils:Spawn", new[] { typeof(SpawnableAsset), typeof(bool), typeof(UnityEngine.Vector2) });
				MethodInfo modUtilsSpawnPostfix = typeof(LegacyModBridge).GetMethod(nameof(ModUtilsSpawnPostfix), BindingFlags.NonPublic | BindingFlags.Static);
				if (modUtilsSpawn != null && modUtilsSpawnPostfix != null)
				{
					harmony.Patch(modUtilsSpawn, postfix: new HarmonyMethod(modUtilsSpawnPostfix));
					logger.LogInfo("[LegacyModBridge] Hooked PPGT.ModUtils.Spawn (network AfterSpawn).");
				}

				MethodInfo objStateCreateNew = typeof(ObjectState).GetMethod("CreateNew", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				MethodInfo objStatePostfix = typeof(LegacyModBridge).GetMethod(nameof(ObjectStateCreateNewPostfix), BindingFlags.NonPublic | BindingFlags.Static);
				if (objStateCreateNew != null && objStatePostfix != null)
				{
					harmony.Patch(objStateCreateNew, postfix: new HarmonyMethod(objStatePostfix));
					logger.LogInfo("[LegacyModBridge] Hooked ObjectState.CreateNew (contraption AfterSpawn).");
				}

				MethodInfo getMeta = typeof(ModAPI).GetMethod("get_Metadata", BindingFlags.Public | BindingFlags.Static);
				MethodInfo getMetaPrefix = typeof(LegacyModBridge).GetMethod(nameof(ModApiGetMetadataPrefix), BindingFlags.NonPublic | BindingFlags.Static);
				if (getMeta != null && getMetaPrefix != null)
				{
					harmony.Patch(getMeta, prefix: new HarmonyMethod(getMetaPrefix));
					logger.LogInfo("[LegacyModBridge] Hooked ModAPI.get_Metadata for runtime mod script resolution.");
				}

				MethodInfo modApiLoadPrefix = typeof(LegacyModBridge).GetMethod(nameof(ModApiLoadResourcePrefix), BindingFlags.NonPublic | BindingFlags.Static);
				MethodInfo modApiLoadPostfix = typeof(LegacyModBridge).GetMethod(nameof(ModApiLoadResourcePostfix), BindingFlags.NonPublic | BindingFlags.Static);
				if (modApiLoadPrefix != null && modApiLoadPostfix != null)
				{
					foreach (string mName in new[] { "LoadSprite", "LoadTexture", "LoadSound" })
					{
						foreach (MethodInfo mi in typeof(ModAPI).GetMethods(BindingFlags.Public | BindingFlags.Static))
						{
							if (mi.Name == mName)
							{
								harmony.Patch(mi, prefix: new HarmonyMethod(modApiLoadPrefix), postfix: new HarmonyMethod(modApiLoadPostfix));
							}
						}
					}
					logger.LogInfo("[LegacyModBridge] Hooked ModAPI.LoadSprite/LoadTexture/LoadSound for runtime asset resolution.");
				}

				MethodInfo fixReqPrefix = typeof(LegacyModBridge).GetMethod(nameof(FixLegacyRequiredModsPrefix), BindingFlags.NonPublic | BindingFlags.Static);
				MethodInfo ibbDown = typeof(ItemButtonBehaviour).GetMethod("OnPointerDown", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				MethodInfo ibbInfo = typeof(ItemButtonBehaviour).GetMethod("ShowInfoDialog", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				if (fixReqPrefix != null)
				{
					if (ibbDown != null) harmony.Patch(ibbDown, prefix: new HarmonyMethod(fixReqPrefix));
					if (ibbInfo != null) harmony.Patch(ibbInfo, prefix: new HarmonyMethod(fixReqPrefix));
				}

				MethodInfo modListOnPageSelected = typeof(ModListUiBehaviour).GetMethod("OnPageSelected", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				MethodInfo modListPostfix = typeof(LegacyModBridge).GetMethod(nameof(ModListUiOnPageSelectedPostfix), BindingFlags.NonPublic | BindingFlags.Static);
				if (modListOnPageSelected != null && modListPostfix != null)
				{
					harmony.Patch(modListOnPageSelected, postfix: new HarmonyMethod(modListPostfix));
					logger.LogInfo("[LegacyModBridge] Hooked ModListUiBehaviour.OnPageSelected for Mods UI refresh.");
				}
			}
			catch (Exception ex)
			{
				logger.LogWarning($"[LegacyModBridge] Failed to hook CatalogBehaviour.Populate: {ex.Message}");
			}
		}

		private static void PopulatePostfix(CatalogBehaviour __instance)
		{
			if (CatalogBehaviour.Main == null)
			{
				CatalogBehaviour.Main = __instance;
			}
			if (!_modsLoaded)
			{
				_modsLoaded = true;
				try
				{
					LoadAll(_logger);
				}
				catch (Exception ex)
				{
					_logger?.LogError($"[LegacyModBridge] LoadAll in PopulatePostfix failed: {ex}");
				}
				finally
				{
					if (_ppgtMeta != null)
					{
						PPGTPlugin.SetModApiMetadata(_ppgtMeta);
					}
				}
			}
			try
			{
				Type mmType = typeof(CatalogBehaviour).Assembly.GetType("ModificationManager");
				FieldInfo modsField = mmType?.GetField("Modifications", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
				if (modsField == null) return;
				var dict = modsField.GetValue(null) as Dictionary<SpawnableModification, ModMetaData>;
				if (dict == null || dict.Count == 0) return;

				MethodInfo applyMethod = typeof(CatalogBehaviour).GetMethod("ApplyModification", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				if (applyMethod == null) return;

				var existingCats = new HashSet<Category>();
				if (__instance.Catalog != null && __instance.Catalog.Categories != null)
				{
					foreach (Category c in __instance.Catalog.Categories)
					{
						if (c != null) existingCats.Add(c);
					}
				}
				if (__instance.ModdedCatalog != null)
				{
					foreach (Category c in __instance.ModdedCatalog)
					{
						if (c != null) existingCats.Add(c);
					}
				}

				var fallbackCategories = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
				int applied = 0;
				foreach (var kvp in dict)
				{
					SpawnableModification sm = kvp.Key;
					if (sm == null || sm.OriginalItem == null) continue;
					IModInfo modInfo = new LegacyModRegistry.LegacyModInfoAdapter(kvp.Value);

					if (sm.CategoryOverride == null)
					{
						string modName = modInfo.Name;
						if (!fallbackCategories.TryGetValue(modName, out Category modCat))
						{
							modCat = UnityEngine.ScriptableObject.CreateInstance<Category>();
							modCat.name = modName;
							modCat.Description = modInfo.Summary;
							modCat.Icon = sm.ThumbnailOverride != null ? sm.ThumbnailOverride : sm.OriginalItem.ViewSprite;
							fallbackCategories[modName] = modCat;
							if (__instance.ModdedCatalog != null && !existingCats.Contains(modCat))
							{
								__instance.ModdedCatalog.Add(modCat);
								existingCats.Add(modCat);
							}
						}
						sm.CategoryOverride = modCat;
					}
					else if (__instance.ModdedCatalog != null && !existingCats.Contains(sm.CategoryOverride))
					{
						if (sm.CategoryOverride.Icon == null)
						{
							sm.CategoryOverride.Icon = sm.ThumbnailOverride != null ? sm.ThumbnailOverride : sm.OriginalItem.ViewSprite;
						}
						__instance.ModdedCatalog.Add(sm.CategoryOverride);
						existingCats.Add(sm.CategoryOverride);
					}

					try
					{
						string assetKey = !string.IsNullOrEmpty(sm.NameOverride) ? sm.NameOverride : sm.OriginalItem.name;
						var byName = _spawnableByNameField?.GetValue(__instance) as Dictionary<string, SpawnableAsset>;
						if (byName != null && !string.IsNullOrEmpty(assetKey) && byName.ContainsKey(assetKey))
						{
							continue;
						}
						applyMethod.Invoke(__instance, new object[] { sm, modInfo, sm.OriginalItem });
						if (!string.IsNullOrEmpty(assetKey))
						{
							if (kvp.Value != null)
							{
								_assetNameToMeta[assetKey] = kvp.Value;
							}
							if (sm.AfterSpawn != null)
							{
								_afterSpawnByName[assetKey] = sm.AfterSpawn;
							}
							if (sm.BeforeSpawn != null)
							{
								_beforeSpawnByName[assetKey] = sm.BeforeSpawn;
							}
						}
						applied++;
					}
					catch (Exception ex)
					{
						_logger?.LogWarning($"[LegacyModBridge] ApplyModification '{sm.NameOverride}' failed: {ex.InnerException?.Message ?? ex.Message}");
					}
				}
				_logger?.LogInfo($"[LegacyModBridge] Injected {applied} legacy items into CatalogBehaviour (ModdedCatalog={__instance.ModdedCatalog?.Count ?? 0}).");
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModBridge] PopulatePostfix error: {ex.Message}");
			}
		}

		private static void PerformInstantiationPrefix(CatalogBehaviour __instance, SpawnableAsset e)
		{
			if (__instance == null || e == null) return;
			Action<UnityEngine.GameObject> beforeSpawn = null;
			var beforeMap = _beforeSpawnField?.GetValue(__instance) as Dictionary<SpawnableAsset, Action<UnityEngine.GameObject>>;
			if (beforeMap == null || !beforeMap.TryGetValue(e, out beforeSpawn))
			{
				_beforeSpawnByName.TryGetValue(e.name, out beforeSpawn);
			}
			if (beforeSpawn == null || e.Prefab == null) return;

			ModMetaData prevMeta = ModAPI.Metadata;
			if (_assetNameToMeta.TryGetValue(e.name, out ModMetaData modMeta) && modMeta != null)
			{
				PPGTPlugin.SetModApiMetadata(modMeta);
			}
			try
			{
				beforeSpawn(e.Prefab);
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModBridge] BeforeSpawn failed for '{e.name}': {ex.Message}");
			}
			finally
			{
				PPGTPlugin.SetModApiMetadata(prevMeta);
			}
		}

		private static void CatalogSpawnPostfix(CatalogBehaviour __instance, SpawnableAsset e)
		{
			if (__instance == null || e == null) return;
			var spawned = CatalogBehaviour.SpawnedGameObjects;
			if (spawned == null || spawned.Count == 0) return;
			UnityEngine.GameObject go = spawned[spawned.Count - 1];
			InvokeAfterSpawnSafe(__instance, e, go);
		}

		private static void ModUtilsSpawnPostfix(SpawnableAsset asset)
		{
			if (asset == null) return;
			var spawned = CatalogBehaviour.SpawnedGameObjects;
			if (spawned == null || spawned.Count == 0) return;
			UnityEngine.GameObject go = spawned[spawned.Count - 1];
			InvokeAfterSpawnSafe(CatalogBehaviour.Main, asset, go);
		}

		private static void ObjectStateCreateNewPostfix(ObjectState __instance, UnityEngine.GameObject __result)
		{
			if (__instance == null || __result == null || string.IsNullOrEmpty(__instance.SpawnableAssetName)) return;
			if (!_afterSpawnByName.ContainsKey(__instance.SpawnableAssetName)) return;
			SpawnableAsset asset = CatalogBehaviour.Main != null ? CatalogBehaviour.Main.GetSpawnable(__instance.SpawnableAssetName) : null;
			InvokeAfterSpawnSafe(CatalogBehaviour.Main, asset, __result, __instance.SpawnableAssetName);
		}

		private static void InvokeAfterSpawnSafe(CatalogBehaviour catalog, SpawnableAsset asset, UnityEngine.GameObject go, string assetNameOverride = null)
		{
			if (go == null) return;
			string assetName = asset != null ? asset.name : assetNameOverride;
			if (string.IsNullOrEmpty(assetName)) return;

			Action<UnityEngine.GameObject> afterSpawn = null;
			if (catalog != null && asset != null && _afterSpawnField != null)
			{
				var afterMap = _afterSpawnField.GetValue(catalog) as Dictionary<SpawnableAsset, Action<UnityEngine.GameObject>>;
				afterMap?.TryGetValue(asset, out afterSpawn);
			}
			if (afterSpawn == null)
			{
				_afterSpawnByName.TryGetValue(assetName, out afterSpawn);
			}
			if (afterSpawn == null) return;

			ModMetaData prevMeta = ModAPI.Metadata;
			if (_assetNameToMeta.TryGetValue(assetName, out ModMetaData modMeta) && modMeta != null)
			{
				PPGTPlugin.SetModApiMetadata(modMeta);
			}
			try
			{
				afterSpawn(go);
				EnsureSyncableAfterSpawn(go);
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModBridge] AfterSpawn failed for '{assetName}': {ex.Message}");
			}
			finally
			{
				PPGTPlugin.SetModApiMetadata(prevMeta);
			}
		}

		private static MethodInfo _ensureSyncableMethod;
		private static bool _ensureSyncableSearched;

		private static void EnsureSyncableAfterSpawn(UnityEngine.GameObject go)
		{
			if (go == null) return;
			if (!_ensureSyncableSearched)
			{
				_ensureSyncableSearched = true;
				foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
				{
					if (asm.GetName().Name == "PPGT")
					{
						Type syncCore = asm.GetType("PPGT.Syncing.SyncCore");
						_ensureSyncableMethod = syncCore?.GetMethod("EnsureSyncable", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
						break;
					}
				}
			}
			_ensureSyncableMethod?.Invoke(null, new object[] { go });
		}

		private static ModMetaData ResolveMetaFromStack()
		{
			try
			{
				var stack = new System.Diagnostics.StackTrace(2, false);
				int count = Math.Min(stack.FrameCount, 12);
				for (int i = 0; i < count; i++)
				{
					MethodBase m = stack.GetFrame(i)?.GetMethod();
					Assembly asm = m?.DeclaringType?.Assembly;
					if (asm != null && PPGTPlugin.TryGetModMetaForAssembly(asm, out ModMetaData modMeta))
					{
						return modMeta;
					}
				}
			}
			catch { }
			return null;
		}

		private static bool ModApiGetMetadataPrefix(ref ModMetaData __result)
		{
			if (_modApiMetaValidField != null && (bool)_modApiMetaValidField.GetValue(null))
			{
				return true;
			}
			ModMetaData resolved = ResolveMetaFromStack() ?? _ppgtMeta;
			if (resolved != null)
			{
				__result = resolved;
				return false;
			}
			return true;
		}

		private static void ModApiLoadResourcePrefix(ref bool __state)
		{
			__state = false;
			if (_modApiMetaValidField != null && (bool)_modApiMetaValidField.GetValue(null))
			{
				return;
			}
			ModMetaData resolved = ResolveMetaFromStack();
			if (resolved != null)
			{
				PPGTPlugin.SetModApiMetadata(resolved);
				__state = true;
			}
		}

		private static void ModApiLoadResourcePostfix(bool __state)
		{
			if (__state)
			{
				PPGTPlugin.SetModApiMetadata(null);
			}
		}

		private static void FixLegacyRequiredModsPrefix(ItemButtonBehaviour __instance)
		{
			if (__instance == null || __instance.Local == null || __instance.Local.RequiredMods == null) return;
			var list = __instance.Local.RequiredMods;
			for (int i = 0; i < list.Count; i++)
			{
				RequiredMod rm = list[i];
				if (string.IsNullOrEmpty(rm.Identifier))
				{
					if (!string.IsNullOrEmpty(rm.WorkshopId))
					{
						rm.Identifier = rm.WorkshopId;
					}
					else if (!string.IsNullOrEmpty(rm.Name) && LegacyModRegistry.TryResolveModByName(rm.Name, out Mod resolved) && resolved?.Info != null)
					{
						rm.Identifier = resolved.Info.Identifier;
					}
					list[i] = rm;
				}
			}
		}

		private static void ModListUiOnPageSelectedPostfix(ModListUiBehaviour __instance)
		{
			if (__instance == null) return;
			try
			{
				MethodInfo updateUi = typeof(ModListUiBehaviour).GetMethod("UpdateUi", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				updateUi?.Invoke(__instance, null);
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModBridge] ModListUiBehaviour refresh failed: {ex.Message}");
			}
		}
	}
}
