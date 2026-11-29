using System;
using System.Collections.Generic;
using System.Reflection;
using PPGT.LobbySystem;
using UnityEngine;

namespace PPGT.Syncing
{
	/// <summary>
	/// Central object-sync registry and lifecycle coordinator.
	/// </summary>
	internal static class SyncCore
	{
		private static readonly FieldInfo LockNameField = typeof(ContraptionSavePoint).GetField("lockName", BindingFlags.Instance | BindingFlags.NonPublic);

		internal static bool IsSavingContraption()
		{
			if (ContraptionSavePoint.Main == null || LockNameField == null)
			{
				return false;
			}
			try
			{
				return (bool)LockNameField.GetValue(ContraptionSavePoint.Main);
			}
			catch
			{
				return false;
			}
		}

		internal static void EnsureSyncable(GameObject gameObject)
		{
			if (!LobbyManager.LobbyIsExists || gameObject == null || IsSavingContraption())
			{
				return;
			}

			List<uint> islandIds = new List<uint>();
			foreach (PhysicalBehaviour physicalBehaviour in gameObject.GetAllComponents<PhysicalBehaviour>())
			{
				if (physicalBehaviour == null) continue;
				GameObject go = physicalBehaviour.gameObject;
				Utils.GetOrAddComponent<GripInfo>(go);
				Utils.GetOrAddComponent<JointSync>(go);
				UniqueObject uo = Utils.GetOrAddComponent<UniqueObject>(go);
				uo.Register();
				if (uo.ID != 0U)
				{
					islandIds.Add(uo.ID);
				}
				NetworkPhysicalObject npo = Utils.GetOrAddComponent<NetworkPhysicalObject>(go);
				npo.Register();
				Utils.GetOrAddComponent<DraggingSync>(go).Initialize(npo);
				Utils.GetOrAddComponent<MessagesSync>(go);
				Utils.GetOrAddComponent<UsingSync>(go);
				if (go.GetComponent<RandomSpriteBehaviour>() != null)
				{
					Utils.GetOrAddComponent<RandomSpriteSync>(go);
				}
				if (go.GetComponent<LimbBehaviour>() != null)
				{
					Utils.GetOrAddComponent<LimbSync>(go);
				}
			}

			if (gameObject.GetComponent<PersonBehaviour>() != null)
			{
				Utils.GetOrAddComponent<PersonSync>(gameObject);
			}
			Utils.GetOrAddComponent<UniqueObject>(gameObject).Register();

			foreach (Joint2D joint2D in gameObject.GetAllComponents<Joint2D>())
			{
				if (joint2D != null)
				{
					JointBase.Add(joint2D);
				}
			}

			if (islandIds.Count > 0 && !UniqueObject.IsRemoteSpawning)
			{
				IslandAuthority.RegisterSpawnedIslandGroup(islandIds);
			}
		}

		internal static bool TryResolveObject(uint id, out GameObject gameObject, out PhysicalBehaviour physicalBehaviour)
		{
			NetworkPhysicalObject npo;
			if (NetworkPhysicalObject.TryGet(id, out npo) && npo != null)
			{
				gameObject = npo.gameObject;
				physicalBehaviour = npo.PhysicalBehaviour;
				return true;
			}

			UniqueObject uo;
			if (UniqueObject.TryGet(id, out uo))
			{
				gameObject = uo.gameObject;
				physicalBehaviour = uo.GetComponent<PhysicalBehaviour>();
				return true;
			}

			gameObject = null;
			physicalBehaviour = null;
			return false;
		}

		internal static void ResetSceneState()
		{
			UniqueObject.ClearSceneObjects();
			HoverBase.Reset();
			JointBase.Reset();
			NetworkPhysicalObject.Clear();
			IslandAuthority.Reset();
			ActivationSync.Reset();
			FreezeSync.Reset();
		}
	}
}
