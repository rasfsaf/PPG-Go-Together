using System;
using System.Collections.Generic;
using UnityEngine;

namespace PPGT
{
	// Token: 0x0200000B RID: 11
	internal static class JointBase
	{
		// Token: 0x1700000D RID: 13
		// (get) Token: 0x0600003D RID: 61 RVA: 0x000032B1 File Offset: 0x000014B1
		// (set) Token: 0x0600003E RID: 62 RVA: 0x000032B8 File Offset: 0x000014B8
		internal static uint LastId { get; private set; }

		// Token: 0x0600003F RID: 63 RVA: 0x000032C0 File Offset: 0x000014C0
		internal static void Reset()
		{
			JointBase.LastId = 0U;
			JointBase.Base.Clear();
		}

		// Token: 0x06000040 RID: 64 RVA: 0x000032D2 File Offset: 0x000014D2
		internal static uint Add(Joint2D joint)
		{
			if (!JointBase.Base.ContainsValue(joint))
			{
				JointBase.Base.Add(JointBase.LastId++, joint);
			}
			return JointBase.LastId;
		}

		// Token: 0x06000041 RID: 65 RVA: 0x00003300 File Offset: 0x00001500
		internal static bool TryGetId(Joint2D joint, out uint id)
		{
			foreach (KeyValuePair<uint, Joint2D> keyValuePair in JointBase.Base)
			{
				if (keyValuePair.Value == joint)
				{
					id = keyValuePair.Key;
					return true;
				}
			}
			id = 0U;
			return false;
		}

		// Token: 0x06000042 RID: 66 RVA: 0x00003370 File Offset: 0x00001570
		internal static bool TryGetJoint(uint id, out Joint2D joint)
		{
			foreach (KeyValuePair<uint, Joint2D> keyValuePair in JointBase.Base)
			{
				if (keyValuePair.Key == id)
				{
					joint = keyValuePair.Value;
					return true;
				}
			}
			joint = null;
			return false;
		}

		// Token: 0x06000043 RID: 67 RVA: 0x000033D8 File Offset: 0x000015D8
		internal static void Remove(uint id)
		{
			if (JointBase.Base.ContainsKey(id))
			{
				JointBase.Base.Remove(id);
			}
		}

		// Token: 0x04000024 RID: 36
		private static readonly Dictionary<uint, Joint2D> Base = new Dictionary<uint, Joint2D>();
	}
}
