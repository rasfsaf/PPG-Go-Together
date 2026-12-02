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

		internal static void BeginGlobalDrag()
		{
			if (!LobbyManager.LobbyIsExists || LobbyManager.IsHost || !Settings.CanDragObjects)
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

			var reverseJoints = new Dictionary<Rigidbody2D, List<GameObject>>();
			foreach (Joint2D j in UnityEngine.Object.FindObjectsOfType<Joint2D>())
			{
				if (j == null || j.connectedBody == null) continue;
				List<GameObject> list;
				if (!reverseJoints.TryGetValue(j.connectedBody, out list))
				{
					list = new List<GameObject>(2);
					reverseJoints[j.connectedBody] = list;
				}
				list.Add(j.gameObject);
			}

			var queue = new Queue<GameObject>(roots);
			var visited = new HashSet<GameObject>();
			while (queue.Count > 0 && s_ActiveTargets.Count < 256)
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
					Rigidbody2D dsRb;
					List<GameObject> incoming;
					if (ds.TryGetComponent<Rigidbody2D>(out dsRb) && reverseJoints.TryGetValue(dsRb, out incoming))
					{
						for (int i = 0; i < incoming.Count; i++)
						{
							if (incoming[i] != null && !visited.Contains(incoming[i]))
							{
								queue.Enqueue(incoming[i]);
							}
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

			foreach (DraggingSync target in s_ActiveTargets)
			{
				if (target != null && target.NetworkPhysicalObject != null && target.NetworkPhysicalObject.UniqueObject != null)
				{
					Packet packet = new Packet(PacketType.StartObjectDragging);
					packet.Write(target.NetworkPhysicalObject.UniqueObject.ID);
					packet.SendToEveryone(1);
					target.NetworkPhysicalObject.IsMine = true;
				}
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
