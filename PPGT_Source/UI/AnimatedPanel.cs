using System;
using UnityEngine;

namespace PPGT.UI
{
	// Token: 0x02000015 RID: 21
	internal class AnimatedPanel : MonoBehaviour
	{
		// Token: 0x060000DF RID: 223 RVA: 0x00005B40 File Offset: 0x00003D40
		private void Update()
		{
			base.transform.localScale = new Vector3(1f, Mathf.Lerp(base.transform.localScale.y, 1f, Time.unscaledDeltaTime * 25f), 1f);
		}

		// Token: 0x060000E0 RID: 224 RVA: 0x00005B8C File Offset: 0x00003D8C
		private void OnEnable()
		{
			base.transform.localScale = new Vector3(1f, 0f, 1f);
		}
	}
}
