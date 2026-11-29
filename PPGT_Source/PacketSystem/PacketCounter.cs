using System;
using UnityEngine;

namespace PPGT.PacketSystem
{
	// Token: 0x02000035 RID: 53
	internal class PacketCounter : MonoBehaviour
	{
		// Token: 0x17000037 RID: 55
		// (get) Token: 0x06000206 RID: 518 RVA: 0x0000B0A1 File Offset: 0x000092A1
		// (set) Token: 0x06000207 RID: 519 RVA: 0x0000B0A8 File Offset: 0x000092A8
		internal static uint IncomingPackets { get; private set; }

		// Token: 0x17000038 RID: 56
		// (get) Token: 0x06000208 RID: 520 RVA: 0x0000B0B0 File Offset: 0x000092B0
		// (set) Token: 0x06000209 RID: 521 RVA: 0x0000B0B7 File Offset: 0x000092B7
		internal static uint OutgoingPackets { get; private set; }

		// Token: 0x0600020A RID: 522 RVA: 0x0000B0C0 File Offset: 0x000092C0
		private void Update()
		{
			this.m_Timer += Time.unscaledDeltaTime;
			if (this.m_Timer >= 1f)
			{
				this.m_Timer = 0f;
				PacketCounter.IncomingPackets = PacketCounter._IncomingPackets;
				PacketCounter.OutgoingPackets = PacketCounter._OutgoingPackets;
				PacketCounter.ResetPackets();
			}
		}

		// Token: 0x0600020B RID: 523 RVA: 0x0000B110 File Offset: 0x00009310
		internal static void Initialize()
		{
			UnityEngine.Object.DontDestroyOnLoad(new GameObject("PacketCounter", new Type[] { typeof(PacketCounter) }));
			ModUtils.Log("Packet counter initialized!", Array.Empty<object>());
		}

		// Token: 0x0600020C RID: 524 RVA: 0x0000B143 File Offset: 0x00009343
		internal static void IncrementIncomingPackets()
		{
			PacketCounter._IncomingPackets += 1U;
		}

		// Token: 0x0600020D RID: 525 RVA: 0x0000B151 File Offset: 0x00009351
		internal static void IncrementOutgoingPackets()
		{
			PacketCounter._OutgoingPackets += 1U;
		}

		// Token: 0x0600020E RID: 526 RVA: 0x0000B15F File Offset: 0x0000935F
		private static void ResetPackets()
		{
			PacketCounter._IncomingPackets = 0U;
			PacketCounter._OutgoingPackets = 0U;
		}

		// Token: 0x040000F0 RID: 240
		private static uint _IncomingPackets;

		// Token: 0x040000F1 RID: 241
		private static uint _OutgoingPackets;

		// Token: 0x040000F2 RID: 242
		private float m_Timer;
	}
}
