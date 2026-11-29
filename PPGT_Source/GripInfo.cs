using System;
using UnityEngine;

namespace PPGT
{
	// Token: 0x02000009 RID: 9
	[SkipSerialisation]
	internal class GripInfo : MonoBehaviour
	{
		// Token: 0x1700000A RID: 10
		// (get) Token: 0x0600002F RID: 47 RVA: 0x00003167 File Offset: 0x00001367
		// (set) Token: 0x06000030 RID: 48 RVA: 0x0000316F File Offset: 0x0000136F
		internal bool IsGripped { get; private set; }

		// Token: 0x1700000B RID: 11
		// (get) Token: 0x06000031 RID: 49 RVA: 0x00003178 File Offset: 0x00001378
		// (set) Token: 0x06000032 RID: 50 RVA: 0x00003180 File Offset: 0x00001380
		internal Transform Root { get; private set; }

		// Token: 0x06000033 RID: 51 RVA: 0x00003189 File Offset: 0x00001389
		private void OnGripped(GripBehaviour gripBehaviour)
		{
			this.IsGripped = true;
			this.Root = gripBehaviour.transform.root;
		}

		// Token: 0x06000034 RID: 52 RVA: 0x000031A3 File Offset: 0x000013A3
		private void OnDrop(GripBehaviour gripBehaviour)
		{
			this.IsGripped = false;
			this.Root = null;
		}
	}
}
