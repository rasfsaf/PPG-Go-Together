using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PPGT.UI
{
	// Token: 0x02000023 RID: 35
	[RequireComponent(typeof(Image))]
	internal class UIToggle : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
	{
		// Token: 0x1700001E RID: 30
		// (get) Token: 0x06000139 RID: 313 RVA: 0x000084A2 File Offset: 0x000066A2
		// (set) Token: 0x0600013A RID: 314 RVA: 0x000084AC File Offset: 0x000066AC
		internal bool Interactable
		{
			get
			{
				return this.m_Interactable;
			}
			set
			{
				this.m_Interactable = value;
				this.Image.CrossFadeColor(this.Interactable ? (this.Pointed ? this.m_ColorScheme.pointedColor : this.m_ColorScheme.defaultColor) : this.m_ColorScheme.pressedColor, 0f, true, true);
			}
		}

		// Token: 0x1700001F RID: 31
		// (get) Token: 0x0600013B RID: 315 RVA: 0x00008507 File Offset: 0x00006707
		// (set) Token: 0x0600013C RID: 316 RVA: 0x00008510 File Offset: 0x00006710
		internal ColorScheme ColorScheme
		{
			get
			{
				return this.m_ColorScheme;
			}
			set
			{
				this.m_ColorScheme = value;
				this.Image.CrossFadeColor(this.Interactable ? (this.Pointed ? value.pointedColor : value.defaultColor) : value.pressedColor, 0f, true, true);
			}
		}

		// Token: 0x17000020 RID: 32
		// (get) Token: 0x0600013D RID: 317 RVA: 0x0000855C File Offset: 0x0000675C
		// (set) Token: 0x0600013E RID: 318 RVA: 0x00008564 File Offset: 0x00006764
		internal bool IsOn
		{
			get
			{
				return this.m_IsOn;
			}
			set
			{
				if (this.Interactable)
				{
					this.m_IsOn = value;
					this.OnToggle.Invoke(this.m_IsOn);
				}
			}
		}

		// Token: 0x17000021 RID: 33
		// (get) Token: 0x0600013F RID: 319 RVA: 0x00008586 File Offset: 0x00006786
		// (set) Token: 0x06000140 RID: 320 RVA: 0x0000858E File Offset: 0x0000678E
		internal Image Image { get; private set; }

		// Token: 0x17000022 RID: 34
		// (get) Token: 0x06000141 RID: 321 RVA: 0x00008597 File Offset: 0x00006797
		internal RectTransform RectTransform
		{
			get
			{
				return this.Image.rectTransform;
			}
		}

		// Token: 0x17000023 RID: 35
		// (get) Token: 0x06000142 RID: 322 RVA: 0x000085A4 File Offset: 0x000067A4
		internal bool Pointed
		{
			get
			{
				return this.m_Pointed && this.Interactable;
			}
		}

		// Token: 0x06000143 RID: 323 RVA: 0x000085B6 File Offset: 0x000067B6
		private void Awake()
		{
			this.Image = base.GetComponent<Image>();
		}

		// Token: 0x06000144 RID: 324 RVA: 0x000085C4 File Offset: 0x000067C4
		private void Update()
		{
			if (this.Checkmark)
			{
				float num = Mathf.Lerp(this.Checkmark.localScale.x, this.IsOn ? 1f : 0f, Time.unscaledDeltaTime * 25f);
				this.Checkmark.localScale = new Vector3(num, num, 1f);
			}
		}

		// Token: 0x06000145 RID: 325 RVA: 0x0000862C File Offset: 0x0000682C
		private void OnEnable()
		{
			if (this.Interactable)
			{
				this.Image.CrossFadeColor(this.m_ColorScheme.defaultColor, 0f, true, true);
			}
			if (this.Checkmark)
			{
				this.Checkmark.localScale = new Vector3(this.m_IsOn ? 1f : 0f, this.m_IsOn ? 1f : 0f, 1f);
			}
		}

		// Token: 0x06000146 RID: 326 RVA: 0x000086A8 File Offset: 0x000068A8
		private void OnDisable()
		{
			this.m_Pointed = false;
		}

		// Token: 0x06000147 RID: 327 RVA: 0x000086B1 File Offset: 0x000068B1
		public void OnPointerClick(PointerEventData eventData)
		{
			if (this.Interactable && this.m_Pointed && eventData.button == PointerEventData.InputButton.Left)
			{
				this.IsOn = !this.IsOn;
			}
		}

		// Token: 0x06000148 RID: 328 RVA: 0x000086DA File Offset: 0x000068DA
		public void OnPointerDown(PointerEventData eventData)
		{
			if (this.Interactable && eventData.button == PointerEventData.InputButton.Left)
			{
				this.Image.CrossFadeColor(this.m_ColorScheme.pressedColor, 0.1f, true, true);
			}
		}

		// Token: 0x06000149 RID: 329 RVA: 0x00008709 File Offset: 0x00006909
		public void OnPointerEnter(PointerEventData eventData)
		{
			this.m_Pointed = true;
			if (this.Interactable)
			{
				this.Image.CrossFadeColor(this.m_ColorScheme.pointedColor, 0.1f, true, true);
			}
		}

		// Token: 0x0600014A RID: 330 RVA: 0x00008737 File Offset: 0x00006937
		public void OnPointerExit(PointerEventData eventData)
		{
			this.m_Pointed = false;
			if (this.Interactable)
			{
				this.Image.CrossFadeColor(this.m_ColorScheme.defaultColor, 0.1f, true, true);
			}
		}

		// Token: 0x0600014B RID: 331 RVA: 0x00008768 File Offset: 0x00006968
		public void OnPointerUp(PointerEventData eventData)
		{
			if (this.Interactable && eventData.button == PointerEventData.InputButton.Left)
			{
				this.Image.CrossFadeColor(this.Pointed ? this.ColorScheme.pointedColor : this.ColorScheme.defaultColor, 0.1f, true, true);
			}
		}

		// Token: 0x0600014C RID: 332 RVA: 0x000087B8 File Offset: 0x000069B8
		internal void SetIsOnWithoutNotify(bool value)
		{
			this.m_IsOn = value;
			if (this.Checkmark)
			{
				this.Checkmark.localScale = new Vector3(value ? 1f : 0f, value ? 1f : 0f, 1f);
			}
		}

		// Token: 0x0400007B RID: 123
		internal readonly UnityEvent<bool> OnToggle = new UnityEvent<bool>();

		// Token: 0x0400007C RID: 124
		internal RectTransform Checkmark;

		// Token: 0x0400007D RID: 125
		private ColorScheme m_ColorScheme = new ColorScheme(Theme.Current.colorB, Theme.Current.colorC, Theme.Current.colorD);

		// Token: 0x0400007E RID: 126
		private bool m_Interactable = true;

		// Token: 0x0400007F RID: 127
		private bool m_IsOn;

		// Token: 0x04000080 RID: 128
		private bool m_Pointed;
	}
}
