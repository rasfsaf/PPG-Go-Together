using System;
using UnityEngine;

namespace PPGT.UI
{
	// Token: 0x0200001D RID: 29
	internal class Rotating : MonoBehaviour
	{
		// Token: 0x06000104 RID: 260 RVA: 0x0000745B File Offset: 0x0000565B
		private void Update()
		{
			base.transform.Rotate(0f, 0f, -250f * Time.unscaledDeltaTime, Space.Self);
		}

		// Token: 0x06000105 RID: 261 RVA: 0x0000747E File Offset: 0x0000567E
		private void OnEnable()
		{
			base.transform.rotation = Quaternion.identity;
		}
	}
}
