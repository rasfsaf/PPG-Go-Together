using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class ObjectEmpHitHandler : PacketHandler
	{
		internal static bool ApplyingRemoteEmp { get; private set; }

		internal override PacketType Type => PacketType.ObjectEmpHit;

		internal override void Handle(Packet packet)
		{
			uint id = packet.ReadUInt();
			GameObject go;
			PhysicalBehaviour pb;
			if (!SyncCore.TryResolveObject(id, out go, out pb) || go == null)
			{
				return;
			}

			bool prev = ApplyingRemoteEmp;
			ApplyingRemoteEmp = true;
			try
			{
				go.SendMessage("OnEMPHit", SendMessageOptions.DontRequireReceiver);
			}
			finally
			{
				ApplyingRemoteEmp = prev;
			}
		}
	}
}
