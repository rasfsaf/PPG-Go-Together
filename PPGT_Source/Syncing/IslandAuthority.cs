using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.Network;
using PPGT.Protocol;
using UnityEngine;

namespace PPGT.Syncing
{
	/// <summary>
	/// Client-side FPS/stability telemetry reporter and distributed island authority coordinator.
	/// </summary>
	internal static class IslandAuthority
	{
		private struct OwnerState
		{
			internal uint OwnerId;
			internal uint Epoch;
		}

		private static readonly Dictionary<uint, OwnerState> Owners = new Dictionary<uint, OwnerState>();
		private static readonly Dictionary<uint, float> PlayerScores = new Dictionary<uint, float>();
		private static readonly Dictionary<uint, float> ClaimCooldowns = new Dictionary<uint, float>();

		private static float _emaFps = 60f;
		private static float _emaVariance;
		private static float _telemetryTimer;

		internal static void Reset()
		{
			Owners.Clear();
			PlayerScores.Clear();
			ClaimCooldowns.Clear();
			_emaFps = 60f;
			_emaVariance = 0f;
			_telemetryTimer = 0f;
		}

		internal static void TickTelemetry()
		{
			if (!LobbyManager.LobbyIsExists || !NetworkClient.IsConnected)
			{
				return;
			}

			float dt = Time.unscaledDeltaTime;
			if (dt > 0.0001f && dt < 0.5f)
			{
				float instFps = 1f / dt;
				float diff = instFps - _emaFps;
				_emaFps += 0.1f * diff;
				_emaVariance += 0.1f * (diff * diff - _emaVariance);
			}

			_telemetryTimer += dt;
			if (_telemetryTimer < 0.5f)
			{
				return;
			}
			_telemetryTimer = 0f;

			ushort activeBodies = CountActiveBodies();
			float jitter = Mathf.Sqrt(Mathf.Max(0f, _emaVariance));
			ushort rttMs = (ushort)Mathf.Clamp(NetworkClient.PingMs, 0, ushort.MaxValue);

			NetworkClient.SendControl(ControlOp.C2S_ClientTelemetry, w =>
			{
				w.Write(_emaFps);
				w.Write(jitter);
				w.Write(activeBodies);
				w.Write(rttMs);
			});
		}

		private static ushort CountActiveBodies()
		{
			return NetworkPhysicalObject.CountActiveMineBodies();
		}

		internal static void HandleBalancerScores(System.IO.BinaryReader r)
		{
			ushort count = r.ReadUInt16();
			PlayerScores.Clear();
			for (int i = 0; i < count; i++)
			{
				uint pid = r.ReadUInt32();
				float score = r.ReadSingle();
				PlayerScores[pid] = score;
			}
		}

		internal static void HandleIslandAuthority(System.IO.BinaryReader r)
		{
			uint ownerId = r.ReadUInt32();
			uint epoch = r.ReadUInt32();
			ushort count = r.ReadUInt16();

			for (int i = 0; i < count; i++)
			{
				uint objId = r.ReadUInt32();
				if (Owners.TryGetValue(objId, out OwnerState current) && epoch < current.Epoch)
				{
					continue;
				}
				Owners[objId] = new OwnerState { OwnerId = ownerId, Epoch = epoch };

				if (NetworkPhysicalObject.TryGet(objId, out NetworkPhysicalObject npo) && npo != null)
				{
					npo.ApplyAuthority(ownerId, epoch);
				}
			}
		}

		internal static void RegisterSpawnedIslandGroup(List<uint> objectIds)
		{
			if (!LobbyManager.LobbyIsExists || objectIds == null || objectIds.Count == 0)
			{
				return;
			}
			List<uint> unowned = null;
			for (int i = 0; i < objectIds.Count; i++)
			{
				uint id = objectIds[i];
				if (id != 0U && !Owners.ContainsKey(id))
				{
					if (unowned == null) unowned = new List<uint>();
					unowned.Add(id);
				}
			}
			if (unowned != null && unowned.Count > 0)
			{
				ClaimObjects(unowned, expectedEpoch: 0U, assignToBestIfUnowned: true);
			}
		}

		internal static void ClaimObjects(List<uint> objectIds, uint expectedEpoch, bool assignToBestIfUnowned)
		{
			if (!LobbyManager.LobbyIsExists || objectIds == null || objectIds.Count == 0)
			{
				return;
			}
			int count = Mathf.Min(objectIds.Count, 2048);
			NetworkClient.SendControl(ControlOp.C2S_ClaimIsland, w =>
			{
				w.Write(expectedEpoch);
				w.Write(assignToBestIfUnowned);
				w.Write((ushort)count);
				for (int i = 0; i < count; i++)
				{
					w.Write(objectIds[i]);
				}
			});
		}

		internal static uint GetOwner(uint objectId)
		{
			return Owners.TryGetValue(objectId, out OwnerState st) ? st.OwnerId : LobbyManager.HostPlayerId;
		}

		internal static uint GetEpoch(uint objectId)
		{
			return Owners.TryGetValue(objectId, out OwnerState st) ? st.Epoch : 0U;
		}

		internal static float GetPlayerScore(uint playerId)
		{
			return PlayerScores.TryGetValue(playerId, out float s) ? s : 50f;
		}

		/// <summary>
		/// Broadphase lookahead: before two islands owned by different players collide,
		/// the deterministic winner claims the approaching island so both simulate in one Box2D world.
		/// </summary>
		internal static void CheckLookaheadMerge(NetworkPhysicalObject myNpo, Rigidbody2D rb)
		{
			if (!LobbyManager.LobbyIsExists || myNpo == null || rb == null || myNpo.UniqueObject == null)
			{
				return;
			}
			if (rb.velocity.sqrMagnitude < 0.25f)
			{
				return;
			}

			int rootKey = myNpo.transform.root.gameObject.GetInstanceID();
			float now = Time.unscaledTime;
			if (ClaimCooldowns.TryGetValue((uint)rootKey, out float nextAllowed) && now < nextAllowed)
			{
				return;
			}
			ClaimCooldowns[(uint)rootKey] = now + 0.30f;

			float lookaheadSec = Mathf.Clamp(NetworkClient.PingMs * 0.001f + 0.06f, 0.06f, 0.25f);
			Vector2 displacement = rb.velocity * lookaheadSec + 0.5f * Physics2D.gravity * (rb.gravityScale * lookaheadSec * lookaheadSec);
			float distance = displacement.magnitude;
			if (distance < 0.05f)
			{
				return;
			}

			Vector2 direction = displacement / distance;
			Vector2 boxSize = new Vector2(1.0f, 1.0f);
			RaycastHit2D[] hits = Physics2D.BoxCastAll(rb.worldCenterOfMass, boxSize, 0f, direction, distance + 0.35f);
			if (hits == null || hits.Length == 0)
			{
				return;
			}

			uint myId = LobbyManager.MyPlayerId;
			float myScore = GetPlayerScore(myId);
			List<NetworkPhysicalObject> mergeRoots = null;
			uint maxEpoch = myNpo.AuthorityEpoch;

			for (int i = 0; i < hits.Length; i++)
			{
				Collider2D col = hits[i].collider;
				if (col == null) continue;
				NetworkPhysicalObject other = col.GetComponentInParent<NetworkPhysicalObject>();
				if (other == null || other.IsMine || other.UniqueObject == null || other.UniqueObject.ID == 0U)
				{
					continue;
				}
				if (other.transform.root == myNpo.transform.root)
				{
					continue;
				}

				uint otherOwner = other.OwnerPlayerId != 0 ? other.OwnerPlayerId : LobbyManager.HostPlayerId;
				if (otherOwner == myId)
				{
					continue;
				}

				// Predictive Wakeup: wake the whole approaching island to Dynamic for ~120ms before contact
				foreach (NetworkPhysicalObject part in other.transform.root.gameObject.GetAllComponents<NetworkPhysicalObject>())
				{
					if (part != null && part.RigidbodySync != null)
					{
						part.RigidbodySync.TriggerPredictiveWakeup(0.12f);
					}
				}

				float otherScore = GetPlayerScore(otherOwner);
				bool iWin = myScore > otherScore * 1.25f || (Mathf.Abs(myScore - otherScore) <= otherScore * 0.25f && myId < otherOwner);
				if (!iWin)
				{
					continue;
				}

				if (mergeRoots == null)
				{
					mergeRoots = new List<NetworkPhysicalObject> { myNpo };
				}
				if (!mergeRoots.Contains(other))
				{
					mergeRoots.Add(other);
				}
				if (other.AuthorityEpoch > maxEpoch)
				{
					maxEpoch = other.AuthorityEpoch;
				}
			}

			if (mergeRoots != null && mergeRoots.Count > 1)
			{
				List<uint> mergeIds = CollectConnectedIslandIds(mergeRoots, ref maxEpoch);
				if (mergeIds.Count > 1)
				{
					for (int i = 0; i < mergeRoots.Count; i++)
					{
						if (mergeRoots[i] != null)
						{
							ClaimCooldowns[(uint)mergeRoots[i].transform.root.gameObject.GetInstanceID()] = now + 0.35f;
						}
					}
					ClaimObjects(mergeIds, maxEpoch, assignToBestIfUnowned: false);
				}
			}
		}

		private static List<uint> CollectConnectedIslandIds(List<NetworkPhysicalObject> seeds, ref uint maxEpoch)
		{
			var ids = new List<uint>();
			var visited = new HashSet<GameObject>();
			var queue = new Queue<GameObject>();
			for (int i = 0; i < seeds.Count; i++)
			{
				if (seeds[i] != null) queue.Enqueue(seeds[i].gameObject);
			}

			while (queue.Count > 0 && ids.Count < 256)
			{
				GameObject go = queue.Dequeue();
				if (go == null || !go.activeInHierarchy || !visited.Add(go)) continue;

				foreach (NetworkPhysicalObject npo in go.transform.root.gameObject.GetAllComponents<NetworkPhysicalObject>())
				{
					if (npo == null || npo.UniqueObject == null || npo.UniqueObject.ID == 0U) continue;
					if (!ids.Contains(npo.UniqueObject.ID))
					{
						ids.Add(npo.UniqueObject.ID);
						if (npo.AuthorityEpoch > maxEpoch) maxEpoch = npo.AuthorityEpoch;
					}
					foreach (Joint2D j in npo.GetComponents<Joint2D>())
					{
						if (j != null && j.connectedBody != null && !visited.Contains(j.connectedBody.gameObject))
						{
							queue.Enqueue(j.connectedBody.gameObject);
						}
					}
					GripBehaviour gb;
					if (npo.TryGetComponent<GripBehaviour>(out gb) && gb.isHolding && gb.CurrentlyHolding != null)
					{
						queue.Enqueue(gb.CurrentlyHolding.gameObject);
					}
				}
			}
			return ids;
		}
	}
}
