using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT
{
	internal static class HoverBase
	{
		internal static uint LastId { get; private set; }
		private static bool _suppressDestroyPacket;

		internal static void Reset()
		{
			_suppressDestroyPacket = true;
			HoverBase.LastId = 0U;
			HoverBase.Base.Clear();
			HoverBase.Reverse.Clear();
			_suppressDestroyPacket = false;
		}

		internal static void Add(Hover hover)
		{
			if (hover == null || HoverBase.Reverse.ContainsKey(hover))
			{
				return;
			}
			uint id = HoverBase.LastId++;
			HoverBase.Base[id] = hover;
			HoverBase.Reverse[hover] = id;
		}

		internal static void Remove(Hover hover)
		{
			if (hover == null)
			{
				return;
			}
			uint key;
			if (!HoverBase.Reverse.TryGetValue(hover, out key))
			{
				return;
			}
			HoverBase.Reverse.Remove(hover);
			HoverBase.Base.Remove(key);

			if (!_suppressDestroyPacket && LobbyManager.LobbyIsExists)
			{
				Packet packet = new Packet(PacketType.HoverDestroy);
				packet.Write(key);
				packet.SendToEveryone(1);
			}
		}

		internal static void Destroy(uint key)
		{
			Hover hover;
			if (HoverBase.Base.TryGetValue(key, out hover))
			{
				HoverBase.Base.Remove(key);
				if (hover != null)
				{
					HoverBase.Reverse.Remove(hover);
					bool prev = _suppressDestroyPacket;
					_suppressDestroyPacket = true;
					try
					{
						UnityEngine.Object.Destroy(hover);
					}
					finally
					{
						_suppressDestroyPacket = prev;
					}
				}
			}
		}

		private static readonly Dictionary<uint, Hover> Base = new Dictionary<uint, Hover>();
		private static readonly Dictionary<Hover, uint> Reverse = new Dictionary<Hover, uint>();
	}
}
