using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using UnityEngine;

namespace PPGT.BepInEx
{
	/// <summary>
	/// Bridges legacy C# mods and PPG Together into People Playground 1.28's
	/// <see cref="ModLoaderRegistry"/> so they appear in the Main Menu Mods UI.
	/// </summary>
	internal static class LegacyModRegistry
	{
		private static readonly List<Mod> _legacyMods = new List<Mod>();
		private static readonly Dictionary<string, Mod> _modsByAlias = new Dictionary<string, Mod>(StringComparer.Ordinal);
		private static readonly Dictionary<Mod, ModMetaData> _metaByMod = new Dictionary<Mod, ModMetaData>();
		private static readonly HashSet<string> _disabledIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		private static readonly LegacyModLoader _registryLoader = new LegacyModLoader();
		private static readonly LegacyModSource _registrySource = new LegacyModSource();

		private static bool _loaderRegistered;
		private static bool _disabledLoaded;
		private static ManualLogSource _logger;
		private static ModMetaData _protectedMeta;

		internal static void Initialize(ManualLogSource logger, ModMetaData protectedMeta)
		{
			_logger = logger;
			_protectedMeta = protectedMeta;
			EnsureDisabledLoaded();
			EnsureLoaderRegistered();
		}

		internal static void EnsureLoaderRegistered()
		{
			if (_loaderRegistered) return;
			_loaderRegistered = true;
			ModLoaderRegistry.AddLoader(_registryLoader);
		}

		internal static bool RegisterMod(ModMetaData meta)
		{
			if (meta == null) return false;

			try
			{
				EnsureDisabledLoaded();
				EnsureLoaderRegistered();

				List<string> aliases = BuildAliases(meta);
				if (aliases.Count == 0) return false;

				string primaryId = aliases[0];
				Mod existing = FindExistingMod(aliases);
				if (existing != null)
				{
					RegisterAliases(existing, aliases);
					return false;
				}

				if (string.IsNullOrWhiteSpace(meta.ThumbnailPath) && !string.IsNullOrEmpty(meta.MetaLocation))
				{
					string defaultThumb = Path.Combine(meta.MetaLocation, "thumb.png");
					if (File.Exists(defaultThumb))
					{
						meta.ThumbnailPath = "thumb.png";
					}
				}

				bool enabled = !IsDisabledById(aliases, meta);
				meta.Active = enabled;

				FileInfo metaFile = !string.IsNullOrEmpty(meta.MetaPath) ? new FileInfo(meta.MetaPath) : null;
				var mod = new Mod(new LegacyModInfoAdapter(meta, primaryId), _registryLoader, _registrySource, metaFile);

				_legacyMods.Add(mod);
				_metaByMod[mod] = meta;
				RegisterAliases(mod, aliases);
				return true;
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModRegistry] Registration failed for '{meta.Name}': {ex.Message}");
				return false;
			}
		}

		internal static bool IsModEnabled(ModMetaData meta)
		{
			if (meta == null) return false;
			if (ReferenceEquals(meta, _protectedMeta)) return true;
			EnsureDisabledLoaded();
			List<string> aliases = BuildAliases(meta);
			return !IsDisabledById(aliases, meta);
		}

		internal static bool TryResolveModByName(string name, out Mod mod)
		{
			if (!string.IsNullOrEmpty(name))
			{
				foreach (Mod m in _legacyMods)
				{
					if (m?.Info != null && string.Equals(m.Info.Name, name, StringComparison.OrdinalIgnoreCase))
					{
						mod = m;
						return true;
					}
				}
			}
			mod = null;
			return false;
		}

		internal static void NotifyModListChanged()
		{
			try
			{
				ModLoaderRegistry.OnModLoaded?.Invoke();
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModRegistry] OnModLoaded invoke failed: {ex.Message}");
			}
		}

		private static Mod FindExistingMod(List<string> aliases)
		{
			foreach (string alias in aliases)
			{
				if (_modsByAlias.TryGetValue(alias, out Mod existing) && existing != null)
				{
					return existing;
				}
			}
			return null;
		}

		private static void RegisterAliases(Mod mod, List<string> aliases)
		{
			foreach (string alias in aliases)
			{
				if (!_modsByAlias.ContainsKey(alias))
				{
					_modsByAlias[alias] = mod;
				}
			}
		}

		private static List<string> BuildAliases(ModMetaData meta)
		{
			var ids = new List<string>();
			if (!string.IsNullOrWhiteSpace(meta.CreatorUGCIdentity))
			{
				ids.Add(meta.CreatorUGCIdentity.Trim());
			}
			if (!string.IsNullOrWhiteSpace(meta.UGCIdentity))
			{
				string ugc = meta.UGCIdentity.Trim();
				if (!ids.Contains(ugc)) ids.Add(ugc);
			}

			string author = (meta.Author ?? string.Empty).Normalize();
			string name = (meta.Name ?? string.Empty).Normalize();
			string suffix = string.IsNullOrWhiteSpace(meta.CreatorUGCIdentity)
				? "local"
				: meta.CreatorUGCIdentity.Trim().Normalize();

			string uniqueName = author + "-" + name + "-" + suffix;
			if (!string.IsNullOrWhiteSpace(uniqueName) && !ids.Contains(uniqueName))
			{
				ids.Add(uniqueName);
			}

			string localUniqueName = author + "-" + name + "-local";
			if (!string.IsNullOrWhiteSpace(localUniqueName) && !ids.Contains(localUniqueName))
			{
				ids.Add(localUniqueName);
			}

			if (!string.IsNullOrWhiteSpace(meta.Name) && !ids.Contains(meta.Name))
			{
				ids.Add(meta.Name);
			}

			return ids;
		}

		private static bool IsDisabledById(List<string> aliases, ModMetaData meta)
		{
			if (ReferenceEquals(meta, _protectedMeta)) return false;
			foreach (string id in aliases)
			{
				if (_disabledIds.Contains(id)) return true;
			}
			return false;
		}

		private static string GetDisabledConfigPath()
		{
			return Path.Combine(global::BepInEx.Paths.ConfigPath, "PPGT.DisabledLegacyMods.txt");
		}

		private static void EnsureDisabledLoaded()
		{
			if (_disabledLoaded) return;
			_disabledLoaded = true;
			try
			{
				string path = GetDisabledConfigPath();
				if (!File.Exists(path)) return;
				foreach (string line in File.ReadAllLines(path))
				{
					string trimmed = line?.Trim();
					if (!string.IsNullOrEmpty(trimmed) && !trimmed.StartsWith("#"))
					{
						_disabledIds.Add(trimmed);
					}
				}
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModRegistry] Failed reading disabled mods config: {ex.Message}");
			}
		}

		private static void SaveDisabledConfig()
		{
			try
			{
				string path = GetDisabledConfigPath();
				string dir = Path.GetDirectoryName(path);
				if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
				{
					Directory.CreateDirectory(dir);
				}
				File.WriteAllLines(path, _disabledIds);
			}
			catch (Exception ex)
			{
				_logger?.LogWarning($"[LegacyModRegistry] Failed saving disabled mods config: {ex.Message}");
			}
		}

		internal sealed class LegacyModInfoAdapter : IModInfo
		{
			private readonly ModMetaData _meta;
			private readonly string _identifier;

			public LegacyModInfoAdapter(ModMetaData meta, string identifier = null)
			{
				_meta = meta;
				_identifier = identifier;
			}

			public string Name => !string.IsNullOrWhiteSpace(_meta?.Name) ? _meta.Name : "Legacy Mod";
			public string Identifier => !string.IsNullOrEmpty(_identifier) ? _identifier : Name;
			public string[] Authors => new[] { !string.IsNullOrWhiteSpace(_meta?.Author) ? _meta.Author : "Unknown" };
			public string Summary => _meta?.Description ?? string.Empty;
			public string Version => _meta?.ModVersion ?? "1.0";
			public string GameVersion => _meta?.GameVersion ?? "1.28";
			public string[] Tags => _meta?.Tags ?? Array.Empty<string>();
			public string[] Dependencies => Array.Empty<string>();
			public string[] LoadBefore => Array.Empty<string>();
			public string[] LoadAfter => Array.Empty<string>();
		}

		private sealed class LegacyModSource : IModSource
		{
			public UnityEngine.Events.UnityEvent OnChange { get; } = new UnityEngine.Events.UnityEvent();
			public void Initialise() { }
			public IEnumerable<DirectoryInfo> GetFolders() => Array.Empty<DirectoryInfo>();
			public void OnUpdate() { }
			public void Dispose() { }
		}

		private sealed class LegacyModLoader : IModLoader
		{
			public IEnumerable<Mod> GetMods() => _legacyMods;
			public System.Threading.Tasks.Task<bool> TryLoadAsync(IModSource source, DirectoryInfo folder) => System.Threading.Tasks.Task.FromResult(false);
			public bool HasModWithId(string id) => !string.IsNullOrEmpty(id) && _modsByAlias.ContainsKey(id);

			public bool TryGetModById(string id, out Mod mod)
			{
				if (!string.IsNullOrEmpty(id) && _modsByAlias.TryGetValue(id, out mod) && mod != null)
				{
					return true;
				}
				mod = null;
				return false;
			}

			public Sprite GetThumbnail(Mod mod)
			{
				if (mod == null || !_metaByMod.TryGetValue(mod, out ModMetaData meta) || meta == null)
				{
					return null;
				}
				if (string.IsNullOrEmpty(meta.MetaLocation) || string.IsNullOrEmpty(meta.ThumbnailPath))
				{
					return null;
				}
				try
				{
					return ModLoader.GetThumbnail(meta);
				}
				catch
				{
					return null;
				}
			}

			public void Reload(Mod mod) { }
			public void Unload(Mod mod) { }

			public void Enable(Mod mod)
			{
				if (mod == null || !_metaByMod.TryGetValue(mod, out ModMetaData meta) || meta == null) return;
				foreach (string alias in BuildAliases(meta))
				{
					_disabledIds.Remove(alias);
				}
				meta.Active = true;
				SaveDisabledConfig();
			}

			public void Disable(Mod mod)
			{
				if (mod == null || !_metaByMod.TryGetValue(mod, out ModMetaData meta) || meta == null) return;
				if (ReferenceEquals(meta, _protectedMeta)) return;

				string id = mod.Info?.Identifier;
				if (!string.IsNullOrEmpty(id))
				{
					_disabledIds.Add(id);
				}
				meta.Active = false;
				SaveDisabledConfig();
			}

			public bool IsEnabled(Mod mod)
			{
				if (mod == null) return false;
				if (_metaByMod.TryGetValue(mod, out ModMetaData meta) && meta != null)
				{
					return IsModEnabled(meta);
				}
				return true;
			}

			public void OnLoadMap(Map map) { }
			public void OnUpdate() { }
			public void OnCreateModEntryUi(Mod mod, ModEntryUiBehaviour ui) { }
			public void Dispose() { }
		}
	}
}
