using System.Reflection;
using PPGT.Protocol;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	internal class JointSnapHandler : PacketHandler
	{
		private static readonly MethodInfo DestroyJointMethod = typeof(GoreStringBehaviour).GetMethod("DestroyJoint", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		private static readonly MethodInfo JointBrokenMethod = typeof(WireBehaviour).GetMethod("JointBroken", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

		internal override PacketType Type => PacketType.JointSnap;

		internal override void Handle(Packet packet)
		{
			byte kind = packet.ReadByte();
			uint idA = packet.ReadUInt();
			uint idB = packet.ReadUInt();

			UniqueObject uoA;
			if (!UniqueObject.Base.TryGetValue(idA, out uoA) || uoA == null)
			{
				return;
			}

			using (Patcher.BeginRemoteJointSnapScope())
			{
				if (kind == 0)
				{
					foreach (GoreStringBehaviour gore in uoA.GetComponents<GoreStringBehaviour>())
					{
						if (gore != null && DestroyJointMethod != null)
						{
							DestroyJointMethod.Invoke(gore, null);
						}
					}
					return;
				}

				if (kind == 1)
				{
					UniqueObject uoB = null;
					if (idB != 0U)
					{
						UniqueObject.Base.TryGetValue(idB, out uoB);
					}
					foreach (WireBehaviour wire in uoA.GetComponents<WireBehaviour>())
					{
						if (wire == null || JointBrokenMethod == null)
						{
							continue;
						}
						if (uoB == null || wire.otherPhysicalBehaviour == null || wire.otherPhysicalBehaviour.gameObject == uoB.gameObject)
						{
							JointBrokenMethod.Invoke(wire, null);
						}
					}
				}
			}
		}
	}
}
