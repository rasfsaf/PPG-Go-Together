using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x02000025 RID: 37
	[SkipSerialisation]
	[RequireComponent(typeof(NetworkPhysicalObject))]
	internal class DraggingSync : MonoBehaviour
	{
		// Token: 0x17000025 RID: 37
		// (get) Token: 0x06000152 RID: 338 RVA: 0x000089CC File Offset: 0x00006BCC
		// (set) Token: 0x06000153 RID: 339 RVA: 0x000089D4 File Offset: 0x00006BD4
		internal NetworkPhysicalObject NetworkPhysicalObject { get; private set; }

		// Token: 0x06000154 RID: 340 RVA: 0x000089E0 File Offset: 0x00006BE0
		private void Update()
		{
			// Legacy per-object fallback removed in favor of DragTool.OnSelect / OnDeselect + Joint2D graph traversal.
		}

		internal static void BeginGlobalDrag()
		{
			if (!LobbyManager.LobbyIsExists || (!LobbyManager.IsHost && !Settings.CanDragObjects))
			{
				return;
			}
			EndGlobalDrag();

			var roots = new List<GameObject>();
			foreach (PhysicalBehaviour pb in SelectionController.Main.SelectedObjects)
			{
				if (pb != null) roots.Add(pb.gameObject);
			}
			if (roots.Count == 0)
			{
				PhysicalBehaviour held = DragTool.GetHeldObject();
				if (held != null)
				{
					roots.Add(held.gameObject);
				}
			}
			if (roots.Count == 0 && SelectionController.Main.CurrentlyUnderMouse != null)
			{
				roots.Add(SelectionController.Main.CurrentlyUnderMouse.gameObject);
			}
			if (roots.Count == 0)
			{
				return;
			}

			var queue = new Queue<GameObject>(roots);
			var visited = new HashSet<GameObject>();
			while (queue.Count > 0 && s_ActiveTargets.Count < 64)
			{
				GameObject go = queue.Dequeue();
				if (go == null || !go.activeInHierarchy || !visited.Add(go)) continue;

				foreach (DraggingSync ds in go.transform.root.gameObject.GetAllComponents<DraggingSync>())
				{
					if (ds == null || !ds.gameObject.activeInHierarchy) continue;
					if (!s_ActiveTargets.Contains(ds))
					{
						s_ActiveTargets.Add(ds);
					}
					foreach (Joint2D j in ds.GetComponents<Joint2D>())
					{
						if (j != null && j.connectedBody != null && !visited.Contains(j.connectedBody.gameObject))
						{
							queue.Enqueue(j.connectedBody.gameObject);
						}
					}
					GripBehaviour gripBehaviour;
					if (ds.TryGetComponent<GripBehaviour>(out gripBehaviour) && gripBehaviour.isHolding && gripBehaviour.CurrentlyHolding != null)
					{
						queue.Enqueue(gripBehaviour.CurrentlyHolding.gameObject);
					}
					GripInfo gripInfo;
					if (ds.TryGetComponent<GripInfo>(out gripInfo) && gripInfo.IsGripped && gripInfo.Root != null)
					{
						queue.Enqueue(gripInfo.Root.gameObject);
					}
				}
			}

			List<uint> draggedIds = new List<uint>();
			uint maxEpoch = 0;
			foreach (DraggingSync target in s_ActiveTargets)
			{
				if (target != null && target.NetworkPhysicalObject != null && target.NetworkPhysicalObject.UniqueObject != null)
				{
					uint objId = target.NetworkPhysicalObject.UniqueObject.ID;
					Packet packet = new Packet(PacketType.StartObjectDragging);
					packet.Write(objId);
					packet.SendToEveryone(1);
					target.NetworkPhysicalObject.IsMine = true;
					draggedIds.Add(objId);
					if (target.NetworkPhysicalObject.AuthorityEpoch > maxEpoch)
					{
						maxEpoch = target.NetworkPhysicalObject.AuthorityEpoch;
					}
				}
			}
			if (draggedIds.Count > 0)
			{
				IslandAuthority.ClaimObjects(draggedIds, maxEpoch, assignToBestIfUnowned: false);
			}
		}

		internal static void EndGlobalDrag()
		{
			if (s_ActiveTargets.Count == 0)
			{
				return;
			}
			foreach (DraggingSync target in s_ActiveTargets)
			{
				if (target != null && target.NetworkPhysicalObject != null && target.NetworkPhysicalObject.UniqueObject != null)
				{
					if (Global.main.Paused)
					{
						if (target.NetworkPhysicalObject.TransformSync != null)
						{
							target.NetworkPhysicalObject.TransformSync.ForcedSend();
						}
					}
					else if (target.NetworkPhysicalObject.RigidbodySync != null)
					{
						target.NetworkPhysicalObject.RigidbodySync.SendImmediateReliable();
					}

					Packet packet = new Packet(PacketType.StopObjectDragging);
					packet.Write(target.NetworkPhysicalObject.UniqueObject.ID);
					packet.SendToEveryone(1);
					target.NetworkPhysicalObject.IsMine = LobbyManager.IsHost;
				}
			}
			s_ActiveTargets.Clear();
		}

		private static readonly List<DraggingSync> s_ActiveTargets = new List<DraggingSync>();

		// Token: 0x06000155 RID: 341 RVA: 0x00008B9C File Offset: 0x00006D9C
		private void OnMouseEnter()
		{
			this.m_Pointed = true;
		}

		// Token: 0x06000156 RID: 342 RVA: 0x00008BA5 File Offset: 0x00006DA5
		private void OnMouseExit()
		{
			this.m_Pointed = false;
		}

		// Token: 0x06000157 RID: 343 RVA: 0x00008BB0 File Offset: 0x00006DB0
		private void AddTargets(GameObject gameObj)
		{
			if (gameObj.activeSelf)
			{
				foreach (DraggingSync draggingSync in gameObj.transform.root.gameObject.GetAllComponents<DraggingSync>())
				{
					if (draggingSync.gameObject.activeSelf)
					{
						if (!this.m_Targets.Contains(draggingSync))
						{
							this.m_Targets.Add(draggingSync);
						}
						GripBehaviour gripBehaviour;
						if (draggingSync.TryGetComponent<GripBehaviour>(out gripBehaviour) && gripBehaviour.isHolding)
						{
							foreach (DraggingSync draggingSync2 in gripBehaviour.CurrentlyHolding.transform.root.gameObject.GetAllComponents<DraggingSync>())
							{
								if (!this.m_Targets.Contains(draggingSync2))
								{
									this.m_Targets.Add(draggingSync2);
								}
							}
						}
						GripInfo gripInfo;
						if (draggingSync.TryGetComponent<GripInfo>(out gripInfo) && gripInfo.IsGripped)
						{
							this.AddTargets(gripInfo.Root.gameObject);
						}
					}
				}
			}
		}

		// Token: 0x06000158 RID: 344 RVA: 0x00008CE0 File Offset: 0x00006EE0
		internal void Initialize(NetworkPhysicalObject networkPhysicalObject)
		{
			if (this.m_Initialized)
			{
				return;
			}
			this.NetworkPhysicalObject = networkPhysicalObject;
			this.m_Initialized = true;
		}

		// Token: 0x04000084 RID: 132
		private readonly List<DraggingSync> m_Targets = new List<DraggingSync>();

		// Token: 0x04000085 RID: 133
		private bool m_Dragging;

		// Token: 0x04000086 RID: 134
		private bool m_Initialized;

		// Token: 0x04000087 RID: 135
		private bool m_Pointed;
	}
}
