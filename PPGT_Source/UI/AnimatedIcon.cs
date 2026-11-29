using System;
using UnityEngine;

namespace PPGT.UI
{
	// Token: 0x02000014 RID: 20
	internal class AnimatedIcon : MonoBehaviour
	{
		// Token: 0x060000DD RID: 221 RVA: 0x00005AE0 File Offset: 0x00003CE0
		private void Update()
		{
			float num = Mathf.Lerp(this.icon.localScale.x, this.button.Pointed ? 1.15f : 1f, Time.unscaledDeltaTime * 10f);
			this.icon.localScale = new Vector3(num, num, 1f);
		}

		// Token: 0x04000049 RID: 73
		[SerializeField]
		internal UIButton button;

		// Token: 0x0400004A RID: 74
		[SerializeField]
		internal RectTransform icon;
	}
}
