using System;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000054 RID: 84
	internal class ExplosiveArmedHandler : PacketHandler
	{
		// Token: 0x17000055 RID: 85
		// (get) Token: 0x0600026D RID: 621 RVA: 0x0000C0FE File Offset: 0x0000A2FE
		internal override PacketType Type
		{
			get
			{
				return PacketType.ExplosiveArmed;
			}
		}

		// Token: 0x0600026E RID: 622 RVA: 0x0000C104 File Offset: 0x0000A304
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			UniqueObject uniqueObject;
			ExplosiveBehaviour explosiveBehaviour;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject) && uniqueObject.TryGetComponent<ExplosiveBehaviour>(out explosiveBehaviour))
			{
				explosiveBehaviour.OnArm.Invoke();
			}
		}
	}
}
