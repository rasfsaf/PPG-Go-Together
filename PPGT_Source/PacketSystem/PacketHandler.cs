using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace PPGT.PacketSystem
{
	// Token: 0x02000036 RID: 54
	internal abstract class PacketHandler
	{
		// Token: 0x17000039 RID: 57
		// (get) Token: 0x06000210 RID: 528
		internal abstract PacketType Type { get; }

		// Token: 0x1700003A RID: 58
		// (get) Token: 0x06000211 RID: 529 RVA: 0x0000B16D File Offset: 0x0000936D
		// (set) Token: 0x06000212 RID: 530 RVA: 0x0000B174 File Offset: 0x00009374
		internal static Dictionary<PacketType, PacketHandler> Receivers { get; private set; }

		// Token: 0x06000213 RID: 531 RVA: 0x0000B17C File Offset: 0x0000937C
		internal static void Initialize()
		{
			PacketHandler.Receivers = new Dictionary<PacketType, PacketHandler>();
			foreach (Type type in from myType in Assembly.GetExecutingAssembly().GetTypes()
				where myType.IsClass && !myType.IsAbstract && myType.IsSubclassOf(typeof(PacketHandler))
				select myType)
			{
				PacketHandler packetHandler = (PacketHandler)Activator.CreateInstance(type);
				PacketHandler.Receivers.Add(packetHandler.Type, packetHandler);
			}
			ModUtils.Log("Registered {0} packet receivers!", new object[] { PacketHandler.Receivers.Count });
		}

		// Token: 0x06000214 RID: 532
		internal abstract void Handle(Packet packet);
	}
}
