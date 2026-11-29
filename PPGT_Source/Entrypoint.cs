using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using PPGT.Protocol;
using PPGT.Syncing;
using PPGT.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PPGT
{
	public static class Entrypoint
	{
		internal static bool IsLoad { get; private set; }
		internal static string GameVersion { get; private set; }
		internal static string ModVersion { get; private set; }
		private static bool CatalogDumped;

		public static void Load()
		{
			if (Entrypoint.IsLoad)
			{
				ModUtils.Log("Already loaded!", Array.Empty<object>());
				return;
			}
			Entrypoint.GameVersion = typeof(GameVersion).Assembly.GetType("GameVersion").GetField("Version").GetValue(null).ToString();
			Entrypoint.ModVersion = ModAPI.Metadata.ModVersion;
			ModResources.Initialize();
			RootCanvas.Initialize();
			Theme.Load();
			PPGT.UI.DialogBox.Initialize();
			Tooltip.Initialize();
			string text;
			if (Patcher.TryPatch(out text))
			{
				ModUtils.Log("Successfully patched!", Array.Empty<object>());
				CoroutineHost.Initialize();
				LobbyManager.Initialize();
				PacketHandler.Initialize();
				PacketCounter.Initialize();
				PacketListener.Start();
				DebugInfo.Initialize();
				LobbyUI.Initialize();
				ChatUI.Initialize();
				WaitLoadingScreen.Initialize();
				MousePositionSync.Initialize();
				CursorManager.Initialize();

				LobbyManager.OnLobbyLeave.AddListener(delegate
				{
					SyncCore.ResetSceneState();
					UniqueObject.Reset();
					if (SceneManager.GetActiveScene().buildIndex != 0)
					{
						UnityEngine.Object.FindObjectsOfType<SceneSwitchBehaviour>(true).FirstOrDefault(ssb => ssb.SceneName == "Menu")?.Switch();
					}
					if (GameSettings.LocalSettings != null)
					{
						GameSettings.ApplyLocalSettings();
					}
					GameSettings.RegenerateSettings();
				});

				LobbyManager.OnLobbyJoin.AddListener(delegate
				{
					GameSettings.SaveLocalSettings();
					GameSettings.DeactivateSettingTemplates();
				});

				LobbyManager.OnHostChanged.AddListener(delegate
				{
					if (SceneManager.GetActiveScene().buildIndex == 1 && LobbyManager.LobbyIsExists)
					{
						RefreshInGameHostUI();
					}
				});

				SceneManager.sceneLoaded += delegate(Scene scene, LoadSceneMode mode)
				{
					if (scene.buildIndex == 1)
					{
						DumpCatalogOnce();
						if (LobbyManager.LobbyIsExists)
						{
							if (!LobbyManager.IsAllLoaded)
							{
								WaitLoadingScreen.Show(true);
							}
							new GameObject("Sync", new Type[]
							{
								typeof(TimeSync),
								typeof(PowersSync),
								typeof(ResizeHandlesSync),
								typeof(ContraptionOutlineVisualizer)
							}).AddComponent<DelayedAction>().action = delegate
							{
								Packet packet = new Packet(PacketType.MemberLoad);
								packet.WritePlayerId(LobbyManager.MyPlayerId);
								packet.SendToEveryone(0);
							};

							GameObject quitBtn = GameObject.Find("Pause screen/Main/Menu/Quit");
							if (quitBtn != null)
							{
								quitBtn.GetComponent<Button>().onClick.AddListener(delegate
								{
									LobbyManager.SetMapRunning(false);
								});
							}
							GameObject restartBtn = GameObject.Find("Pause screen/Main/Menu/Restart");
							if (restartBtn != null)
							{
								restartBtn.GetComponent<Button>().onClick.AddListener(delegate
								{
									if (LobbyManager.IsHost)
									{
										LobbyManager.LoadedMembers.Clear();
										new Packet(PacketType.Restart).SendToEveryone(0);
									}
								});
							}

							RefreshInGameHostUI();

							if (ToolLibrary.Instance != null && ToolLibrary.Instance.Powers.Count > 4)
							{
								ToolLibrary.Instance.Powers.RemoveAt(3);
								ToolLibrary.Instance.Powers.RemoveAt(3);
							}
							return;
						}
					}
					else
					{
						if (LobbyManager.LobbyIsExists)
						{
							LobbyUI.SetupMainMenu();
							if (LobbyManager.IsHost)
							{
								LobbyManager.SetMapRunning(false);
							}
							else if (LobbyManager.MapIsRunning)
							{
								LobbyManager.LeaveLobby();
							}
						}
						SyncCore.ResetSceneState();
						UniqueObject.Reset();
						LobbyManager.LoadedMembers.Clear();
					}
				};

				LobbyManager.OnMemberLoadedAll.AddListener(delegate
				{
					WaitLoadingScreen.Hide();
					if (LobbyManager.IsHost)
					{
						GameSettings.SendPacket();
					}
				});

				Entrypoint.IsLoad = true;
				return;
			}
			PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message("Failed to patch!", text, null, null));
		}

		private static void RefreshInGameHostUI()
		{
			GameObject env = GameObject.Find("Canvas/Catalog/settings/map settings/Environment");
			if (env != null) env.SetActive(LobbyManager.IsHost);

			GameObject restart = GameObject.Find("Pause screen/Main/Menu/Restart");
			if (restart != null) restart.SetActive(LobbyManager.IsHost);

			GameObject chooseMap = GameObject.Find("Pause screen/Main/Menu/Choose Map");
			if (chooseMap != null) chooseMap.SetActive(LobbyManager.IsHost);
		}

		internal static void DumpCatalogFromInstance(CatalogBehaviour catalog)
		{
			try
			{
				var all = new List<SpawnableAsset>();
				if (catalog != null && catalog.Catalog != null && catalog.Catalog.Items != null)
				{
					all.AddRange(catalog.Catalog.Items);
				}
				SpawnableAsset[] res = Resources.FindObjectsOfTypeAll<SpawnableAsset>();
				if (res != null)
				{
					all.AddRange(res);
				}
				if (all.Count == 0) return;

				var items = new List<object>();
				var seen = new HashSet<string>(StringComparer.Ordinal);
				foreach (SpawnableAsset asset in all)
				{
					if (asset == null || string.IsNullOrEmpty(asset.name) || !seen.Add(asset.name)) continue;
					items.Add(new
					{
						name = asset.name,
						category = asset.Category != null ? asset.Category.name : string.Empty,
						description = asset.Description ?? string.Empty
					});
				}
				if (items.Count == 0) return;

				string json = JsonConvert.SerializeObject(items, Formatting.Indented);
				string outPath = Path.Combine(Application.persistentDataPath, "PPGT_catalog.json");
				File.WriteAllText(outPath, json);
				CatalogDumped = true;
				ModUtils.Log("Dumped {0} catalog items (incl. mods) to {1}", items.Count, outPath);
			}
			catch (Exception ex)
			{
				ModUtils.Log("Catalog dump failed: {0}", ex.Message);
			}
		}

		private static void DumpCatalogOnce()
		{
			if (CatalogDumped) return;
			DumpCatalogFromInstance(CatalogBehaviour.Main);
		}
	}
}
