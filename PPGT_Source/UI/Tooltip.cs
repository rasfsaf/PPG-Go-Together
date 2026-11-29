using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PPGT.UI
{
	// Token: 0x0200001F RID: 31
	internal class Tooltip : MonoBehaviour
	{
		// Token: 0x0600010D RID: 269 RVA: 0x00007824 File Offset: 0x00005A24
		private void Update()
		{
			Tooltip.Instance.m_Image.color = new Color(Tooltip.Instance.m_Image.color.r, Tooltip.Instance.m_Image.color.g, Tooltip.Instance.m_Image.color.b, Mathf.Lerp(Tooltip.Instance.m_Image.color.a, Tooltip.Active ? 1f : 0f, Time.unscaledDeltaTime * 25f));
			Tooltip.Instance.m_MessageText.color = new Color(Tooltip.Instance.m_MessageText.color.r, Tooltip.Instance.m_MessageText.color.g, Tooltip.Instance.m_MessageText.color.b, Tooltip.Instance.m_Image.color.a);
		}

		// Token: 0x0600010E RID: 270 RVA: 0x0000791C File Offset: 0x00005B1C
		internal static void Initialize()
		{
			Image image = UIBuilder.CreatePanel(new Vector2(0f, 32f), Vector2.zero);
			image.color = new Color(image.color.r, image.color.g, image.color.b, 0f);
			image.raycastTarget = false;
			image.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			image.gameObject.AddComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 0, 0);
			TextMeshProUGUI textMeshProUGUI = UIBuilder.CreateText("TEXT", new Vector2(0f, 32f));
			textMeshProUGUI.color = new Color(textMeshProUGUI.color.r, textMeshProUGUI.color.g, textMeshProUGUI.color.b, 0f);
			textMeshProUGUI.fontStyle = FontStyles.Bold;
			textMeshProUGUI.fontSize = 16f;
			textMeshProUGUI.transform.SetParent(image.transform);
			textMeshProUGUI.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			Tooltip tooltip = image.gameObject.AddComponent<Tooltip>();
			tooltip.m_Image = image;
			tooltip.m_MessageText = textMeshProUGUI;
			Tooltip.Instance = tooltip;
		}

		// Token: 0x0600010F RID: 271 RVA: 0x00007A44 File Offset: 0x00005C44
		internal static void Show(string message, Vector2 position)
		{
			Tooltip.Active = true;
			Tooltip.Instance.transform.position = position;
			Tooltip.Instance.m_MessageText.text = message;
			Tooltip.Instance.m_Image.color = new Color(Tooltip.Instance.m_Image.color.r, Tooltip.Instance.m_Image.color.g, Tooltip.Instance.m_Image.color.b, 0f);
			Tooltip.Instance.m_MessageText.color = new Color(Tooltip.Instance.m_MessageText.color.r, Tooltip.Instance.m_MessageText.color.g, Tooltip.Instance.m_MessageText.color.b, 0f);
			Tooltip.Instance.transform.SetAsLastSibling();
		}

		// Token: 0x06000110 RID: 272 RVA: 0x00007B35 File Offset: 0x00005D35
		internal static void Hide()
		{
			Tooltip.Active = false;
		}

		// Token: 0x0400006F RID: 111
		private static Tooltip Instance;

		// Token: 0x04000070 RID: 112
		private static bool Active;

		// Token: 0x04000071 RID: 113
		private Image m_Image;

		// Token: 0x04000072 RID: 114
		private TextMeshProUGUI m_MessageText;
	}
}
