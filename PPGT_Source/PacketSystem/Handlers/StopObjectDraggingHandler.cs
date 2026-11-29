using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000080 RID: 128
	internal class StopObjectDraggingHandler : PacketHandler
	{
		// Token: 0x17000081 RID: 129
		// (get) Token: 0x060002F2 RID: 754 RVA: 0x0000D368 File Offset: 0x0000B568
		internal override PacketType Type
		{
			get
			{
				return PacketType.StopObjectDragging;
			}
		}

		// Token: 0x060002F3 RID: 755 RVA: 0x0000D36C File Offset: 0x0000B56C
		internal override void Handle(Packet packet)
		{
			uint id = packet.ReadUInt();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(id, out networkPhysicalObject))
			{
				uint owner = IslandAuthority.GetOwner(id);
				networkPhysicalObject.IsMine = owner != 0U
					? owner == PPGT.LobbySystem.LobbyManager.MyPlayerId
					: PPGT.LobbySystem.LobbyManager.IsHost;
			}
		}
	}
}
