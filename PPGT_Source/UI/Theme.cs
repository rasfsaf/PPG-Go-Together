using System;
using System.IO;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using UnityEngine;

namespace PPGT.UI
{
	// Token: 0x0200001E RID: 30
	internal class Theme
	{
		// Token: 0x06000107 RID: 263 RVA: 0x00007490 File Offset: 0x00005690
		internal Theme()
		{
		}

		// Token: 0x06000108 RID: 264 RVA: 0x00007530 File Offset: 0x00005730
		internal Theme(Theme.HexTheme hexTheme)
		{
			if (hexTheme.colors == null || hexTheme.colors.Length != 6)
			{
				throw new Exception();
			}
			Color color;
			this.colorA = (ColorUtility.TryParseHtmlString(hexTheme.colors[0], out color) ? color : Color.white);
			this.colorB = (ColorUtility.TryParseHtmlString(hexTheme.colors[1], out color) ? color : Color.white);
			this.colorC = (ColorUtility.TryParseHtmlString(hexTheme.colors[2], out color) ? color : Color.white);
			this.colorD = (ColorUtility.TryParseHtmlString(hexTheme.colors[3], out color) ? color : Color.white);
			this.colorE = (ColorUtility.TryParseHtmlString(hexTheme.colors[4], out color) ? color : Color.white);
			this.colorF = (ColorUtility.TryParseHtmlString(hexTheme.colors[5], out color) ? color : Color.white);
		}

		// Token: 0x17000018 RID: 24
		// (get) Token: 0x06000109 RID: 265 RVA: 0x000076A3 File Offset: 0x000058A3
		// (set) Token: 0x0600010A RID: 266 RVA: 0x000076AA File Offset: 0x000058AA
		internal static Theme Current { get; private set; }

		// Token: 0x0600010B RID: 267 RVA: 0x000076B4 File Offset: 0x000058B4
		internal static void Load()
		{
			string path = Path.Combine(ModAPI.Metadata.MetaLocation, "theme.json");
			if (File.Exists(path))
			{
				try
				{
					Theme.Current = new Theme(JsonConvert.DeserializeObject<Theme.HexTheme>(File.ReadAllText(path)));
					ModUtils.Log("Loaded theme from {0}", new object[] { path });
					return;
				}
				catch
				{
					CreateDefaultTheme(path);
					return;
				}
			}
			CreateDefaultTheme(path);
		}

		private static void CreateDefaultTheme(string path)
		{
			Theme.Current = new Theme();
			Theme.HexTheme hexTheme = new Theme.HexTheme("#" + ColorUtility.ToHtmlStringRGB(Theme.Current.colorA), "#" + ColorUtility.ToHtmlStringRGB(Theme.Current.colorB), "#" + ColorUtility.ToHtmlStringRGB(Theme.Current.colorC), "#" + ColorUtility.ToHtmlStringRGB(Theme.Current.colorD), "#" + ColorUtility.ToHtmlStringRGB(Theme.Current.colorE), "#" + ColorUtility.ToHtmlStringRGB(Theme.Current.colorF));
			File.WriteAllText(path, JsonConvert.SerializeObject(hexTheme, Formatting.Indented));
			ModUtils.Log("Created theme file at {0}", new object[] { path });
		}

		// Token: 0x04000068 RID: 104
		internal Color colorA = new Color(0.086f, 0.094f, 0.118f);

		// Token: 0x04000069 RID: 105
		internal Color colorB = new Color(0.133f, 0.149f, 0.188f);

		// Token: 0x0400006A RID: 106
		internal Color colorC = new Color(0.180f, 0.204f, 0.259f);

		// Token: 0x0400006B RID: 107
		internal Color colorD = new Color(0.102f, 0.114f, 0.145f);

		// Token: 0x0400006C RID: 108
		internal Color colorE = new Color(0.918f, 0.925f, 0.937f);

		// Token: 0x0400006D RID: 109
		internal Color colorF = new Color(0.604f, 0.631f, 0.698f);

		// Token: 0x020000A2 RID: 162
		internal struct HexTheme
		{
			// Token: 0x06000393 RID: 915 RVA: 0x00010C46 File Offset: 0x0000EE46
			internal HexTheme(string colorA, string colorB, string colorC, string colorD, string colorE, string colorF)
			{
				this.colors = new string[] { colorA, colorB, colorC, colorD, colorE, colorF };
			}

			// Token: 0x040001B3 RID: 435
			public string[] colors;
		}
	}
}
