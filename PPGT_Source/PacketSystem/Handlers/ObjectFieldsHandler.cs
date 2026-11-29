using System;
using System.Reflection;
using UnityEngine;

namespace PPGT.PacketSystem.Handlers
{
	// Token: 0x02000056 RID: 86
	internal class ObjectFieldsHandler : PacketHandler
	{
		// Token: 0x17000057 RID: 87
		// (get) Token: 0x06000273 RID: 627 RVA: 0x0000C18B File Offset: 0x0000A38B
		internal override PacketType Type
		{
			get
			{
				return PacketType.ObjectFields;
			}
		}

		// Token: 0x06000274 RID: 628 RVA: 0x0000C190 File Offset: 0x0000A390
		internal override void Handle(Packet packet)
		{
			uint num = packet.ReadUInt();
			int num2 = packet.ReadInt();
			byte[] array = packet.ReadBytes(num2);
			ObjectFieldsData objectFieldsData = Patcher.Serializer.Deserialize<ObjectFieldsData>(array);
			UniqueObject uniqueObject;
			if (UniqueObject.Base.TryGetValue(num, out uniqueObject))
			{
				for (int i = 0; i < objectFieldsData.ClassNames.Length; i++)
				{
					Type type = global::System.Type.GetType(objectFieldsData.ClassNames[i]);
					type.GetField(objectFieldsData.FieldNames[i]).SetValue(uniqueObject.GetComponent(type), objectFieldsData.FieldValues[i]);
				}
				DisplayBehaviour displayBehaviour;
				if (uniqueObject.TryGetComponent<DisplayBehaviour>(out displayBehaviour))
				{
					displayBehaviour.UpdateDisplay();
				}
				LEDBulbBehaviour ledbulbBehaviour;
				if (uniqueObject.TryGetComponent<LEDBulbBehaviour>(out ledbulbBehaviour))
				{
					typeof(LEDBulbBehaviour).GetField("colourCached", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ledbulbBehaviour, false);
					ledbulbBehaviour.UpdateBulbMaskColour();
				}
				DamagableMachineryBehaviour damagableMachineryBehaviour;
				SpriteRenderer spriteRenderer;
				if (uniqueObject.TryGetComponent<DamagableMachineryBehaviour>(out damagableMachineryBehaviour) && uniqueObject.TryGetComponent<SpriteRenderer>(out spriteRenderer))
				{
					if (damagableMachineryBehaviour.Destroyed)
					{
						if (spriteRenderer.sharedMaterial.name != "BrokenMachine")
						{
							damagableMachineryBehaviour.SendMessage("SetAsBroken", SendMessageOptions.DontRequireReceiver);
						}
					}
					else if (spriteRenderer.sharedMaterial.name == "BrokenMachine")
					{
						damagableMachineryBehaviour.SendMessage("ActOnRepair", SendMessageOptions.DontRequireReceiver);
					}
				}
				uniqueObject.SendMessage("UpdateActivation", SendMessageOptions.DontRequireReceiver);
			}
		}
	}
}
