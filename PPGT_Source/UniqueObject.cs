using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using UnityEngine;

namespace PPGT
{
	[SkipSerialisation]
	internal class UniqueObject : MonoBehaviour
	{
		internal static uint LastId { get; private set; }
		internal uint ID { get; private set; }

		private void Awake()
		{
			if (UniqueObject.HasOverride)
			{
				this.ID = UniqueObject.OverrideNextId++;
			}
			else
			{
				uint prefix = UniqueObject.ActiveScopePrefix & 0xFu;
				uint seq = ++UniqueObject.ScopeCounters[prefix];
				this.ID = (prefix << 28) | (seq & 0x0FFFFFFFu);
			}
			UniqueObject.LastId = this.ID;
			this.Register();
		}

		internal void Register()
		{
			if (this.ID != 0U)
			{
				UniqueObject.Base[this.ID] = this;
			}
		}

		internal static uint BeginPlayerScope()
		{
			uint scopeIndex = LobbyManager.LobbyIsExists ? ((uint)LobbyManager.MySlot + 1U) : 0U;
			return UniqueObject.BeginScope(scopeIndex);
		}

		internal static uint BeginScope(uint scopeIndex)
		{
			uint prefix = scopeIndex & 0xFu;
			UniqueObject.HasOverride = false;
			UniqueObject.ActiveScopePrefix = prefix;
			uint nextSeq = UniqueObject.ScopeCounters[prefix] + 1U;
			return (prefix << 28) | (nextSeq & 0x0FFFFFFFu);
		}

		internal static bool IsRemoteSpawning => UniqueObject.HasOverride;

		internal static void BeginForcedScope(uint baseId)
		{
			UniqueObject.HasOverride = true;
			UniqueObject.OverrideNextId = baseId;
		}

		internal static void EndScope()
		{
			UniqueObject.HasOverride = false;
			UniqueObject.ActiveScopePrefix = 0U;
		}

		internal static bool TryGet(uint id, out UniqueObject obj)
		{
			if (UniqueObject.Base.TryGetValue(id, out obj) && obj != null)
			{
				return true;
			}
			obj = null;
			return false;
		}

		/// <summary>
		/// Clears scene object registry on map reload/clear without resetting monotonic per-slot counters
		/// so in-flight or newly spawned IDs never collide with previous objects in the same session.
		/// </summary>
		internal static void ClearSceneObjects()
		{
			UniqueObject.LastId = 0U;
			UniqueObject.ActiveScopePrefix = 0U;
			UniqueObject.HasOverride = false;
			UniqueObject.OverrideNextId = 0U;
			UniqueObject.Base.Clear();
		}

		/// <summary>
		/// Full reset when leaving a room or returning to the main menu.
		/// </summary>
		internal static void Reset()
		{
			ClearSceneObjects();
			Array.Clear(UniqueObject.ScopeCounters, 0, UniqueObject.ScopeCounters.Length);
		}

		private void OnDestroy()
		{
			if (UniqueObject.Base.TryGetValue(this.ID, out UniqueObject current) && current == this)
			{
				UniqueObject.Base.Remove(this.ID);
			}
		}

		private static readonly uint[] ScopeCounters = new uint[16];
		private static uint ActiveScopePrefix;
		private static bool HasOverride;
		private static uint OverrideNextId;

		internal static readonly Dictionary<uint, UniqueObject> Base = new Dictionary<uint, UniqueObject>();
	}
}
