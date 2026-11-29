using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x0200007C RID: 124
	internal class SkinDamageHandler : PacketHandler
	{
		// Token: 0x1700007D RID: 125
		// (get) Token: 0x060002E5 RID: 741 RVA: 0x0000CFE0 File Offset: 0x0000B1E0
		internal override PacketType Type
		{
			get
			{
				return PacketType.SkinDamage;
			}
		}

		// Token: 0x060002E6 RID: 742 RVA: 0x0000CFE4 File Offset: 0x0000B1E4
		internal static bool ApplyingRemoteSkinDamage;

		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			DamageType damageType = (DamageType)packet.ReadUShort();
			Vector2 vector = packet.ReadVector2();
			float num2 = packet.ReadFloat();
			UniqueObject uniqueObject;
			SkinMaterialHandler skinMaterialHandler;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject) && uniqueObject.TryGetComponent<SkinMaterialHandler>(out skinMaterialHandler))
			{
				if (num2 <= 1E-45f)
				{
					return;
				}
				ApplyingRemoteSkinDamage = true;
				try
				{
					Vector2 globalPos = skinMaterialHandler.transform.TransformPoint(vector);
					skinMaterialHandler.AddDamagePoint(damageType, globalPos, num2);
				}
				finally
				{
					ApplyingRemoteSkinDamage = false;
				}
			}
		}

		private static bool GetNearEntry(SkinMaterialHandler skinMaterialHandler, Vector3 localPos, float _minDistance, DamageType _type, out int index)
		{
			float num = _minDistance * _minDistance;
			for (index = 0; index < skinMaterialHandler.currentDamagePointCount; index++)
			{
				DamagePoint damagePoint = skinMaterialHandler.damagePoints[index];
				if ((damagePoint.Type == _type || damagePoint.Intensity <= 0.01f) && (localPos - new Vector3(damagePoint.X, damagePoint.Y)).sqrMagnitude <= num)
				{
					skinMaterialHandler.damagePoints[index].w = (float)_type;
					return true;
				}
			}
			return false;
		}
	}
}
