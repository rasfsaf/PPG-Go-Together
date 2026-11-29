using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using PPGT.UI;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x02000030 RID: 48
	internal class TimeSync : MonoBehaviour
	{
		// Token: 0x17000032 RID: 50
		// (get) Token: 0x060001B8 RID: 440 RVA: 0x0000A401 File Offset: 0x00008601
		// (set) Token: 0x060001B9 RID: 441 RVA: 0x0000A408 File Offset: 0x00008608
		internal static TimeSync Instance { get; private set; }

		// Token: 0x060001BA RID: 442 RVA: 0x0000A410 File Offset: 0x00008610
		private void Awake()
		{
			TimeSync.Instance = this;
		}

		// Token: 0x060001BB RID: 443 RVA: 0x0000A418 File Offset: 0x00008618
		private void LateUpdate()
		{
			if (WaitLoadingScreen.Active)
			{
				Time.timeScale = 0f;
				return;
			}
			if (this.Paused != Global.main.Paused && (LobbyManager.IsHost || Settings.CanTogglePauseAndSlowmotion))
			{
				Packet pausePacket = new Packet(PacketType.PauseToggle);
				pausePacket.Write(Global.main.Paused);
				pausePacket.SendToEveryone(1);
			}
			if (this.Slowmotion != Global.main.SlowMotion && (LobbyManager.IsHost || Settings.CanTogglePauseAndSlowmotion))
			{
				new Packet(PacketType.SlowmotionToggle).SendToEveryone(1);
			}
			this.Paused = Global.main.Paused;
			this.Slowmotion = Global.main.SlowMotion;
			if (this.Paused)
			{
				// Snap immediately to 0 so Physics2D stops on the exact pause frame
				// instead of drifting limbs while TransformSync takes over.
				this.m_TargetTimeScale = 0f;
				Time.timeScale = 0f;
			}
			else
			{
				float num = (this.Slowmotion ? ((LobbyManager.IsHost ? UserPreferenceManager.Current.SlowMotionSpeed : GameSettings.HostSettings.SlowMotionSpeed) / 100f) : 1f);
				this.m_TargetTimeScale = Utils.SmoothApproach(this.m_TargetTimeScale, num, 15f, Time.unscaledDeltaTime);
				Time.timeScale = this.m_TargetTimeScale;
			}
			this.UpdatePitch();
		}

		// Token: 0x060001BC RID: 444 RVA: 0x0000A520 File Offset: 0x00008720
		internal static void AddAudioSource(AudioSource audioSource)
		{
			TimeSync.Instance.m_AudioSources.Add(audioSource);
		}

		// Token: 0x060001BD RID: 445 RVA: 0x0000A532 File Offset: 0x00008732
		internal static void RemoveAudioSource(AudioSource audioSource)
		{
			TimeSync.Instance.m_AudioSources.Remove(audioSource);
		}

		// Token: 0x060001BE RID: 446 RVA: 0x0000A548 File Offset: 0x00008748
		private void UpdatePitch()
		{
			foreach (AudioSource audioSource in this.m_AudioSources)
			{
				if (audioSource)
				{
					audioSource.pitch = Time.timeScale;
				}
			}
		}

		// Token: 0x040000D3 RID: 211
		private readonly List<AudioSource> m_AudioSources = new List<AudioSource>();

		// Token: 0x040000D4 RID: 212
		private float m_TargetTimeScale = 1f;

		// Token: 0x040000D5 RID: 213
		internal bool Paused;

		// Token: 0x040000D6 RID: 214
		internal bool Slowmotion;
	}
}
