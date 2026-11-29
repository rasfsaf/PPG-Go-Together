using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PPGT.UI
{
	// Token: 0x02000022 RID: 34
	[RequireComponent(typeof(Image))]
	internal class UIButton : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
	{
		// Token: 0x17000019 RID: 25
		// (get) Token: 0x06000128 RID: 296 RVA: 0x0000821E File Offset: 0x0000641E
		// (set) Token: 0x06000129 RID: 297 RVA: 0x00008228 File Offset: 0x00006428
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

		// Token: 0x1700001A RID: 26
		// (get) Token: 0x0600012A RID: 298 RVA: 0x00008283 File Offset: 0x00006483
		// (set) Token: 0x0600012B RID: 299 RVA: 0x0000828C File Offset: 0x0000648C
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

		// Token: 0x1700001B RID: 27
		// (get) Token: 0x0600012C RID: 300 RVA: 0x000082D8 File Offset: 0x000064D8
		// (set) Token: 0x0600012D RID: 301 RVA: 0x000082E0 File Offset: 0x000064E0
		internal Image Image { get; private set; }

		// Token: 0x1700001C RID: 28
		// (get) Token: 0x0600012E RID: 302 RVA: 0x000082E9 File Offset: 0x000064E9
		internal RectTransform RectTransform
		{
			get
			{
				return this.Image.rectTransform;
			}
		}

		// Token: 0x1700001D RID: 29
		// (get) Token: 0x0600012F RID: 303 RVA: 0x000082F6 File Offset: 0x000064F6
		internal bool Pointed
		{
			get
			{
				return this.m_Pointed && this.Interactable;
			}
		}

		// Token: 0x06000130 RID: 304 RVA: 0x00008308 File Offset: 0x00006508
		private void Awake()
		{
			this.Image = base.GetComponent<Image>();
		}

		// Token: 0x06000131 RID: 305 RVA: 0x00008316 File Offset: 0x00006516
		private void OnEnable()
		{
			this.Image.CrossFadeColor(this.Interactable ? this.ColorScheme.defaultColor : this.ColorScheme.pressedColor, 0f, true, true);
		}

		// Token: 0x06000132 RID: 306 RVA: 0x0000834A File Offset: 0x0000654A
		private void OnDisable()
		{
			this.m_Pointed = false;
		}

		// Token: 0x06000133 RID: 307 RVA: 0x00008353 File Offset: 0x00006553
		public void OnPointerClick(PointerEventData eventData)
		{
			if (this.Interactable && this.m_Pointed && eventData.button == PointerEventData.InputButton.Left)
			{
				this.OnPress.Invoke();
			}
		}

		// Token: 0x06000134 RID: 308 RVA: 0x00008378 File Offset: 0x00006578
		public void OnPointerDown(PointerEventData eventData)
		{
			if (this.Interactable && eventData.button == PointerEventData.InputButton.Left)
			{
				this.Image.CrossFadeColor(this.ColorScheme.pressedColor, 0.1f, true, true);
			}
		}

		// Token: 0x06000135 RID: 309 RVA: 0x000083A7 File Offset: 0x000065A7
		public void OnPointerEnter(PointerEventData eventData)
		{
			this.m_Pointed = true;
			if (this.Interactable)
			{
				this.Image.CrossFadeColor(this.ColorScheme.pointedColor, 0.1f, true, true);
			}
		}

		// Token: 0x06000136 RID: 310 RVA: 0x000083D5 File Offset: 0x000065D5
		public void OnPointerExit(PointerEventData eventData)
		{
			this.m_Pointed = false;
			if (this.Interactable)
			{
				this.Image.CrossFadeColor(this.ColorScheme.defaultColor, 0.1f, true, true);
			}
		}

		// Token: 0x06000137 RID: 311 RVA: 0x00008404 File Offset: 0x00006604
		public void OnPointerUp(PointerEventData eventData)
		{
			if (this.Interactable && eventData.button == PointerEventData.InputButton.Left)
			{
				this.Image.CrossFadeColor(this.Pointed ? this.ColorScheme.pointedColor : this.ColorScheme.defaultColor, 0.1f, true, true);
			}
		}

		// Token: 0x04000076 RID: 118
		internal readonly UnityEvent OnPress = new UnityEvent();

		// Token: 0x04000077 RID: 119
		private ColorScheme m_ColorScheme = new ColorScheme(Theme.Current.colorB, Theme.Current.colorC, Theme.Current.colorD);

		// Token: 0x04000078 RID: 120
		private bool m_Interactable = true;

		// Token: 0x04000079 RID: 121
		private bool m_Pointed;
	}
}
