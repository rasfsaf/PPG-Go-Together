using System;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200004A RID: 74
	internal class ClearDebrisHandler : PacketHandler
	{
		// Token: 0x1700004B RID: 75
		// (get) Token: 0x0600024F RID: 591 RVA: 0x0000BC0B File Offset: 0x00009E0B
		internal override PacketType Type
		{
			get
			{
				return PacketType.ClearDebris;
			}
		}

		// Token: 0x06000250 RID: 592 RVA: 0x0000BC10 File Offset: 0x00009E10
		internal override void Handle(Packet packet)
		{
			DecalControllerBehaviour[] array = UnityEngine.Object.FindObjectsOfType<DecalControllerBehaviour>();
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Clear();
			}
			foreach (DebrisComponent debrisComponent in UnityEngine.Object.FindObjectsOfType<DebrisComponent>())
			{
				UnityEngine.Object.Destroy(debrisComponent.gameObject);
				IUndoableAction undoableAction;
				if (UndoControllerBehaviour.FindRelevantAction(debrisComponent.gameObject, out undoableAction))
				{
					UndoControllerBehaviour.DeregisterAction(undoableAction);
				}
			}
			NotificationControllerBehaviour.Show("Cleared debris");
		}
	}
}
