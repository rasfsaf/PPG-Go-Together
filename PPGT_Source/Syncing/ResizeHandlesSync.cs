using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x0200002E RID: 46
	internal class ResizeHandlesSync : MonoBehaviour
	{
		// Token: 0x060001AB RID: 427 RVA: 0x00009E9D File Offset: 0x0000809D
		private void Awake()
		{
			this.m_ResizeHandles = UnityEngine.Object.FindObjectOfType<ResizeHandles>(true);
		}

		// Token: 0x060001AC RID: 428 RVA: 0x00009EAC File Offset: 0x000080AC
		private void Update()
		{
			if (LobbyManager.LobbyIsExists && !LobbyManager.IsHost)
			{
				if (Input.GetMouseButtonDown(0) && this.m_ResizeHandles.IsHovering)
				{
					this.m_Targets = new List<NetworkPhysicalObject>();
					if (this.m_ResizeHandles.SingleTarget)
					{
						NetworkPhysicalObject networkPhysicalObject;
						if (this.m_ResizeHandles.Target != null && this.m_ResizeHandles.Target.TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject))
						{
							this.m_Targets.Add(networkPhysicalObject);
						}
					}
					else if (this.m_ResizeHandles.HasTargets && this.m_ResizeHandles.Targets != null)
					{
						for (int i = 0; i < this.m_ResizeHandles.Targets.Length; i++)
						{
							NetworkPhysicalObject networkPhysicalObject2;
							if (this.m_ResizeHandles.Targets[i] != null && this.m_ResizeHandles.Targets[i].TryGetComponent<NetworkPhysicalObject>(out networkPhysicalObject2))
							{
								this.m_Targets.Add(networkPhysicalObject2);
							}
						}
					}
					this.m_HasTargets = this.m_Targets.Count > 0;
					if (this.m_HasTargets)
					{
						foreach (NetworkPhysicalObject networkPhysicalObject3 in this.m_Targets)
						{
							Packet packet = new Packet(PacketType.StartObjectDragging);
							packet.Write(networkPhysicalObject3.UniqueObject.ID);
							packet.SendToHost(1);
							networkPhysicalObject3.IsMine = true;
						}
					}
				}
				if (Input.GetMouseButtonUp(0) && this.m_HasTargets)
				{
					foreach (NetworkPhysicalObject networkPhysicalObject4 in this.m_Targets)
					{
						if (networkPhysicalObject4 != null)
						{
							Packet packet2 = new Packet(PacketType.StopObjectDragging);
							packet2.Write(networkPhysicalObject4.UniqueObject.ID);
							packet2.SendToHost(1);
							networkPhysicalObject4.IsMine = false;
						}
					}
					this.m_Targets = null;
					this.m_HasTargets = false;
				}
			}
		}

		// Token: 0x040000C0 RID: 192
		private bool m_HasTargets;

		// Token: 0x040000C1 RID: 193
		private ResizeHandles m_ResizeHandles;

		// Token: 0x040000C2 RID: 194
		private List<NetworkPhysicalObject> m_Targets;
	}
}
