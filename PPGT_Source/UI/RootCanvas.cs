using System;
using UnityEngine;
using UnityEngine.UI;

namespace PPGT.UI
{
	// Token: 0x0200001C RID: 28
	internal static class RootCanvas
	{
		// Token: 0x17000016 RID: 22
		// (get) Token: 0x06000100 RID: 256 RVA: 0x000073DF File Offset: 0x000055DF
		// (set) Token: 0x06000101 RID: 257 RVA: 0x000073E6 File Offset: 0x000055E6
		internal static Canvas Canvas { get; private set; }

		// Token: 0x17000017 RID: 23
		// (get) Token: 0x06000102 RID: 258 RVA: 0x000073EE File Offset: 0x000055EE
		internal static Transform Transform
		{
			get
			{
				return RootCanvas.Canvas.transform;
			}
		}

		// Token: 0x06000103 RID: 259 RVA: 0x000073FC File Offset: 0x000055FC
		internal static void Initialize()
		{
			GameObject gameObject = new GameObject("PPGT_RootCanvas");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			RootCanvas.Canvas = gameObject.AddComponent<Canvas>();
			RootCanvas.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			RootCanvas.Canvas.sortingOrder = 999;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
			canvasScaler.scaleFactor = 0.714f;
			gameObject.AddComponent<GraphicRaycaster>();
		}

		// Token: 0x04000066 RID: 102
		internal const float ScaleFactor = 0.714f;
	}
}
