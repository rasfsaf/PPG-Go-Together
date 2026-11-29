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
		private static readonly HashSet<uint> ActiveContinuousIds = new HashSet<uint>();
		private static int _lastEmitFrame = -1;
		private static readonly HashSet<ulong> EmittedThisFrame = new HashSet<ulong>();

		internal static bool IsApplyingRemote => _remoteDepth > 0;

		internal static IDisposable BeginRemoteScope()
		{
			_remoteDepth++;
			return new RemoteScope();
		}

		internal static void Reset()
		{
			_remoteDepth = 0;
			ActiveContinuousIds.Clear();
			_lastEmitFrame = -1;
			EmittedThisFrame.Clear();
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
			int frame = Time.frameCount;
			if (_lastEmitFrame != frame)
			{
				_lastEmitFrame = frame;
				EmittedThisFrame.Clear();
			}
			ulong key = ((ulong)uo.ID << 16) | channel;
			if (!EmittedThisFrame.Add(key))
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
			if (ActiveContinuousIds.Add(uo.ID))
			{
				Packet packet = new Packet(PacketType.ObjectUseContinuousStart);
				packet.Write(uo.ID);
				packet.Write(channel);
				packet.SendToEveryone(1);
			}
		}

		internal static void StopAllContinuous()
		{
			if (ActiveContinuousIds.Count == 0)
			{
				return;
			}
			if (LobbyManager.LobbyIsExists)
			{
				foreach (uint id in ActiveContinuousIds)
				{
					Packet packet = new Packet(PacketType.ObjectUseContinuousStop);
					packet.Write(id);
					packet.SendToEveryone(1);
				}
			}
			ActiveContinuousIds.Clear();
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
				else
				{
					go.SendMessage("Use", act, SendMessageOptions.DontRequireReceiver);
				}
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
