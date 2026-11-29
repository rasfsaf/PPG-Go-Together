using System;
using UnityEngine;

namespace PPGT.UI
{
	// Token: 0x02000016 RID: 22
	internal struct ColorScheme
	{
		// Token: 0x060000E2 RID: 226 RVA: 0x00005BAD File Offset: 0x00003DAD
		internal ColorScheme(Color defaultColor, Color pointedColor, Color pressedColor)
		{
			this.defaultColor = defaultColor;
			this.pointedColor = pointedColor;
			this.pressedColor = pressedColor;
		}

		// Token: 0x0400004B RID: 75
		internal Color defaultColor;

		// Token: 0x0400004C RID: 76
		internal Color pointedColor;

		// Token: 0x0400004D RID: 77
		internal Color pressedColor;
	}
}
