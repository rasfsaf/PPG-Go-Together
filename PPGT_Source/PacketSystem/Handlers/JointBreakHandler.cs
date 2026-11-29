using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200005D RID: 93
	internal class JointBreakHandler : PacketHandler
	{
		// Token: 0x1700005E RID: 94
		// (get) Token: 0x06000288 RID: 648 RVA: 0x0000C4A3 File Offset: 0x0000A6A3
		internal override PacketType Type
		{
			get
			{
				return PacketType.JointBreak;
			}
		}

		// Token: 0x06000289 RID: 649 RVA: 0x0000C4A8 File Offset: 0x0000A6A8
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			Joint2D joint2D;
			if (JointBase.TryGetJoint(num, out joint2D))
			{
				JointBase.Remove(num);
				joint2D.transform.SendMessage("OnJointBreak2D", joint2D, SendMessageOptions.DontRequireReceiver);
				UnityEngine.Object.Destroy(joint2D);
			}
		}
	}
}
