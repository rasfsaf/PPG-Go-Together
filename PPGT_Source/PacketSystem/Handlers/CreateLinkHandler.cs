using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200004E RID: 78
	internal class CreateLinkHandler : PacketHandler
	{
		// Token: 0x1700004F RID: 79
		// (get) Token: 0x0600025B RID: 603 RVA: 0x0000BE94 File Offset: 0x0000A094
		internal override PacketType Type
		{
			get
			{
				return PacketType.CreateLink;
			}
		}

		// Token: 0x0600025C RID: 604 RVA: 0x0000BE98 File Offset: 0x0000A098
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			uint num2 = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			Vector2 vector2 = packet.ReadVector2();
			NetworkPhysicalObject networkPhysicalObject;
			NetworkPhysicalObject networkPhysicalObject2;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject) && NetworkPhysicalObject.TryGet(num2, out networkPhysicalObject2))
			{
				WireCreator.Link.Create(vector, vector2, networkPhysicalObject, networkPhysicalObject2);
			}
		}
	}
}
