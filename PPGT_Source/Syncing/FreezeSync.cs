using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	/// <summary>
	/// Idempotent freeze/unfreeze sync pipeline with FreezeStackController consistency.
	/// </summary>
	internal static class FreezeSync
	{
		private static int _remoteDepth;
		private static readonly Dictionary<uint, bool> LastSentFrozen = new Dictionary<uint, bool>();

		internal static bool IsApplyingRemote => _remoteDepth > 0;

		internal static IDisposable BeginRemoteScope()
		{
			_remoteDepth++;
			return new RemoteScope();
		}

		internal static void Reset()
		{
			_remoteDepth = 0;
			LastSentFrozen.Clear();
		}

		internal static void EmitFreeze(GameObject target, bool frozen)
		{
			if (!LobbyManager.LobbyIsExists || IsApplyingRemote || target == null)
			{
				return;
			}
			UniqueObject uo;
			if (!target.TryGetComponent<UniqueObject>(out uo))
			{
				uo = target.GetComponentInParent<UniqueObject>();
			}
			if (uo == null)
			{
				return;
			}

			bool prev;
			if (LastSentFrozen.TryGetValue(uo.ID, out prev) && prev == frozen)
			{
				return;
			}
			LastSentFrozen[uo.ID] = frozen;

			Packet packet = new Packet(frozen ? PacketType.ObjectFreeze : PacketType.ObjectUnfreeze);
			packet.Write(uo.ID);
			packet.SendToEveryone(1);
		}

		internal static void ApplyRemoteFreeze(uint id, bool frozen)
		{
			GameObject go;
			PhysicalBehaviour pb;
			if (!SyncCore.TryResolveObject(id, out go, out pb) || go == null)
			{
				return;
			}

			LastSentFrozen[id] = frozen;
			using (BeginRemoteScope())
			{
				if (frozen)
				{
					if (go.GetComponent<FreezeBehaviour>() == null)
					{
						go.AddComponent<FreezeBehaviour>();
					}
					if (pb != null && pb.rigidbody != null)
					{
						pb.rigidbody.bodyType = RigidbodyType2D.Static;
						pb.rigidbody.velocity = Vector2.zero;
						pb.rigidbody.angularVelocity = 0f;
					}
					go.BroadcastMessage("OnUserFreeze", SendMessageOptions.DontRequireReceiver);
				}
				else
				{
					FreezeBehaviour[] existing = go.GetComponents<FreezeBehaviour>();
					for (int i = 0; i < existing.Length; i++)
					{
						if (existing[i] != null)
						{
							UnityEngine.Object.Destroy(existing[i]);
						}
					}
					if (pb != null && pb.rigidbody != null)
					{
						FreezeStackController.RequestUnfreeze(pb.rigidbody);
						if (pb.rigidbody.bodyType == RigidbodyType2D.Static)
						{
							pb.rigidbody.bodyType = RigidbodyType2D.Dynamic;
						}
					}
					go.BroadcastMessage("OnUserUnfreeze", SendMessageOptions.DontRequireReceiver);
				}
			}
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
