using System;
using UnityEngine;

namespace PPGT
{
	// Token: 0x02000005 RID: 5
	internal class CoroutineHost : MonoBehaviour
	{
		// Token: 0x06000012 RID: 18 RVA: 0x000027B8 File Offset: 0x000009B8
		internal static void Initialize()
		{
			CoroutineHost coroutineHost = new GameObject("CoroutineHost").AddComponent<CoroutineHost>();
			UnityEngine.Object.DontDestroyOnLoad(coroutineHost.gameObject);
			CoroutineHost.Instance = coroutineHost;
		}

		// Token: 0x06000013 RID: 19 RVA: 0x000027DC File Offset: 0x000009DC
		internal static void NextFrameCoroutine(Action action)
		{
			CoroutineHost.Instance.StartCoroutine(NextFrameCoroutineImpl(action));
		}

		internal static Coroutine StartRoutine(System.Collections.IEnumerator routine)
		{
			if (CoroutineHost.Instance != null && routine != null)
			{
				return CoroutineHost.Instance.StartCoroutine(routine);
			}
			return null;
		}

		internal static void DelayedCoroutine(float seconds, Action action)
		{
			if (CoroutineHost.Instance != null)
			{
				CoroutineHost.Instance.StartCoroutine(DelayedCoroutineImpl(seconds, action));
			}
		}

		private static System.Collections.IEnumerator DelayedCoroutineImpl(float seconds, Action action)
		{
			yield return new WaitForSecondsRealtime(seconds);
			if (action != null)
			{
				action();
			}
		}

		private static System.Collections.IEnumerator NextFrameCoroutineImpl(Action action)
		{
			yield return null;
			if (action != null)
			{
				action();
			}
		}

		private void Update()
		{
			Syncing.ActivationSync.TickContinuous();
		}

		// Token: 0x04000008 RID: 8
		private static CoroutineHost Instance;
	}
}
