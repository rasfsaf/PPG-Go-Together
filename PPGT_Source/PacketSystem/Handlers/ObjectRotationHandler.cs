using System;
using PPGT.Syncing;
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
			uint id = packet.ReadUInt();
			float angle = packet.ReadFloat();
			UniqueObject uniqueObject;
			if (UniqueObject.Base.TryGetValue(id, out uniqueObject) && uniqueObject != null)
			{
				uniqueObject.transform.eulerAngles = new Vector3(uniqueObject.transform.eulerAngles.x, uniqueObject.transform.eulerAngles.y, angle);
				Rigidbody2D rb;
				if (uniqueObject.TryGetComponent<Rigidbody2D>(out rb))
				{
					rb.rotation = angle;
					if (rb.bodyType != RigidbodyType2D.Static)
					{
						rb.WakeUp();
					}
				}
				NetworkPhysicalObject npo;
				if (NetworkPhysicalObject.TryGet(id, out npo) && npo != null)
				{
					if (npo.TransformSync != null)
					{
						npo.TransformSync.Receive(npo.transform.position, angle);
					}
					if (npo.RigidbodySync != null)
					{
						npo.RigidbodySync.Receive(rb != null ? rb.position : (Vector2)npo.transform.position, Vector2.zero, angle, 0f);
					}
				}
			}
		}
	}
}
