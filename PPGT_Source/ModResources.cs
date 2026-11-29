using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PPGT
{
	// Token: 0x0200000C RID: 12
	internal static class ModResources
	{
		// Token: 0x06000045 RID: 69 RVA: 0x000033FF File Offset: 0x000015FF
		internal static void Initialize()
		{
			ModResources.LoadSprites();
		}

		// Token: 0x06000046 RID: 70 RVA: 0x00003406 File Offset: 0x00001606
		internal static Sprite GetSprite(string key)
		{
			if (!ModResources.Sprites.ContainsKey(key))
			{
				throw new Exception("Sprite by " + key + " key not found.");
			}
			return ModResources.Sprites[key];
		}

		// Token: 0x06000047 RID: 71 RVA: 0x00003438 File Offset: 0x00001638
		private static void LoadSprites()
		{
			string text = "Resources/Sprites/";
			string text2 = Path.Combine(ModAPI.Metadata.MetaLocation, text);
			if (!Directory.Exists(text2))
			{
				Directory.CreateDirectory(text2);
			}
			ModResources.Sprites = new Dictionary<string, Sprite>();
			string[] files = Directory.GetFiles(text2);
			for (int i = 0; i < files.Length; i++)
			{
				string name = new FileInfo(files[i]).Name;
				Sprite sprite = ModAPI.LoadSprite(text + name, 1f, false);
				ModResources.Sprites.Add(name.Replace(".png", string.Empty), sprite);
			}
		}

		// Token: 0x04000026 RID: 38
		private const string FolderName = "Resources";

		// Token: 0x04000027 RID: 39
		private static Dictionary<string, Sprite> Sprites;
	}
}
