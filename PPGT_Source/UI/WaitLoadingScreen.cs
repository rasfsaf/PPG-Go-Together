using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PPGT.UI
{
	// Token: 0x02000024 RID: 36
	internal static class WaitLoadingScreen
	{
		// Token: 0x17000024 RID: 36
		// (get) Token: 0x0600014E RID: 334 RVA: 0x0000885A File Offset: 0x00006A5A
		internal static bool Active
		{
			get
			{
				return WaitLoadingScreen.ScreenPanel.activeSelf;
			}
		}

		// Token: 0x0600014F RID: 335 RVA: 0x00008868 File Offset: 0x00006A68
		internal static void Initialize()
		{
			Image image = UIBuilder.CreateImage(new Vector2((float)Screen.width, (float)Screen.height), Vector3.zero, Anchor.StretchStretch);
			image.raycastTarget = true;
			image.color = new Color(0f, 0f, 0f, 0.75f);
			Image image2 = UIBuilder.CreateImage(new Vector2(100f, 100f), Vector3.zero, Anchor.MiddleCenter);
			image2.sprite = ModResources.GetSprite("Loading");
			image2.transform.SetParent(image.transform);
			image2.gameObject.AddComponent<Rotating>();
			image2.rectTransform.anchoredPosition = new Vector2(0f, 30f);
			TextMeshProUGUI textMeshProUGUI = UIBuilder.CreateText("Waiting for the members to load...", new Vector2(500f, 50f), Anchor.MiddleCenter);
			textMeshProUGUI.color = Color.white;
			textMeshProUGUI.transform.SetParent(image.transform);
			textMeshProUGUI.rectTransform.anchoredPosition = new Vector2(0f, -30f);
			WaitLoadingScreen.ScreenPanel = image.gameObject;
			WaitLoadingScreen.Text = textMeshProUGUI;
			WaitLoadingScreen.ScreenPanel.SetActive(false);
		}

		// Token: 0x06000150 RID: 336 RVA: 0x00008999 File Offset: 0x00006B99
		internal static void Show(bool flag)
		{
			WaitLoadingScreen.Text.text = (flag ? "Waiting for members..." : "Loading contraptions...");
			WaitLoadingScreen.ScreenPanel.SetActive(true);
		}

		// Token: 0x06000151 RID: 337 RVA: 0x000089BF File Offset: 0x00006BBF
		internal static void Hide()
		{
			WaitLoadingScreen.ScreenPanel.SetActive(false);
		}

		// Token: 0x04000082 RID: 130
		private static GameObject ScreenPanel;

		// Token: 0x04000083 RID: 131
		private static TextMeshProUGUI Text;
	}
}
