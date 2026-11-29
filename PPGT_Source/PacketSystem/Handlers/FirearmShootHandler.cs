using System.Reflection;
using PPGT.Protocol;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	internal class FirearmShootHandler : PacketHandler
	{
		private static readonly MethodInfo ShootMethod = typeof(FirearmBehaviour).GetMethod("Shoot", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

		internal override PacketType Type => PacketType.FirearmShoot;

		internal override void Handle(Packet packet)
		{
			uint id = packet.ReadUInt();
			NetworkPhysicalObject networkPhysicalObject;
			if (!NetworkPhysicalObject.TryGet(id, out networkPhysicalObject) || networkPhysicalObject == null || networkPhysicalObject.IsMine)
			{
				return;
			}
			FirearmBehaviour firearm = networkPhysicalObject.GetComponent<FirearmBehaviour>() ?? networkPhysicalObject.GetComponentInChildren<FirearmBehaviour>();
			if (firearm == null || ShootMethod == null)
			{
				return;
			}
			using (Patcher.BeginRemoteFirearmScope())
			{
				ShootMethod.Invoke(firearm, null);
			}
		}
	}
}
