using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000069 RID: 105
	internal class ObjectTemperatureHandler : PacketHandler
	{
		// Token: 0x1700006A RID: 106
		// (get) Token: 0x060002AC RID: 684 RVA: 0x0000C99F File Offset: 0x0000AB9F
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectTemperature;
			}
		}

		// Token: 0x060002AD RID: 685 RVA: 0x0000C9A4 File Offset: 0x0000ABA4
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			float num2 = packet.ReadFloat();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject))
			{
				networkPhysicalObject.PhysicalBehaviour.Temperature = num2;
			}
		}
	}
}
