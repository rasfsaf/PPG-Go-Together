using System;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x0200002D RID: 45
	[SkipSerialisation]
	[RequireComponent(typeof(UniqueObject))]
	internal class RandomSpriteSync : MonoBehaviour
	{
		// Token: 0x060001A7 RID: 423 RVA: 0x00009DFE File Offset: 0x00007FFE
		private void Awake()
		{
			this.m_NetworkPhysicalObject = base.GetComponent<NetworkPhysicalObject>();
			this.m_RandomSpriteBehaviour = base.GetComponent<RandomSpriteBehaviour>();
		}

		// Token: 0x060001A8 RID: 424 RVA: 0x00009E18 File Offset: 0x00008018
		private void Update()
		{
			if (this.m_RandomSpriteBehaviour.chosenIndex != this.m_ChosenIndex)
			{
				this.m_ChosenIndex = this.m_RandomSpriteBehaviour.chosenIndex;
				Packet packet = new Packet(PacketType.SetSprite);
				packet.Write(this.m_NetworkPhysicalObject.UniqueObject.ID);
				packet.Write(this.m_RandomSpriteBehaviour.chosenIndex);
				packet.SendToEveryone(1);
			}
		}

		// Token: 0x060001A9 RID: 425 RVA: 0x00009E7D File Offset: 0x0000807D
		internal void Receive(int index)
		{
			this.m_ChosenIndex = index;
			this.m_RandomSpriteBehaviour.chosenIndex = index;
			this.m_RandomSpriteBehaviour.SetSpriteToIndex();
		}

		// Token: 0x040000BD RID: 189
		private int m_ChosenIndex;

		// Token: 0x040000BE RID: 190
		private NetworkPhysicalObject m_NetworkPhysicalObject;

		// Token: 0x040000BF RID: 191
		private RandomSpriteBehaviour m_RandomSpriteBehaviour;
	}
}
