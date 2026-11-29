using System;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x02000026 RID: 38
	[SkipSerialisation]
	internal class JointSync : MonoBehaviour
	{
		// Token: 0x0600015A RID: 346 RVA: 0x00008D0C File Offset: 0x00006F0C
		private void OnJointBreak2D(Joint2D joint)
		{
			if (!PPGT.LobbySystem.LobbyManager.LobbyIsExists)
			{
				return;
			}
			NetworkPhysicalObject npo = this.GetComponent<NetworkPhysicalObject>();
			bool isOwner = npo != null ? npo.IsMine : PPGT.LobbySystem.LobbyManager.IsHost;
			if (!isOwner)
			{
				return;
			}
			uint num;
			if (JointBase.TryGetId(joint, out num))
			{
				Packet packet = new Packet(PacketType.JointBreak);
				packet.Write(num);
				packet.SendToEveryone(1);
				JointBase.Remove(num);
			}
		}
	}
}
