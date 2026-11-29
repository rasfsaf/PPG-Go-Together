using System;
using System.Reflection;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000071 RID: 113
	internal class PauseToggleHandler : PacketHandler
	{
		// Token: 0x17000072 RID: 114
		// (get) Token: 0x060002C4 RID: 708 RVA: 0x0000CCA0 File Offset: 0x0000AEA0
		internal override PacketType Type
		{
			get
			{
				return PacketType.PauseToggle;
			}
		}

		// Token: 0x060002C5 RID: 709 RVA: 0x0000CCA4 File Offset: 0x0000AEA4
		internal override void Handle(Packet packet)
		{
			bool targetPaused = packet.UnreadLength >= 1 ? packet.ReadBool() : !TimeSync.Instance.Paused;
			if (Global.main.Paused == targetPaused && TimeSync.Instance.Paused == targetPaused)
			{
				return;
			}
			TimeSync.Instance.Paused = targetPaused;
			typeof(Global).GetProperty("Paused", BindingFlags.Instance | BindingFlags.Public).SetValue(Global.main, targetPaused);
			if (targetPaused)
			{
				Time.timeScale = 0f;
			}
			NotificationControllerBehaviour.Show(targetPaused ? "Paused" : "Unpaused");
			Utils.DelayCoroutine(0.05f, delegate
			{
				Physics2D.SyncTransforms();
			});
		}
	}
}
