using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000067 RID: 103
	internal class ObjectPhysPropertiesHandler : PacketHandler
	{
		// Token: 0x17000068 RID: 104
		// (get) Token: 0x060002A6 RID: 678 RVA: 0x0000C8F9 File Offset: 0x0000AAF9
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectPhysProperties;
			}
		}

		// Token: 0x060002A7 RID: 679 RVA: 0x0000C900 File Offset: 0x0000AB00
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			float num2 = packet.ReadFloat();
			float num3 = packet.ReadFloat();
			float num4 = packet.ReadFloat();
			bool onFire = packet.UnreadLength >= 1 && packet.ReadBool();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject))
			{
				networkPhysicalObject.PhysicalPropertiesSync.Receive(num2, num3, num4, onFire);
			}
		}
	}
}
