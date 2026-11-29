using PPGT.Protocol;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class ObjectExtinguishHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ObjectExtinguish;

		internal override void Handle(Packet packet)
		{
			uint id = packet.ReadUInt();
			CoroutineHost.DelayedCoroutine(RigidbodySync.PlaybackBufferDelay, delegate
			{
				NetworkPhysicalObject networkPhysicalObject;
				if (NetworkPhysicalObject.TryGet(id, out networkPhysicalObject) && networkPhysicalObject != null && networkPhysicalObject.PhysicalBehaviour != null)
				{
					using (Patcher.BeginRemoteFireScope())
					{
						networkPhysicalObject.PhysicalBehaviour.Extinguish();
						networkPhysicalObject.PhysicalBehaviour.BurnIntensity = 0f;
					}
				}
			});
		}
	}
}
