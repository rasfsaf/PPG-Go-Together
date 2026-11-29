using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PPGT.UI
{
	// Token: 0x02000020 RID: 32
	internal class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
	{
		// Token: 0x06000112 RID: 274 RVA: 0x00007B3D File Offset: 0x00005D3D
		private void OnDisable()
		{
			if (this.m_Pointed)
			{
				Tooltip.Hide();
				this.m_Pointed = false;
			}
		}

		// Token: 0x06000113 RID: 275 RVA: 0x00007B53 File Offset: 0x00005D53
		public void OnPointerEnter(PointerEventData eventData)
		{
			this.m_Pointed = true;
			Tooltip.Show(this.message, base.transform.position + this.position);
		}

		// Token: 0x06000114 RID: 276 RVA: 0x00007B82 File Offset: 0x00005D82
		public void OnPointerExit(PointerEventData eventData)
		{
			this.m_Pointed = false;
			Tooltip.Hide();
		}

		// Token: 0x04000073 RID: 115
		[SerializeField]
		internal string message;

		// Token: 0x04000074 RID: 116
		[SerializeField]
		internal Vector3 position;

		// Token: 0x04000075 RID: 117
		private bool m_Pointed;
	}
}
