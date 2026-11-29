using System;
using System.Reflection;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200007D RID: 125
	internal class SlowmotionToggleHandler : PacketHandler
	{
		// Token: 0x1700007E RID: 126
		// (get) Token: 0x060002E9 RID: 745 RVA: 0x0000D239 File Offset: 0x0000B439
		internal override PacketType Type
		{
			get
			{
				return PacketType.SlowmotionToggle;
			}
		}

		// Token: 0x060002EA RID: 746 RVA: 0x0000D240 File Offset: 0x0000B440
		internal override void Handle(Packet packet)
		{
			TimeSync.Instance.Slowmotion = !TimeSync.Instance.Slowmotion;
			typeof(Global).GetProperty("SlowMotion", BindingFlags.Instance | BindingFlags.Public).SetValue(Global.main, !Global.main.SlowMotion);
			NotificationControllerBehaviour.Show(Global.main.SlowMotion ? "Slow motion enabled" : "Slow motion disabled");
			typeof(Global).GetField("timeScaleTarget", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Global.main, Global.main.SlowMotion ? (UserPreferenceManager.Current.SlowMotionSpeed / 100f) : 1f);
		}
	}
}
