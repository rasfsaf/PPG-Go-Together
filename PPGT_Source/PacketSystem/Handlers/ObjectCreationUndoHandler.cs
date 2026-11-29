using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000062 RID: 98
	internal class ObjectCreationUndoHandler : PacketHandler
	{
		// Token: 0x17000063 RID: 99
		// (get) Token: 0x06000297 RID: 663 RVA: 0x0000C647 File Offset: 0x0000A847
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectCreationUndo;
			}
		}

		// Token: 0x06000298 RID: 664 RVA: 0x0000C64C File Offset: 0x0000A84C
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
					NotificationControllerBehaviour.Show("<b>" + uniqueObject.gameObject.name.ToUpper() + "</b> removed");
					UnityEngine.Object.Destroy(uniqueObject.gameObject);
				}
				num2++;
			}
		}
	}
}
