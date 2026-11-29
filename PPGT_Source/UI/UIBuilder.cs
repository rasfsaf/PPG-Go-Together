using System;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PPGT.UI
{
	// Token: 0x02000021 RID: 33
	internal static class UIBuilder
	{
		// Token: 0x06000116 RID: 278 RVA: 0x00007B90 File Offset: 0x00005D90
		internal static Image CreateImage(Sprite sprite, Vector2 size, Vector2 position)
		{
			return UIBuilder.CreateImage(sprite, size, position, null);
		}

		// Token: 0x06000117 RID: 279 RVA: 0x00007B9B File Offset: 0x00005D9B
		internal static Image CreateImage(Vector2 size, Vector2 position, Vector2[] anchor)
		{
			return UIBuilder.CreateImage(null, size, position, anchor);
		}

		// Token: 0x06000118 RID: 280 RVA: 0x00007BA6 File Offset: 0x00005DA6
		internal static Image CreateImage(Vector2 size, Vector2 position)
		{
			return UIBuilder.CreateImage(null, size, position, null);
		}

		// Token: 0x06000119 RID: 281 RVA: 0x00007BB4 File Offset: 0x00005DB4
		internal static Image CreateImage(Sprite sprite, Vector2 size, Vector2 position, Vector2[] anchor)
		{
			GameObject gameObject = new GameObject("Image");
			gameObject.transform.SetParent(RootCanvas.Transform);
			Image image = gameObject.AddComponent<Image>();
			image.rectTransform.sizeDelta = size;
			image.sprite = sprite;
			image.raycastTarget = false;
			if (anchor != null && anchor.Length == 2)
			{
				image.rectTransform.anchorMin = anchor[0];
				image.rectTransform.anchorMax = anchor[1];
			}
			else
			{
				image.rectTransform.anchorMin = Anchor.MiddleCenter[0];
				image.rectTransform.anchorMax = Anchor.MiddleCenter[1];
			}
			image.rectTransform.anchoredPosition = position;
			return image;
		}

		// Token: 0x0600011A RID: 282 RVA: 0x00007C63 File Offset: 0x00005E63
		internal static Image CreatePanel(Vector2 size, Vector2 position)
		{
			return UIBuilder.CreatePanel(size, position, null);
		}

		// Token: 0x0600011B RID: 283 RVA: 0x00007C70 File Offset: 0x00005E70
		internal static Image CreatePanel(Vector2 size, Vector2 position, Vector2[] anchor)
		{
			GameObject gameObject = new GameObject("Panel");
			gameObject.transform.SetParent(RootCanvas.Transform);
			Image image = gameObject.AddComponent<Image>();
			image.rectTransform.sizeDelta = size;
			image.color = Theme.Current.colorA;
			if (anchor != null && anchor.Length == 2)
			{
				image.rectTransform.anchorMin = anchor[0];
				image.rectTransform.anchorMax = anchor[1];
			}
			else
			{
				image.rectTransform.anchorMin = Anchor.MiddleCenter[0];
				image.rectTransform.anchorMax = Anchor.MiddleCenter[1];
			}
			image.rectTransform.anchoredPosition = position;
			return image;
		}

		// Token: 0x0600011C RID: 284 RVA: 0x00007D21 File Offset: 0x00005F21
		internal static (UIButton button, TextMeshProUGUI text) CreateButton(string text, Vector2 size, Vector2 position)
		{
			return UIBuilder.CreateButton(text, size, position, null);
		}

		// Token: 0x0600011D RID: 285 RVA: 0x00007D2C File Offset: 0x00005F2C
		internal static UIButton CreateButton(Vector2 size, Vector2 position)
		{
			return UIBuilder.CreateButton(null, size, position, null).Item1;
		}

		// Token: 0x0600011E RID: 286 RVA: 0x00007D3C File Offset: 0x00005F3C
		internal static UIButton CreateButton(Vector2 size, Vector2 position, Vector2[] anchor)
		{
			return UIBuilder.CreateButton(null, size, position, anchor).Item1;
		}

		// Token: 0x0600011F RID: 287 RVA: 0x00007D4C File Offset: 0x00005F4C
		internal static (UIButton button, TextMeshProUGUI text) CreateButton(string text, Vector2 size, Vector2 position, Vector2[] anchor)
		{
			GameObject gameObject = new GameObject("Button");
			gameObject.transform.SetParent(RootCanvas.Transform);
			Image image = gameObject.AddComponent<Image>();
			image.rectTransform.sizeDelta = size;
			if (anchor != null && anchor.Length == 2)
			{
				image.rectTransform.anchorMin = anchor[0];
				image.rectTransform.anchorMax = anchor[1];
			}
			else
			{
				image.rectTransform.anchorMin = Anchor.MiddleCenter[0];
				image.rectTransform.anchorMax = Anchor.MiddleCenter[1];
			}
			image.rectTransform.anchoredPosition = position;
			TextMeshProUGUI textMeshProUGUI = null;
			if (!string.IsNullOrEmpty(text))
			{
				textMeshProUGUI = UIBuilder.CreateText(text.ToUpper(), size, Anchor.StretchStretch, Theme.Current.colorE);
				textMeshProUGUI.fontStyle = FontStyles.Bold;
				textMeshProUGUI.transform.SetParent(gameObject.transform);
				textMeshProUGUI.transform.localPosition = Vector3.zero;
			}
			return new ValueTuple<UIButton, TextMeshProUGUI>(gameObject.AddComponent<UIButton>(), textMeshProUGUI);
		}

		// Token: 0x06000120 RID: 288 RVA: 0x00007E48 File Offset: 0x00006048
		internal static TextMeshProUGUI CreateText(string text, Vector2 size)
		{
			return UIBuilder.CreateText(text, size, null, Theme.Current.colorF);
		}

		// Token: 0x06000121 RID: 289 RVA: 0x00007E5C File Offset: 0x0000605C
		internal static TextMeshProUGUI CreateText(string text, Vector2 size, Vector2[] anchor)
		{
			return UIBuilder.CreateText(text, size, anchor, Theme.Current.colorF);
		}

		// Token: 0x06000122 RID: 290 RVA: 0x00007E70 File Offset: 0x00006070
		internal static TextMeshProUGUI CreateText(string text, Vector2 size, Color color)
		{
			return UIBuilder.CreateText(text, size, null, color);
		}

		// Token: 0x06000123 RID: 291 RVA: 0x00007E7C File Offset: 0x0000607C
		internal static TextMeshProUGUI CreateText(string text, Vector2 size, Vector2[] anchor, Color color)
		{
			GameObject gameObject = new GameObject("Text");
			gameObject.transform.SetParent(RootCanvas.Transform);
			TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.color = color;
			textMeshProUGUI.text = text;
			textMeshProUGUI.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
			textMeshProUGUI.alignment = (TextAlignmentOptions)514;
			textMeshProUGUI.fontSize = 22f;
			textMeshProUGUI.raycastTarget = false;
			textMeshProUGUI.rectTransform.sizeDelta = size;
			if (anchor != null && anchor.Length == 2)
			{
				textMeshProUGUI.rectTransform.anchorMin = anchor[0];
				textMeshProUGUI.rectTransform.anchorMax = anchor[1];
			}
			else
			{
				textMeshProUGUI.rectTransform.anchorMin = Anchor.MiddleCenter[0];
				textMeshProUGUI.rectTransform.anchorMax = Anchor.MiddleCenter[1];
			}
			return textMeshProUGUI;
		}

		// Token: 0x06000124 RID: 292 RVA: 0x00007F4C File Offset: 0x0000614C
		internal static TMP_InputField CreateInputField(Vector2 size, Vector2 position)
		{
			return UIBuilder.CreateInputField(size, position, null);
		}

		// Token: 0x06000125 RID: 293 RVA: 0x00007F58 File Offset: 0x00006158
		internal static TMP_InputField CreateInputField(Vector2 size, Vector2 position, Vector2[] anchor)
		{
			GameObject gameObject = new GameObject("InputField");
			gameObject.transform.SetParent(RootCanvas.Transform);
			Image image = gameObject.AddComponent<Image>();
			image.rectTransform.sizeDelta = size;
			GameObject gameObject2 = new GameObject("TextArea");
			gameObject2.transform.SetParent(gameObject.transform);
			RectTransform rectTransform = gameObject2.AddComponent<RectTransform>();
			rectTransform.sizeDelta = size;
			rectTransform.localPosition = Vector3.zero;
			gameObject2.AddComponent<RectMask2D>();
			if (anchor != null && anchor.Length == 2)
			{
				image.rectTransform.anchorMin = anchor[0];
				image.rectTransform.anchorMax = anchor[1];
			}
			else
			{
				image.rectTransform.anchorMin = Anchor.MiddleCenter[0];
				image.rectTransform.anchorMax = Anchor.MiddleCenter[1];
			}
			image.rectTransform.anchoredPosition = position;
			TMP_InputField tmp_InputField = gameObject.AddComponent<TMP_InputField>();
			tmp_InputField.textViewport = rectTransform;
			ColorBlock colorBlock = default(ColorBlock);
			colorBlock.normalColor = Theme.Current.colorB;
			colorBlock.pressedColor = Theme.Current.colorD;
			colorBlock.highlightedColor = Theme.Current.colorC;
			colorBlock.selectedColor = Theme.Current.colorC;
			colorBlock.disabledColor = Theme.Current.colorC;
			colorBlock.colorMultiplier = 1f;
			colorBlock.fadeDuration = 0.1f;
			tmp_InputField.colors = colorBlock;
			image.CrossFadeColor(Theme.Current.colorB, 0f, true, true);
			TextMeshProUGUI textMeshProUGUI = UIBuilder.CreateText(string.Empty, size, Anchor.StretchStretch);
			textMeshProUGUI.richText = false;
			textMeshProUGUI.fontSize = 18f;
			tmp_InputField.textComponent = textMeshProUGUI;
			textMeshProUGUI.transform.SetParent(rectTransform.transform);
			textMeshProUGUI.transform.localPosition = Vector3.zero;
			textMeshProUGUI.rectTransform.sizeDelta = rectTransform.sizeDelta;
			TextMeshProUGUI textMeshProUGUI2 = UIBuilder.CreateText(string.Empty, size, Anchor.StretchStretch);
			textMeshProUGUI2.richText = false;
			textMeshProUGUI2.fontSize = 18f;
			textMeshProUGUI2.color = Theme.Current.colorE;
			textMeshProUGUI2.transform.SetParent(rectTransform.transform);
			textMeshProUGUI2.transform.localPosition = Vector3.zero;
			textMeshProUGUI2.rectTransform.sizeDelta = rectTransform.sizeDelta;
			tmp_InputField.placeholder = textMeshProUGUI2;
			return tmp_InputField;
		}

		// Token: 0x06000126 RID: 294 RVA: 0x000081A5 File Offset: 0x000063A5
		internal static UIToggle CreateToggle(bool isOn, Vector2 size, Vector2 position)
		{
			return UIBuilder.CreateToggle(isOn, size, position, null);
		}

		// Token: 0x06000127 RID: 295 RVA: 0x000081B0 File Offset: 0x000063B0
		internal static UIToggle CreateToggle(bool isOn, Vector2 size, Vector2 position, Vector2[] anchor)
		{
			Image image = UIBuilder.CreateImage(size, position, anchor);
			image.raycastTarget = true;
			Image image2 = UIBuilder.CreateImage(size * 0.5f, position);
			image2.color = Theme.Current.colorF;
			image2.transform.SetParent(image.transform);
			UIToggle uitoggle = image.gameObject.AddComponent<UIToggle>();
			uitoggle.Checkmark = image2.rectTransform;
			uitoggle.SetIsOnWithoutNotify(isOn);
			return uitoggle;
		}
	}
}
