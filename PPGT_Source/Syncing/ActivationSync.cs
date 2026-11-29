using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	/// <summary>
	/// Deterministic activation sync pipeline (single + continuous) with re-entrancy protection.
	/// </summary>
	internal static class ActivationSync
	{
		private static int _remoteDepth;
		private static readonly Dictionary<uint, float> ActiveContinuousLastSeen = new Dictionary<uint, float>();
		private static readonly List<uint> _expiredContinuous = new List<uint>();

		internal static bool IsApplyingRemote => _remoteDepth > 0;

		internal static IDisposable BeginRemoteScope()
		{
			_remoteDepth++;
			return new RemoteScope();
		}

		internal static void Reset()
		{
			_remoteDepth = 0;
			ActiveContinuousLastSeen.Clear();
			_expiredContinuous.Clear();
		}

		internal static void EmitOnce(GameObject target, ushort channel = 0)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemote || target == null)
			{
				return;
			}
			UniqueObject uo = ResolveUniqueObject(target);
			if (uo == null)
			{
				return;
			}
			Packet packet = new Packet(PacketType.ObjectUse);
			packet.Write(uo.ID);
			packet.Write(channel);
			packet.SendToEveryone(1);
		}

		internal static void EmitContinuous(GameObject target, ushort channel = 0)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemote || target == null)
			{
				return;
			}
			UniqueObject uo = ResolveUniqueObject(target);
			if (uo == null)
			{
				return;
			}
			bool isNew = !ActiveContinuousLastSeen.ContainsKey(uo.ID);
			ActiveContinuousLastSeen[uo.ID] = Time.unscaledTime;
			if (isNew)
			{
				Packet packet = new Packet(PacketType.ObjectUseContinuousStart);
				packet.Write(uo.ID);
				packet.Write(channel);
				packet.SendToEveryone(1);
			}
		}

		internal static void TickContinuous()
		{
			if (ActiveContinuousLastSeen.Count == 0)
			{
				return;
			}
			float now = Time.unscaledTime;
			_expiredContinuous.Clear();
			foreach (KeyValuePair<uint, float> kvp in ActiveContinuousLastSeen)
			{
				if (now - kvp.Value > 0.15f)
				{
					_expiredContinuous.Add(kvp.Key);
				}
			}
			for (int i = 0; i < _expiredContinuous.Count; i++)
			{
				uint id = _expiredContinuous[i];
				ActiveContinuousLastSeen.Remove(id);
				if (LobbyManager.LobbyIsExists)
				{
					Packet packet = new Packet(PacketType.ObjectUseContinuousStop);
					packet.Write(id);
					packet.SendToEveryone(1);
				}
			}
		}

		internal static void StopAllContinuous()
		{
			if (ActiveContinuousLastSeen.Count == 0)
			{
				return;
			}
			if (LobbyManager.LobbyIsExists)
			{
				foreach (uint id in ActiveContinuousLastSeen.Keys)
				{
					Packet packet = new Packet(PacketType.ObjectUseContinuousStop);
					packet.Write(id);
					packet.SendToEveryone(1);
				}
			}
			ActiveContinuousLastSeen.Clear();
		}

		internal static void ApplyRemoteOnce(uint id, ushort channel)
		{
			GameObject go;
			PhysicalBehaviour pb;
			if (!SyncCore.TryResolveObject(id, out go, out pb) || go == null)
			{
				return;
			}

			using (BeginRemoteScope())
			{
				ActivationPropagation act = new ActivationPropagation(true, channel, go);
				act.Target = go;
				if (pb != null)
				{
					Utils.Activations.SendOnce(act, pb);
				}
				go.SendMessage("Use", act, SendMessageOptions.DontRequireReceiver);
			}
		}

		internal static void ApplyRemoteContinuousStart(uint id, ushort channel)
		{
			GameObject go;
			PhysicalBehaviour pb;
			if (!SyncCore.TryResolveObject(id, out go, out pb) || go == null)
			{
				return;
			}

			UsingSync usingSync = Utils.GetOrAddComponent<UsingSync>(go);
			usingSync.Channel = channel;
			usingSync.UseContinuous = true;
		}

		internal static void ApplyRemoteContinuousStop(uint id)
		{
			GameObject go;
			PhysicalBehaviour pb;
			if (!SyncCore.TryResolveObject(id, out go, out pb) || go == null)
			{
				return;
			}

			UsingSync usingSync;
			if (go.TryGetComponent<UsingSync>(out usingSync))
			{
				usingSync.UseContinuous = false;
			}
		}

		private static UniqueObject ResolveUniqueObject(GameObject target)
		{
			UniqueObject uo;
			if (target.TryGetComponent<UniqueObject>(out uo))
			{
				return uo;
			}
			return target.GetComponentInParent<UniqueObject>();
		}

		private sealed class RemoteScope : IDisposable
		{
			private bool _disposed;
			public void Dispose()
			{
				if (!_disposed)
				{
					_disposed = true;
					if (_remoteDepth > 0) _remoteDepth--;
				}
			}
		}
	}
}
