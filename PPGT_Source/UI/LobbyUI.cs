using System;
using PPGT.LobbySystem;
using PPGT.Network;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PPGT.UI
{
	internal static class LobbyUI
	{
		internal static void Initialize()
		{
			// 1. Compact Main Menu Card (BottomCenter)
			Image menuCardImg = UIBuilder.CreatePanel(new Vector2(276f, 172f), new Vector2(0f, 24f), Anchor.BottomCenter);
			menuCardImg.rectTransform.pivot = new Vector2(0.5f, 0f);
			menuCardImg.color = new Color(0.078f, 0.086f, 0.110f, 0.92f);
			MenuCard = menuCardImg.gameObject;
			MenuCard.name = "PPGT_MenuCard";

			TextMeshProUGUI titleText = UIBuilder.CreateText(
				string.Format("<b>GO TOGETHER</b>  <color=#8E96A8><size=11>v{0}</size></color>", Entrypoint.ModVersion ?? "2.0.0"),
				new Vector2(248f, 22f),
				Anchor.TopCenter);
			titleText.transform.SetParent(MenuCard.transform, false);
			titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
			titleText.rectTransform.anchoredPosition = new Vector2(0f, -10f);
			titleText.richText = true;
			titleText.fontSize = 14f;
			titleText.alignment = TextAlignmentOptions.Center;
			titleText.color = new Color(0.92f, 0.93f, 0.95f, 1f);

			TMP_InputField nicknameInput = UIBuilder.CreateInputField(new Vector2(248f, 32f), new Vector2(0f, -38f), Anchor.TopCenter);
			nicknameInput.transform.SetParent(MenuCard.transform, false);
			RectTransform nickRect = nicknameInput.GetComponent<RectTransform>();
			nickRect.pivot = new Vector2(0.5f, 1f);
			nickRect.anchoredPosition = new Vector2(0f, -38f);
			Image nickBg = nicknameInput.GetComponent<Image>();
			if (nickBg != null)
			{
				nickBg.color = new Color(0.133f, 0.149f, 0.188f, 1f);
			}
			ColorBlock nickColors = nicknameInput.colors;
			nickColors.normalColor = new Color(0.133f, 0.149f, 0.188f, 1f);
			nickColors.highlightedColor = new Color(0.165f, 0.184f, 0.235f, 1f);
			nickColors.selectedColor = new Color(0.180f, 0.204f, 0.259f, 1f);
			nickColors.pressedColor = new Color(0.110f, 0.125f, 0.160f, 1f);
			nicknameInput.colors = nickColors;
			nicknameInput.characterLimit = 24;
			nicknameInput.lineType = TMP_InputField.LineType.SingleLine;
			nicknameInput.textComponent.fontSize = 14f;
			nicknameInput.textComponent.color = new Color(0.92f, 0.93f, 0.95f, 1f);
			nicknameInput.textComponent.alignment = TextAlignmentOptions.Center;
			nicknameInput.caretColor = Color.white;
			TextMeshProUGUI nickPlaceholder = nicknameInput.placeholder as TextMeshProUGUI;
			if (nickPlaceholder != null)
			{
				nickPlaceholder.text = "Nickname...";
				nickPlaceholder.fontSize = 13f;
				nickPlaceholder.color = new Color(0.55f, 0.58f, 0.66f, 1f);
				nickPlaceholder.alignment = TextAlignmentOptions.Center;
			}
			nicknameInput.SetTextWithoutNotify(LobbyManager.GetSavedNickname());
			nicknameInput.onEndEdit.AddListener(delegate(string val)
			{
				LobbyManager.SaveNickname(val);
				nicknameInput.SetTextWithoutNotify(LobbyManager.MyNickname);
			});

			TMP_InputField serverInput = UIBuilder.CreateInputField(new Vector2(248f, 32f), new Vector2(0f, -76f), Anchor.TopCenter);
			serverInput.transform.SetParent(MenuCard.transform, false);
			RectTransform srvRect = serverInput.GetComponent<RectTransform>();
			srvRect.pivot = new Vector2(0.5f, 1f);
			srvRect.anchoredPosition = new Vector2(0f, -76f);
			Image srvBg = serverInput.GetComponent<Image>();
			if (srvBg != null)
			{
				srvBg.color = new Color(0.133f, 0.149f, 0.188f, 1f);
			}
			serverInput.colors = nickColors;
			serverInput.characterLimit = 64;
			serverInput.lineType = TMP_InputField.LineType.SingleLine;
			serverInput.textComponent.fontSize = 13f;
			serverInput.textComponent.color = new Color(0.92f, 0.93f, 0.95f, 1f);
			serverInput.textComponent.alignment = TextAlignmentOptions.Center;
			serverInput.caretColor = Color.white;
			TextMeshProUGUI srvPlaceholder = serverInput.placeholder as TextMeshProUGUI;
			if (srvPlaceholder != null)
			{
				srvPlaceholder.text = "Server (ip:port)...";
				srvPlaceholder.fontSize = 12f;
				srvPlaceholder.color = new Color(0.55f, 0.58f, 0.66f, 1f);
				srvPlaceholder.alignment = TextAlignmentOptions.Center;
			}
			serverInput.SetTextWithoutNotify(LobbyManager.GetSavedServerAddress());
			serverInput.onEndEdit.AddListener(delegate(string val)
			{
				LobbyManager.SaveServerAddress(val);
				serverInput.SetTextWithoutNotify(LobbyManager.ServerAddress);
			});

			ValueTuple<UIButton, TextMeshProUGUI> quickPlayButton = UIBuilder.CreateButton("Play Together", new Vector2(248f, 38f), new Vector2(0f, 14f), Anchor.BottomCenter);
			quickPlayButton.Item1.transform.SetParent(MenuCard.transform, false);
			quickPlayButton.Item1.RectTransform.pivot = new Vector2(0.5f, 0f);
			quickPlayButton.Item1.RectTransform.anchoredPosition = new Vector2(0f, 14f);
			quickPlayButton.Item1.ColorScheme = new ColorScheme(
				new Color(0.169f, 0.424f, 0.690f, 1f),
				new Color(0.200f, 0.502f, 0.808f, 1f),
				new Color(0.137f, 0.345f, 0.569f, 1f));
			quickPlayButton.Item2.fontSize = 14f;
			quickPlayButton.Item2.fontStyle = FontStyles.Bold;
			quickPlayButton.Item2.color = Color.white;

			Image quickIcon = UIBuilder.CreateImage(ModResources.GetSprite("Loading"), new Vector2(24f, 24f), Vector2.zero);
			quickIcon.color = Color.white;
			quickIcon.gameObject.AddComponent<Rotating>();
			quickIcon.transform.SetParent(quickPlayButton.Item1.transform, false);
			quickIcon.transform.localPosition = Vector3.zero;
			quickIcon.gameObject.SetActive(false);

			quickPlayButton.Item1.OnPress.AddListener(delegate
			{
				LobbyManager.SaveNickname(nicknameInput.text);
				nicknameInput.SetTextWithoutNotify(LobbyManager.MyNickname);
				LobbyManager.SaveServerAddress(serverInput.text);
				serverInput.SetTextWithoutNotify(LobbyManager.ServerAddress);
				quickPlayButton.Item2.gameObject.SetActive(false);
				quickIcon.gameObject.SetActive(true);
				quickPlayButton.Item1.Interactable = false;
				LobbyManager.QuickPlay(LobbyManager.ServerAddress);
			});

			// 2. Compact Lobby Bar (BottomCenter, active when in a room)
			Image panelImg = UIBuilder.CreatePanel(new Vector2(80f, 60f), new Vector2(0f, 20f), Anchor.BottomCenter);
			panelImg.rectTransform.pivot = new Vector2(0.5f, 0f);
			panelImg.color = new Color(0.078f, 0.086f, 0.110f, 0.90f);
			Panel = panelImg.gameObject;
			Panel.name = "PPGT_LobbyBar";
			Panel.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			HorizontalLayoutGroup layout = Panel.AddComponent<HorizontalLayoutGroup>();
			layout.childAlignment = TextAnchor.MiddleCenter;
			layout.childForceExpandWidth = false;
			layout.childForceExpandHeight = false;
			layout.childControlWidth = false;
			layout.childControlHeight = false;
			layout.padding = new RectOffset { bottom = 8, top = 8, left = 12, right = 12 };
			layout.spacing = 8f;
			Panel.SetActive(false);

			StatusText = UIBuilder.CreateText("<b>MAIN</b>\n<color=#9AA1B2>-- ms</color>", new Vector2(76f, 38f), Anchor.MiddleCenter);
			StatusText.transform.SetParent(Panel.transform, false);
			StatusText.richText = true;
			StatusText.fontSize = 12f;
			StatusText.alignment = TextAlignmentOptions.Center;
			StatusText.color = Theme.Current.colorE;
			Panel.AddComponent<LobbyStatusBehaviour>();

			CreateDivider(Panel.transform);

			// MemberButton Prefab (44x44)
			UIButton memberBtnPrefab = UIBuilder.CreateButton(new Vector2(44f, 44f), Vector2.zero);
			memberBtnPrefab.gameObject.SetActive(false);
			Image memberIcon = UIBuilder.CreateImage(new Vector2(28f, 28f), Vector2.zero);
			memberIcon.transform.SetParent(memberBtnPrefab.transform, false);
			AnimatedIcon animatedMemberIcon = memberBtnPrefab.gameObject.AddComponent<AnimatedIcon>();
			animatedMemberIcon.icon = memberIcon.rectTransform;
			animatedMemberIcon.button = memberBtnPrefab;
			TooltipTrigger memberTooltip = memberBtnPrefab.gameObject.AddComponent<TooltipTrigger>();
			memberTooltip.position = new Vector3(0f, 38f);
			Image loadingIcon = UIBuilder.CreateImage(new Vector2(28f, 28f), Vector2.zero);
			loadingIcon.transform.SetParent(memberBtnPrefab.transform, false);
			loadingIcon.sprite = ModResources.GetSprite("Loading");
			loadingIcon.gameObject.AddComponent<Rotating>();

			MemberButtonPrefab = memberBtnPrefab.gameObject.AddComponent<MemberButton>();
			MemberButtonPrefab.button = memberBtnPrefab;
			MemberButtonPrefab.icon = memberIcon;
			MemberButtonPrefab.tooltipTrigger = memberTooltip;
			MemberButtonPrefab.initializing = loadingIcon.gameObject;

			Image indicator = UIBuilder.CreateImage(Vector2.zero, Vector2.zero, Anchor.BottomStretch);
			indicator.transform.SetParent(memberBtnPrefab.transform, false);
			indicator.rectTransform.anchoredPosition = new Vector2(0f, -6f);
			indicator.rectTransform.sizeDelta = new Vector2(4f, 3f);
			MemberButtonPrefab.indicator = indicator;

			Image hostBadge = UIBuilder.CreateImage(ModResources.GetSprite("Host"), new Vector2(16f, 16f), Vector2.zero, Anchor.TopLeft);
			hostBadge.color = new Color(1f, 0.83f, 0.22f);
			hostBadge.transform.SetParent(memberBtnPrefab.RectTransform, false);
			hostBadge.rectTransform.anchoredPosition = new Vector2(9f, -9f);
			MemberButtonPrefab.hostIcon = hostBadge.gameObject;

			MemberButtons = new MemberButton[12];
			for (ushort i = 0; i < 12; i++)
			{
				MemberButton mb = UnityEngine.Object.Instantiate(MemberButtonPrefab, Panel.transform);
				mb.indicator.color = LobbyManager.Colors[i];
				MemberButtons[i] = mb;
			}

			CreateDivider(Panel.transform);

			// Settings Button (44x44)
			UIButton settingsBtn = UIBuilder.CreateButton(new Vector2(44f, 44f), Vector2.zero);
			settingsBtn.transform.SetParent(Panel.transform, false);
			settingsBtn.ColorScheme = new ColorScheme(Theme.Current.colorB, Theme.Current.colorC, Theme.Current.colorD);
			Image settingsImg = UIBuilder.CreateImage(new Vector2(28f, 28f), Vector2.zero);
			settingsImg.sprite = ModResources.GetSprite("Settings");
			settingsImg.color = Theme.Current.colorE;
			settingsImg.transform.SetParent(settingsBtn.transform, false);
			AnimatedIcon settingsAnim = settingsBtn.gameObject.AddComponent<AnimatedIcon>();
			settingsAnim.icon = settingsImg.rectTransform;
			settingsAnim.button = settingsBtn;
			TooltipTrigger settingsTip = settingsBtn.gameObject.AddComponent<TooltipTrigger>();
			settingsTip.message = "Room Settings";
			settingsTip.position = new Vector3(0f, 38f);

			settingsBtn.OnPress.AddListener(OpenSettingsDialog);

			// Leave Button (44x44)
			UIButton leaveBtn = UIBuilder.CreateButton(new Vector2(44f, 44f), Vector2.zero);
			leaveBtn.transform.SetParent(Panel.transform, false);
			leaveBtn.ColorScheme = new ColorScheme(
				Theme.Current.colorB,
				new Color(0.45f, 0.16f, 0.18f, 1f),
				new Color(0.35f, 0.12f, 0.14f, 1f));
			leaveBtn.OnPress.AddListener(new UnityAction(LobbyManager.LeaveLobby));
			Image leaveImg = UIBuilder.CreateImage(new Vector2(28f, 28f), Vector2.zero);
			leaveImg.sprite = ModResources.GetSprite("Leave");
			leaveImg.color = new Color(0.95f, 0.45f, 0.45f, 1f);
			leaveImg.transform.SetParent(leaveBtn.transform, false);
			AnimatedIcon leaveAnim = leaveBtn.gameObject.AddComponent<AnimatedIcon>();
			leaveAnim.icon = leaveImg.rectTransform;
			leaveAnim.button = leaveBtn;
			TooltipTrigger leaveTip = leaveBtn.gameObject.AddComponent<TooltipTrigger>();
			leaveTip.message = "Leave Room";
			leaveTip.position = new Vector3(0f, 38f);

			SceneManager.sceneLoaded += delegate(Scene scene, LoadSceneMode mode)
			{
				if (!LobbyManager.LobbyIsExists)
				{
					MenuCard.SetActive(scene.buildIndex == 0);
				}
			};

			Action resetMenuButtons = delegate
			{
				quickPlayButton.Item2.gameObject.SetActive(true);
				quickIcon.gameObject.SetActive(false);
				quickPlayButton.Item1.Interactable = true;
				bool isMenu = SceneManager.GetActiveScene().buildIndex == 0;
				MenuCard.SetActive(isMenu);
				Panel.SetActive(false);
				SetupMainMenu();
			};

			LobbyManager.OnLobbyCreationFail.AddListener(delegate(string msg)
			{
				resetMenuButtons();
				PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message("Failed to connect!", msg, null, null));
			});
			LobbyManager.OnLobbyJoin.AddListener(delegate
			{
				quickPlayButton.Item2.gameObject.SetActive(true);
				quickIcon.gameObject.SetActive(false);
				quickPlayButton.Item1.Interactable = true;
				MenuCard.SetActive(false);
				Panel.SetActive(true);
				RefreshMemberButtons();
				RefreshStatusText();
				SetupMainMenu();
			});
			LobbyManager.OnLobbyJoinFail.AddListener(delegate(string message)
			{
				resetMenuButtons();
				PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message("Failed to join room!", message, null, null));
			});
			LobbyManager.OnLobbyLeave.AddListener(delegate
			{
				resetMenuButtons();
			});
			LobbyManager.OnMemberJoin.AddListener(delegate
			{
				RefreshMemberButtons();
			});
			LobbyManager.OnMemberLeave.AddListener(delegate
			{
				RefreshMemberButtons();
			});
			LobbyManager.OnHostChanged.AddListener(delegate
			{
				RefreshMemberButtons();
				SetupMainMenu();
			});
			LobbyManager.OnMemberProfileChanged.AddListener(delegate
			{
				RefreshMemberButtons();
			});

			Panel.AddComponent<AnimatedPanel>();
			MenuCard.AddComponent<AnimatedPanel>();
		}

		private static void OpenSettingsDialog()
		{
			const float rowWidth = 720f;
			ValueTuple<UIButton, TextMeshProUGUI> copyCodeBtn = UIBuilder.CreateButton("Copy Room Code (" + LobbyManager.RoomCode + ")", new Vector2(rowWidth, 34f), Vector2.zero);
			copyCodeBtn.Item1.ColorScheme = new ColorScheme(
				new Color(0.169f, 0.424f, 0.690f, 1f),
				new Color(0.200f, 0.502f, 0.808f, 1f),
				new Color(0.137f, 0.345f, 0.569f, 1f));
			copyCodeBtn.Item2.fontSize = 14f;
			copyCodeBtn.Item2.fontStyle = FontStyles.Bold;
			copyCodeBtn.Item2.color = Color.white;
			copyCodeBtn.Item1.OnPress.AddListener(delegate
			{
				GUIUtility.systemCopyBuffer = LobbyManager.RoomCode;
				copyCodeBtn.Item2.text = "COPIED: " + LobbyManager.RoomCode;
			});

			RectTransform permHdr = CreateSectionHeader("PERMISSIONS", rowWidth);
			RectTransform rowCursors = CreateToggleRow("Show player cursors", Settings.ShowCursors, LobbyManager.IsHost, rowWidth, out UIToggle showCursorsToggle);
			RectTransform rowSpawn = CreateToggleRow("Clients can spawn objects", Settings.CanSpawnObjects, LobbyManager.IsHost, rowWidth, out UIToggle canSpawnToggle);
			RectTransform rowDrag = CreateToggleRow("Clients can drag objects", Settings.CanDragObjects, LobbyManager.IsHost, rowWidth, out UIToggle canDragToggle);
			RectTransform rowTime = CreateToggleRow("Clients can pause & slow-mo", Settings.CanTogglePauseAndSlowmotion, LobbyManager.IsHost, rowWidth, out UIToggle canTimeToggle);

			RectTransform rateHdr = CreateSectionHeader("SYNC RATE (PACKETS / SEC)", rowWidth);
			RectTransform rowObjRate = CreateRateRow("Objects (position & rotation)", Settings.ObjectsPacketPerSec, LobbyManager.IsHost, rowWidth, out TMP_InputField objectsRate);
			RectTransform rowPropRate = CreateRateRow("Physics properties (temp & charge)", Settings.PropertiesPacketPerSec, LobbyManager.IsHost, rowWidth, out TMP_InputField propsRate);
			RectTransform rowEntRate = CreateRateRow("Entities (health & limbs)", Settings.EntitiesPacketPerSec, LobbyManager.IsHost, rowWidth, out TMP_InputField entitiesRate);

			UnityAction onConfirm = null;
			if (LobbyManager.IsHost)
			{
				onConfirm = delegate
				{
					Settings.Apply(
						showCursorsToggle.IsOn,
						canSpawnToggle.IsOn,
						canDragToggle.IsOn,
						canTimeToggle.IsOn,
						ushort.Parse(objectsRate.text),
						ushort.Parse(propsRate.text),
						ushort.Parse(entitiesRate.text));
					Settings.Save();
					Settings.SendPacketToEveryone();
				};
			}

			PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message(
				"Room Settings",
				string.Format("<color=#8E96A8>Server:</color> {0}  <color=#8E96A8>|</color>  <color=#8E96A8>Role:</color> {1}",
					LobbyManager.ServerAddress,
					LobbyManager.IsHost ? "<color=#68D391>Host</color>" : "Client (read-only)"),
				new RectTransform[]
				{
					copyCodeBtn.Item1.RectTransform,
					permHdr,
					rowCursors,
					rowSpawn,
					rowDrag,
					rowTime,
					rateHdr,
					rowObjRate,
					rowPropRate,
					rowEntRate
				},
				onConfirm));
		}

		private static RectTransform CreateSectionHeader(string title, float rowWidth)
		{
			Image container = UIBuilder.CreatePanel(new Vector2(rowWidth, 20f), Vector2.zero);
			container.color = Color.clear;
			container.raycastTarget = false;
			HorizontalLayoutGroup hlg = container.gameObject.AddComponent<HorizontalLayoutGroup>();
			hlg.padding = new RectOffset { left = 4, right = 4, top = 4, bottom = 0 };
			hlg.childAlignment = TextAnchor.LowerLeft;
			hlg.childControlWidth = true;
			hlg.childControlHeight = true;
			hlg.childForceExpandWidth = true;
			hlg.childForceExpandHeight = true;

			TextMeshProUGUI hdr = UIBuilder.CreateText(title, new Vector2(rowWidth - 8f, 16f));
			hdr.transform.SetParent(container.transform, false);
			hdr.transform.localScale = Vector3.one;
			hdr.fontSize = 11f;
			hdr.fontStyle = FontStyles.Bold;
			hdr.alignment = TextAlignmentOptions.BottomLeft;
			hdr.color = new Color(0.55f, 0.59f, 0.68f, 1f);
			return container.rectTransform;
		}

		private static RectTransform CreateSettingRow(string labelText, float rowWidth)
		{
			Image rowBg = UIBuilder.CreatePanel(new Vector2(rowWidth, 34f), Vector2.zero);
			rowBg.color = new Color(0.114f, 0.125f, 0.161f, 0.95f);
			HorizontalLayoutGroup hlg = rowBg.gameObject.AddComponent<HorizontalLayoutGroup>();
			hlg.padding = new RectOffset { left = 14, right = 14, top = 4, bottom = 4 };
			hlg.childAlignment = TextAnchor.MiddleLeft;
			hlg.childForceExpandWidth = false;
			hlg.childForceExpandHeight = false;
			hlg.childControlWidth = true;
			hlg.childControlHeight = false;
			hlg.spacing = 12f;

			TextMeshProUGUI label = UIBuilder.CreateText(labelText, new Vector2(rowWidth - 130f, 26f));
			label.transform.SetParent(rowBg.transform, false);
			label.transform.localScale = Vector3.one;
			label.fontSize = 14f;
			label.alignment = TextAlignmentOptions.MidlineLeft;
			label.overflowMode = TextOverflowModes.Ellipsis;
			label.color = new Color(0.92f, 0.93f, 0.95f, 1f);
			LayoutElement labelLe = label.gameObject.AddComponent<LayoutElement>();
			labelLe.flexibleWidth = 1f;
			labelLe.minWidth = 200f;
			return rowBg.rectTransform;
		}

		private static RectTransform CreateToggleRow(string labelText, bool initialValue, bool interactable, float rowWidth, out UIToggle toggle)
		{
			RectTransform row = CreateSettingRow(labelText, rowWidth);
			toggle = UIBuilder.CreateToggle(initialValue, new Vector2(24f, 24f), Vector2.zero);
			toggle.transform.SetParent(row, false);
			toggle.transform.localScale = Vector3.one;
			toggle.Interactable = interactable;
			LayoutElement le = toggle.gameObject.AddComponent<LayoutElement>();
			le.minWidth = 24f;
			le.preferredWidth = 24f;
			le.minHeight = 24f;
			le.preferredHeight = 24f;
			return row;
		}

		private static RectTransform CreateRateRow(string labelText, ushort initialValue, bool interactable, float rowWidth, out TMP_InputField input)
		{
			RectTransform row = CreateSettingRow(labelText, rowWidth);
			input = UIBuilder.CreateInputField(new Vector2(88f, 26f), Vector2.zero);
			input.transform.SetParent(row, false);
			input.transform.localScale = Vector3.one;
			LayoutElement le = input.gameObject.AddComponent<LayoutElement>();
			le.minWidth = 88f;
			le.preferredWidth = 88f;
			le.minHeight = 26f;
			le.preferredHeight = 26f;
			Image bg = input.GetComponent<Image>();
			if (bg != null) bg.color = Color.white;
			input.contentType = TMP_InputField.ContentType.IntegerNumber;
			input.textComponent.rectTransform.sizeDelta = Vector2.zero;
			input.textComponent.fontSize = 14f;
			input.textComponent.alignment = TextAlignmentOptions.Center;
			input.textComponent.color = Color.white;
			input.SetTextWithoutNotify(initialValue.ToString());
			input.interactable = interactable;
			TMP_InputField captured = input;
			input.onEndEdit.AddListener(delegate(string value)
			{
				ushort v;
				captured.SetTextWithoutNotify(ushort.TryParse(value, out v) ? Mathf.Clamp((int)v, 1, 120).ToString() : "1");
			});
			return row;
		}

		private static void CreateDivider(Transform parent)
		{
			Image div = UIBuilder.CreateImage(new Vector2(2f, 32f), Vector2.zero);
			div.color = new Color(0.22f, 0.25f, 0.32f, 0.85f);
			div.transform.SetParent(parent, false);
		}

		private static void RefreshStatusText()
		{
			if (StatusText == null || !LobbyManager.LobbyIsExists) return;
			int ping = NetworkClient.PingMs;
			string pingColor = ping < 70 ? "#68D391" : (ping < 140 ? "#F6AD55" : "#FC8181");
			string proto = NetworkClient.IsUdpActive ? "UDP" : "TCP";
			StatusText.text = string.Format("<b>{0}</b>\n<color={1}>{2} ms</color> <color=#8E96A8>{3}</color>",
				string.IsNullOrEmpty(LobbyManager.RoomCode) ? "ROOM" : LobbyManager.RoomCode,
				pingColor,
				ping,
				proto);
		}

		private static void RefreshMemberButtons()
		{
			if (LobbyManager.LobbyIsExists && LobbyManager.Members != null)
			{
				bool shownEmptyInvite = false;
				for (int i = 0; i < 12; i++)
				{
					bool inLimit = i < LobbyManager.MaxMembers;
					bool hasPlayer = inLimit && LobbyManager.Members[i].HasValue;
					bool showSlot = hasPlayer || (inLimit && !shownEmptyInvite);
					if (!hasPlayer && showSlot)
					{
						shownEmptyInvite = true;
					}

					MemberButtons[i].gameObject.SetActive(showSlot);
					if (showSlot)
					{
						uint? pid = hasPlayer ? new uint?(LobbyManager.Members[i].Value.PlayerId) : null;
						MemberButtons[i].Initialize(pid, i);
					}
				}
			}
		}

		internal static void SetupMainMenu()
		{
			if (SceneManager.GetActiveScene().buildIndex == 0)
			{
				bool canPlay = !LobbyManager.LobbyIsExists || LobbyManager.IsHost;
				GameObject gameObject = GameObject.Find("Canvas").transform.Find("Main").Find("Menu").Find("Play").gameObject;
				gameObject.GetComponent<Button>().interactable = canPlay;
				gameObject.GetComponent<TextMeshProUGUI>().text = (canPlay ? "play" : "waiting for host");
				if (!canPlay && UnityEngine.Object.FindObjectOfType<MenuController>().CurrentPage.name == "Map Selection")
				{
					MenuController.SetPage("Main");
				}
			}
		}

		private class LobbyStatusBehaviour : MonoBehaviour
		{
			private float _nextUpdate;

			private void Update()
			{
				if (!LobbyManager.LobbyIsExists) return;
				if (Time.unscaledTime >= _nextUpdate)
				{
					_nextUpdate = Time.unscaledTime + 0.5f;
					RefreshStatusText();
				}
			}
		}

		internal const float Width = 548.352f;
		internal const float Height = 22.848f;
		private static GameObject MenuCard;
		private static GameObject Panel;
		private static TextMeshProUGUI StatusText;
		private static MemberButton MemberButtonPrefab;
		private static MemberButton[] MemberButtons;
	}
}
