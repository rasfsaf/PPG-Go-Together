using System;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200006A RID: 106
	internal class ObjectToggleCollisionHandler : PacketHandler
	{
		// Token: 0x1700006B RID: 107
		// (get) Token: 0x060002AF RID: 687 RVA: 0x0000C9D3 File Offset: 0x0000ABD3
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectToggleCollision;
			}
		}

		// Token: 0x060002B0 RID: 688 RVA: 0x0000C9D8 File Offset: 0x0000ABD8
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			bool flag = packet.ReadBool();
			NetworkPhysicalObject networkPhysicalObject;
			if (NetworkPhysicalObject.TryGet(num, out networkPhysicalObject))
			{
				Utils.SetLayer(networkPhysicalObject.gameObject, flag ? 9 : 10, true);
				LayerSerialisationBehaviour layerSerialisationBehaviour = networkPhysicalObject.GetComponent<LayerSerialisationBehaviour>();
				if (!layerSerialisationBehaviour)
				{
					layerSerialisationBehaviour = networkPhysicalObject.gameObject.AddComponent<LayerSerialisationBehaviour>();
				}
				layerSerialisationBehaviour.Layer = networkPhysicalObject.gameObject.layer;
			}
		}
	}
}
