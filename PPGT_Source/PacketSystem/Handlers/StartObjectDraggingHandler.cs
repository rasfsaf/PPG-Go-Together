using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000046 RID: 70
	internal class StartObjectDraggingHandler : PacketHandler
	{
		// Token: 0x17000047 RID: 71
		// (get) Token: 0x06000243 RID: 579 RVA: 0x0000BA02 File Offset: 0x00009C02
		internal override PacketType Type
		{
			get
			{
				return PacketType.StartObjectDragging;
			}
		}

		// Token: 0x06000244 RID: 580 RVA: 0x0000BA08 File Offset: 0x00009C08
		internal override void Handle(Packet packet)
		{
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(packet.ReadUInt(), out networkPhysicalObject))
			{
				networkPhysicalObject.IsMine = false;
				if (networkPhysicalObject.RigidbodySync != null)
				{
					networkPhysicalObject.RigidbodySync.ResetSequence();
				}
			}
		}
	}
}
