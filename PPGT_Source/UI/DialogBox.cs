using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PPGT.UI
{
	// Token: 0x02000019 RID: 25
	internal class DialogBox : MonoBehaviour
	{
		// Token: 0x17000015 RID: 21
		// (get) Token: 0x060000EA RID: 234 RVA: 0x00005EE0 File Offset: 0x000040E0
		internal static bool IsAnyOpen
		{
			get
			{
				return DialogBox.Count > 0U;
			}
		}

		// Token: 0x060000EB RID: 235 RVA: 0x00005EEA File Offset: 0x000040EA
		private void Awake()
		{
			DialogBox.Count += 1U;
		}

		// Token: 0x060000EC RID: 236 RVA: 0x00005EF8 File Offset: 0x000040F8
		private void Update()
		{
			this.m_Container.localScale = new Vector3(Mathf.Lerp(this.m_Container.localScale.x, this.m_IsOpen ? 1f : 0f, Time.unscaledDeltaTime * 25f), this.m_Container.localScale.x, 1f);
			this.m_Background.color = new Color(0f, 0f, 0f, 0.5f * this.m_Container.localScale.x);
			if (!this.m_IsOpen && this.m_Container.localScale.x < 0.01f)
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
			if (Input.GetKeyDown(KeyCode.Escape) && this.m_IsOpen)
			{
				this.Close();
			}
		}

		// Token: 0x060000ED RID: 237 RVA: 0x00005FD4 File Offset: 0x000041D4
		private void OnDestroy()
		{
			DialogBox.Count -= 1U;
		}

		// Token: 0x060000EE RID: 238 RVA: 0x00005FE4 File Offset: 0x000041E4
		internal static void Initialize()
		{
			GameObject gameObject = new GameObject("DialogBox");
			gameObject.transform.SetParent(RootCanvas.Transform);
			gameObject.SetActive(false);
			DialogBox dialogBox = gameObject.AddComponent<DialogBox>();
			dialogBox.m_Background = gameObject.AddComponent<Image>();
			dialogBox.m_Background.color = Color.clear;
			dialogBox.m_Background.rectTransform.sizeDelta = new Vector2((float)Screen.width, (float)Screen.height);
			dialogBox.m_Background.rectTransform.anchorMin = Anchor.StretchStretch[0];
			dialogBox.m_Background.rectTransform.anchorMax = Anchor.StretchStretch[1];
			GameObject gameObject2 = UIBuilder.CreatePanel(new Vector2(780f, 800f), Vector2.zero).gameObject;
			gameObject2.transform.SetParent(gameObject.transform);
			VerticalLayoutGroup verticalLayoutGroup = gameObject2.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
			verticalLayoutGroup.childForceExpandWidth = false;
			verticalLayoutGroup.childForceExpandHeight = false;
			verticalLayoutGroup.childControlWidth = false;
			verticalLayoutGroup.childControlHeight = false;
			verticalLayoutGroup.padding = new RectOffset
			{
				bottom = 20,
				top = 20,
				left = 24,
				right = 24
			};
			verticalLayoutGroup.spacing = 8f;
			ContentSizeFitter csf = gameObject2.AddComponent<ContentSizeFitter>();
			csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			dialogBox.m_Container = gameObject2.transform;
			dialogBox.m_TitleText = UIBuilder.CreateText(string.Empty, new Vector2(720f, 27f));
			dialogBox.m_TitleText.fontSize = 24f;
			dialogBox.m_TitleText.fontStyle = FontStyles.Bold;
			dialogBox.m_TitleText.transform.SetParent(gameObject2.transform);
			dialogBox.m_DetailsText = UIBuilder.CreateText(string.Empty, new Vector2(720f, 0f));
			dialogBox.m_DetailsText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			dialogBox.m_DetailsText.transform.SetParent(gameObject2.transform);
			GameObject gameObject3 = new GameObject("ButtonHolder");
			gameObject3.AddComponent<RectTransform>().sizeDelta = new Vector2(720f, 36f);
			gameObject3.transform.SetParent(gameObject2.transform);
			gameObject3.transform.localPosition = Vector2.zero;
			HorizontalLayoutGroup horizontalLayoutGroup = gameObject3.AddComponent<HorizontalLayoutGroup>();
			horizontalLayoutGroup.padding = new RectOffset
			{
				bottom = 0,
				top = 0,
				left = 16,
				right = 16
			};
			horizontalLayoutGroup.childForceExpandWidth = false;
			horizontalLayoutGroup.childForceExpandHeight = false;
			horizontalLayoutGroup.childControlWidth = false;
			horizontalLayoutGroup.childControlHeight = false;
			horizontalLayoutGroup.spacing = 16f;
			horizontalLayoutGroup.childAlignment = TextAnchor.UpperRight;
			dialogBox.m_CancelButton = UIBuilder.CreateButton("Cancel", new Vector2(128f, 32f), Vector2.zero).Item1;
			dialogBox.m_CancelButton.transform.SetParent(gameObject3.transform);
			dialogBox.m_CancelButton.transform.localPosition = Vector2.zero;
			dialogBox.m_OKButton = UIBuilder.CreateButton("OK", new Vector2(128f, 32f), Vector2.zero).Item1;
			dialogBox.m_OKButton.transform.SetParent(gameObject3.transform);
			dialogBox.m_OKButton.transform.localPosition = Vector2.zero;
			DialogBox.Prefab = dialogBox;
		}

		// Token: 0x060000EF RID: 239 RVA: 0x0000632A File Offset: 0x0000452A
		internal static DialogBox Show(DialogBox.Message message)
		{
			if (Global.main)
			{
				Global.main.AddUiBlocker();
			}
			DialogBox dialogBox = UnityEngine.Object.Instantiate<DialogBox>(DialogBox.Prefab, RootCanvas.Transform);
			dialogBox.gameObject.SetActive(true);
			dialogBox.Initialize(message);
			return dialogBox;
		}

		// Token: 0x060000F0 RID: 240 RVA: 0x00006364 File Offset: 0x00004564
		private void Initialize(DialogBox.Message message)
		{
			this.m_TitleText.text = message.Title;
			this.m_DetailsText.text = message.Details;
			this.m_TitleText.gameObject.SetActive(!string.IsNullOrEmpty(message.Title));
			this.m_DetailsText.gameObject.SetActive(!string.IsNullOrEmpty(message.Details));
			if (message.Content != null && message.Content.Length != 0)
			{
				foreach (RectTransform rectTransform in message.Content.Reverse<RectTransform>())
				{
					if (rectTransform)
					{
						rectTransform.SetParent(this.m_Container, false);
						rectTransform.localScale = Vector3.one;
						rectTransform.SetAsFirstSibling();
					}
				}
			}
			this.m_DetailsText.transform.SetAsFirstSibling();
			this.m_TitleText.transform.SetAsFirstSibling();
			bool flag = message.Action == null;
			this.m_CancelButton.gameObject.SetActive(!flag);
			if (flag)
			{
				this.m_OKButton.OnPress.AddListener(new UnityAction(this.Close));
			}
			else
			{
				this.m_OKButton.OnPress.AddListener(message.Action);
				this.m_OKButton.OnPress.AddListener(new UnityAction(this.Close));
				this.m_CancelButton.OnPress.AddListener(new UnityAction(this.Close));
			}
			this.m_Container.localScale = Vector3.zero;
		}

		// Token: 0x060000F1 RID: 241 RVA: 0x000064F8 File Offset: 0x000046F8
		internal void Close()
		{
			if (Global.main)
			{
				Global.main.RemoveUiBlocker();
			}
			this.m_IsOpen = false;
		}

		// Token: 0x04000050 RID: 80
		private static uint Count;

		// Token: 0x04000051 RID: 81
		private static DialogBox Prefab;

		// Token: 0x04000052 RID: 82
		[SerializeField]
		private Image m_Background;

		// Token: 0x04000053 RID: 83
		[SerializeField]
		private TextMeshProUGUI m_TitleText;

		// Token: 0x04000054 RID: 84
		[SerializeField]
		private TextMeshProUGUI m_DetailsText;

		// Token: 0x04000055 RID: 85
		[SerializeField]
		private UIButton m_OKButton;

		// Token: 0x04000056 RID: 86
		[SerializeField]
		private UIButton m_CancelButton;

		// Token: 0x04000057 RID: 87
		[SerializeField]
		private Transform m_Container;

		// Token: 0x04000058 RID: 88
		private bool m_IsOpen = true;

		// Token: 0x02000098 RID: 152
		internal struct Message
		{
			// Token: 0x0600036D RID: 877 RVA: 0x0000FA23 File Offset: 0x0000DC23
			internal Message(string title, string details = null, RectTransform[] content = null, UnityAction action = null)
			{
				this.Title = title;
				this.Details = details;
				this.Content = content;
				this.Action = action;
			}

			// Token: 0x0400018A RID: 394
			internal readonly string Title;

			// Token: 0x0400018B RID: 395
			internal readonly string Details;

			// Token: 0x0400018C RID: 396
			internal readonly RectTransform[] Content;

			// Token: 0x0400018D RID: 397
			internal readonly UnityAction Action;
		}
	}
}
