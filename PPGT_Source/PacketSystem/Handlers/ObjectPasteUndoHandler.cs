using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000066 RID: 102
	internal class ObjectPasteUndoHandler : PacketHandler
	{
		// Token: 0x17000067 RID: 103
		// (get) Token: 0x060002A3 RID: 675 RVA: 0x0000C88D File Offset: 0x0000AA8D
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectPasteUndo;
			}
		}

		// Token: 0x060002A4 RID: 676 RVA: 0x0000C894 File Offset: 0x0000AA94
		internal override void Handle(Packet packet)
		{
			string text = packet.ReadString();
			uint num = packet.ReadUInt();
			int num2 = 0;
			while ((long)num2 < (long)((ulong)num))
			{
				uint num3 = packet.ReadUInt();
				UniqueObject uniqueObject;
				if (UniqueObject.Base.TryGetValue(num3, out uniqueObject))
				{
					UnityEngine.Object.Destroy(uniqueObject.gameObject);
				}
				num2++;
			}
			NotificationControllerBehaviour.Show("<b>" + text.ToUpper() + "</b> removed");
		}
	}
}
