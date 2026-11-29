using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000068 RID: 104
	internal class ObjectRotationHandler : PacketHandler
	{
		// Token: 0x17000069 RID: 105
		// (get) Token: 0x060002A9 RID: 681 RVA: 0x0000C93F File Offset: 0x0000AB3F
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectRotation;
			}
		}

		// Token: 0x060002AA RID: 682 RVA: 0x0000C944 File Offset: 0x0000AB44
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			float num2 = packet.ReadFloat();
			UniqueObject uniqueObject;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject))
			{
				uniqueObject.transform.eulerAngles = new Vector3(uniqueObject.transform.eulerAngles.x, uniqueObject.transform.eulerAngles.y, num2);
			}
		}
	}
}
