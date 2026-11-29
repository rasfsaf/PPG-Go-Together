using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200007A RID: 122
	internal class SetSpriteHandler : PacketHandler
	{
		// Token: 0x1700007B RID: 123
		// (get) Token: 0x060002DF RID: 735 RVA: 0x0000CF4F File Offset: 0x0000B14F
		internal override PacketType Type
		{
			get
			{
				return PacketType.SetSprite;
			}
		}

		// Token: 0x060002E0 RID: 736 RVA: 0x0000CF54 File Offset: 0x0000B154
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			int num2 = packet.ReadInt();
			UniqueObject uniqueObject;
			RandomSpriteSync randomSpriteSync;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject) && uniqueObject.TryGetComponent<RandomSpriteSync>(out randomSpriteSync))
			{
				randomSpriteSync.Receive(num2);
			}
		}
	}
}
