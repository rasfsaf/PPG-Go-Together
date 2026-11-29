using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PPGT.UI
{
	internal static class ChatUI
	{
		internal static bool IsTyping { get; private set; }

		private const int MaxMessages = 20;
		private static readonly Queue<string> Messages = new Queue<string>();

		private static GameObject WindowRoot;
		private static TextMeshProUGUI LogText;
		private static TMP_InputField InputField;

		private static GameObject BadgeRoot;
		private static TextMeshProUGUI BadgeText;
		private static bool HasUnread;
		private static int UnreadCount;

		internal static void Initialize()
		{
			// 1. Compact CHAT pill in bottom-right (left of the right Tools bar)
			ValueTuple<UIButton, TextMeshProUGUI> badgeTuple = UIBuilder.CreateButton("CHAT", new Vector2(96f, 32f), Vector2.zero, Anchor.BottomRight);
			UIButton badgeBtn = badgeTuple.Item1;
			BadgeRoot = badgeBtn.gameObject;
			BadgeRoot.name = "PPGT_ChatBadge";
			RectTransform badgeRect = badgeBtn.RectTransform;
			badgeRect.pivot = new Vector2(1f, 0f);
			badgeRect.anchoredPosition = new Vector2(-86f, 20f);
			badgeBtn.ColorScheme = new ColorScheme(
				new Color(0.078f, 0.086f, 0.110f, 0.90f),
				new Color(0.145f, 0.165f, 0.212f, 0.96f),
				new Color(0.055f, 0.062f, 0.082f, 0.96f));
			badgeBtn.OnPress.AddListener(OpenChat);

			BadgeText = badgeTuple.Item2;
			BadgeText.fontSize = 13f;
			BadgeText.fontStyle = FontStyles.Bold;
			BadgeText.alignment = TextAlignmentOptions.Center;
			BadgeText.color = new Color(0.86f, 0.88f, 0.92f, 1f);

			// 2. Compact, clean chat window (shown on T or clicking CHAT)
			Image winImg = UIBuilder.CreatePanel(new Vector2(420f, 300f), Vector2.zero, Anchor.BottomRight);
			WindowRoot = winImg.gameObject;
			WindowRoot.name = "PPGT_ChatWindow";
			RectTransform winRect = winImg.rectTransform;
			winRect.pivot = new Vector2(1f, 0f);
			winRect.anchoredPosition = new Vector2(-86f, 60f);
			winImg.color = new Color(0.071f, 0.078f, 0.102f, 0.94f);

			TextMeshProUGUI header = UIBuilder.CreateText("<b>Chat</b>  <color=#8E96A8><size=12>Enter: send • Esc: close</size></color>", new Vector2(392f, 24f), Anchor.TopCenter);
			header.transform.SetParent(WindowRoot.transform, false);
			header.rectTransform.pivot = new Vector2(0.5f, 1f);
			header.rectTransform.anchoredPosition = new Vector2(0f, -10f);
			header.richText = true;
			header.fontSize = 14f;
			header.alignment = TextAlignmentOptions.Left;
			header.color = Color.white;

			LogText = UIBuilder.CreateText("<i><color=#6E7687>No messages yet...</color></i>", new Vector2(392f, 208f), Anchor.TopCenter);
			LogText.transform.SetParent(WindowRoot.transform, false);
			LogText.rectTransform.pivot = new Vector2(0.5f, 1f);
			LogText.rectTransform.anchoredPosition = new Vector2(0f, -38f);
			LogText.richText = true;
			LogText.fontSize = 14f;
			LogText.lineSpacing = 4f;
			LogText.alignment = TextAlignmentOptions.BottomLeft;
			LogText.enableWordWrapping = true;
			LogText.overflowMode = TextOverflowModes.Truncate;
			LogText.color = new Color(0.92f, 0.93f, 0.95f, 1f);

			InputField = UIBuilder.CreateInputField(new Vector2(392f, 34f), Vector2.zero, Anchor.BottomCenter);
			InputField.transform.SetParent(WindowRoot.transform, false);
			RectTransform inRect = InputField.GetComponent<RectTransform>();
			inRect.pivot = new Vector2(0.5f, 0f);
			inRect.anchoredPosition = new Vector2(0f, 12f);
			Image inBg = InputField.GetComponent<Image>();
			if (inBg != null)
			{
				inBg.color = new Color(0.133f, 0.149f, 0.188f, 1f);
				inBg.CrossFadeColor(new Color(0.133f, 0.149f, 0.188f, 1f), 0f, true, true);
			}
			ColorBlock cb = InputField.colors;
			cb.normalColor = new Color(0.133f, 0.149f, 0.188f, 1f);
			cb.highlightedColor = new Color(0.165f, 0.184f, 0.235f, 1f);
			cb.selectedColor = new Color(0.180f, 0.204f, 0.259f, 1f);
			cb.pressedColor = new Color(0.110f, 0.125f, 0.160f, 1f);
			InputField.colors = cb;
			InputField.characterLimit = 300;
			InputField.lineType = TMP_InputField.LineType.SingleLine;
			InputField.textComponent.fontSize = 14f;
			InputField.textComponent.color = Color.white;
			InputField.caretColor = Color.white;
			TextMeshProUGUI placeholder = InputField.placeholder as TextMeshProUGUI;
			if (placeholder != null)
			{
				placeholder.text = "Message...";
				placeholder.fontSize = 13f;
				placeholder.color = new Color(0.55f, 0.58f, 0.66f, 1f);
			}

			GameObject hostObj = new GameObject("PPGT_ChatController");
			UnityEngine.Object.DontDestroyOnLoad(hostObj);
			hostObj.AddComponent<ChatBehaviour>();

			WindowRoot.SetActive(false);
			BadgeRoot.SetActive(false);

			LobbyManager.OnLobbyJoin.AddListener(delegate
			{
				Messages.Clear();
				HasUnread = false;
				UnreadCount = 0;
				RefreshLog();
				UpdateVisibility();
			});

			LobbyManager.OnLobbyLeave.AddListener(delegate
			{
				CloseChat();
				Messages.Clear();
				HasUnread = false;
				UnreadCount = 0;
				if (WindowRoot != null) WindowRoot.SetActive(false);
				if (BadgeRoot != null) BadgeRoot.SetActive(false);
			});

			SceneManager.sceneLoaded += delegate
			{
				CloseChat();
				UpdateVisibility();
			};
		}

		internal static void AddMessage(uint senderId, string senderName, string text)
		{
			if (string.IsNullOrWhiteSpace(text)) return;

			Color c = LobbyManager.GetColor(senderId);
			string hex = ColorUtility.ToHtmlStringRGB(c);
			string safeName = EscapeRichText(string.IsNullOrWhiteSpace(senderName) ? LobbyManager.GetName(senderId) : senderName);
			string safeText = EscapeRichText(text.Trim());

			string line = string.Format("<color=#{0}><b>{1}</b></color>: {2}", hex, safeName, safeText);
			Messages.Enqueue(line);
			while (Messages.Count > MaxMessages)
			{
				Messages.Dequeue();
			}

			if (!IsTyping)
			{
				HasUnread = true;
				UnreadCount++;
			}

			RefreshLog();
			UpdateVisibility();
		}

		private static string EscapeRichText(string s)
		{
			return s.Replace("<", "&lt;").Replace(">", "&gt;");
		}

		private static void RefreshLog()
		{
			if (LogText == null) return;
			LogText.text = Messages.Count == 0
				? "<i><color=#6E7687>No messages yet...</color></i>"
				: string.Join("\n", Messages.ToArray());
		}

		private static void UpdateVisibility()
		{
			bool inGameLobby = LobbyManager.LobbyIsExists && SceneManager.GetActiveScene().buildIndex == 1;
			if (!inGameLobby)
			{
				if (WindowRoot != null) WindowRoot.SetActive(false);
				if (BadgeRoot != null) BadgeRoot.SetActive(false);
				return;
			}

			if (WindowRoot != null) WindowRoot.SetActive(IsTyping);
			if (BadgeRoot != null) BadgeRoot.SetActive(!IsTyping);
			if (BadgeText != null)
			{
				if (HasUnread && UnreadCount > 0)
				{
					BadgeText.text = string.Format("CHAT ({0})", UnreadCount > 9 ? "9+" : UnreadCount.ToString());
					BadgeText.color = new Color(0.98f, 0.68f, 0.33f, 1f);
				}
				else
				{
					BadgeText.text = "CHAT";
					BadgeText.color = new Color(0.86f, 0.88f, 0.92f, 0.9f);
				}
			}
		}

		private static void OpenChat()
		{
			if (WindowRoot == null || InputField == null || IsTyping) return;
			IsTyping = true;
			HasUnread = false;
			UnreadCount = 0;
			UpdateVisibility();

			InputField.text = string.Empty;
			if (EventSystem.current != null)
			{
				EventSystem.current.SetSelectedGameObject(InputField.gameObject);
			}
			InputField.Select();
			InputField.ActivateInputField();
		}

		private static void CloseChat()
		{
			if (InputField != null)
			{
				InputField.DeactivateInputField();
			}
			if (EventSystem.current != null && InputField != null && EventSystem.current.currentSelectedGameObject == InputField.gameObject)
			{
				EventSystem.current.SetSelectedGameObject(null);
			}
			IsTyping = false;
			UpdateVisibility();
		}

		private static void SubmitCurrentInput()
		{
			if (InputField == null) return;
			string text = (InputField.text ?? string.Empty).Trim();
			if (string.IsNullOrEmpty(text))
			{
				CloseChat();
				return;
			}

			if (LobbyManager.LobbyIsExists)
			{
				Packet pkt = new Packet(PacketType.ChatMessage);
				pkt.WritePlayerId(LobbyManager.MyPlayerId);
				pkt.Write(LobbyManager.MyNickname);
				pkt.Write(text);
				pkt.SendToEveryone(0);

				AddMessage(LobbyManager.MyPlayerId, LobbyManager.MyNickname, text);
			}

			InputField.text = string.Empty;
			if (EventSystem.current != null)
			{
				EventSystem.current.SetSelectedGameObject(InputField.gameObject);
			}
			InputField.Select();
			InputField.ActivateInputField();
		}

		private class ChatBehaviour : MonoBehaviour
		{
			private void Update()
			{
				if (!LobbyManager.LobbyIsExists || SceneManager.GetActiveScene().buildIndex != 1)
				{
					if (IsTyping) CloseChat();
					return;
				}

				if (IsTyping)
				{
					if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
					{
						SubmitCurrentInput();
						return;
					}
					if (Input.GetKeyDown(KeyCode.Escape))
					{
						CloseChat();
						return;
					}
					return;
				}

				bool canOpen = !global::DialogBox.IsAnyDialogboxOpen && !PPGT.UI.DialogBox.IsAnyOpen && !Global.ActiveUiBlock && !TriggerEditorBehaviour.IsBeingEdited && !Global.main.GetPausedMenu();
				if (canOpen && Input.GetKeyDown(KeyCode.T))
				{
					OpenChat();
				}
			}
		}
	}
}
