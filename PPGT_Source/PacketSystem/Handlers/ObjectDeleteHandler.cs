using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000063 RID: 99
	internal class ObjectDeleteHandler : PacketHandler
	{
		// Token: 0x17000064 RID: 100
		// (get) Token: 0x0600029A RID: 666 RVA: 0x0000C6B3 File Offset: 0x0000A8B3
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectDelete;
			}
		}

		// Token: 0x0600029B RID: 667 RVA: 0x0000C6B8 File Offset: 0x0000A8B8
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			int num2 = 0;
			while ((long)num2 < (long)((ulong)num))
			{
				uint num3 = packet.ReadUInt();
				UniqueObject uniqueObject;
				if (UniqueObject.Base.TryGetValue(num3, out uniqueObject))
				{
					NotificationControllerBehaviour.Show("<b>" + uniqueObject.transform.root.gameObject.name.ToUpper() + "</b> removed");
					uniqueObject.transform.root.gameObject.SendMessage("OnUserDelete", SendMessageOptions.DontRequireReceiver);
					UnityEngine.Object.Destroy(uniqueObject.gameObject);
				}
				num2++;
			}
		}
	}
}
