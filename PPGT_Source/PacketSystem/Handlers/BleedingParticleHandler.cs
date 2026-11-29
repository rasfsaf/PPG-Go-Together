using System;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000049 RID: 73
	internal class BleedingParticleHandler : PacketHandler
	{
		// Token: 0x1700004A RID: 74
		// (get) Token: 0x0600024C RID: 588 RVA: 0x0000BB31 File Offset: 0x00009D31
		internal override PacketType Type
		{
			get
			{
				return PacketType.BleedingParticle;
			}
		}

		// Token: 0x0600024D RID: 589 RVA: 0x0000BB38 File Offset: 0x00009D38
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			Vector2 vector = packet.ReadVector2();
			Vector2 vector2 = packet.ReadVector2();
			LimbSync limbSync;
			if (LimbSync.TryGet(num, out limbSync))
			{
				GameObject gameObject = UnityEngine.Object.Instantiate<GameObject>(limbSync.LimbBehavour.Person.BleedingParticlePrefab, vector - vector2 * 0.1f, Quaternion.identity, limbSync.transform);
				gameObject.transform.up = vector2;
				BleedingParticleBehaviour component = gameObject.GetComponent<BleedingParticleBehaviour>();
				component.ShouldBecomeSmokeInWater = limbSync.LimbBehavour.CirculationBehaviour.BleedingPointCount == 0;
				component.CirculationBehaviour = limbSync.LimbBehavour.CirculationBehaviour;
				limbSync.LimbBehavour.CirculationBehaviour.BleedingParticles.Add(gameObject);
				CirculationBehaviour circulationBehaviour = limbSync.LimbBehavour.CirculationBehaviour;
				circulationBehaviour.BleedingPointCount += 1;
			}
		}
	}
}
