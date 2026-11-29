using System;
using System.Collections;
using UnityEngine;

namespace PPGT
{
	// Token: 0x02000006 RID: 6
	internal class DelayedAction : MonoBehaviour
	{
		// Token: 0x06000015 RID: 21 RVA: 0x00002807 File Offset: 0x00000A07
		private void Awake()
		{
			base.StartCoroutine(this.Invoke());
		}

		// Token: 0x06000016 RID: 22 RVA: 0x00002816 File Offset: 0x00000A16
		private IEnumerator Invoke()
		{
			yield return new WaitForSecondsRealtime(this.delay);
			Action action = this.action;
			if (action != null)
			{
				action();
			}
			UnityEngine.Object.Destroy(this);
			yield break;
		}

		// Token: 0x04000009 RID: 9
		internal Action action;

		// Token: 0x0400000A RID: 10
		internal float delay = 1f;
	}
}
