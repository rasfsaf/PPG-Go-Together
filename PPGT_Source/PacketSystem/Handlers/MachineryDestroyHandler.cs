using System;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200005F RID: 95
	internal class MachineryDestroyHandler : PacketHandler
	{
		// Token: 0x17000060 RID: 96
		// (get) Token: 0x0600028E RID: 654 RVA: 0x0000C522 File Offset: 0x0000A722
		internal override PacketType Type
		{
			get
			{
				return PacketType.MachineryDestroy;
			}
		}

		// Token: 0x0600028F RID: 655 RVA: 0x0000C528 File Offset: 0x0000A728
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			UniqueObject uniqueObject;
			DamagableMachineryBehaviour damagableMachineryBehaviour;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject) && uniqueObject.TryGetComponent<DamagableMachineryBehaviour>(out damagableMachineryBehaviour))
			{
				damagableMachineryBehaviour.ForceBreak();
			}
		}
	}
}
