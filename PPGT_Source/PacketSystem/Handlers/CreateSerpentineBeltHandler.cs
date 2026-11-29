using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000050 RID: 80
	internal class CreateSerpentineBeltHandler : PacketHandler
	{
		// Token: 0x17000051 RID: 81
		// (get) Token: 0x06000261 RID: 609 RVA: 0x0000BF51 File Offset: 0x0000A151
		internal override PacketType Type
		{
			get
			{
				return PacketType.CreateSerpentineBelt;
			}
		}

		// Token: 0x06000262 RID: 610 RVA: 0x0000BF58 File Offset: 0x0000A158
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			uint num2 = packet.ReadUInt();
			NetworkPhysicalObject networkPhysicalObject;
			NetworkPhysicalObject networkPhysicalObject2;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject) && NetworkPhysicalObject.TryGet(num2, out networkPhysicalObject2))
			{
				WireCreator.SerpentineBelt.Create(networkPhysicalObject, networkPhysicalObject2);
			}
		}
	}
}
