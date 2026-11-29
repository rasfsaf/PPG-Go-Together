using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PPGT.LobbySystem;
using PPGT.Syncing;
using UnityEngine;

namespace PPGT
{
	// Token: 0x0200000D RID: 13
	internal static class ModUtils
	{
		// Token: 0x06000048 RID: 72 RVA: 0x000034CB File Offset: 0x000016CB
		private static readonly object SyncLogLock = new object();
		private static string SyncLogPath;

		internal static void Log(object message, params object[] args)
		{
			string formatted = (args != null && args.Length > 0)
				? string.Format(message != null ? message.ToString() : string.Empty, args)
				: (message != null ? message.ToString() : string.Empty);
			Console.WriteLine("\n------------------ [PPGT] ------------------\n{0}\n", formatted);
			try
			{
				lock (SyncLogLock)
				{
					if (SyncLogPath == null)
					{
						SyncLogPath = System.IO.Path.Combine(Application.persistentDataPath, "PPGT_sync.log");
						System.IO.File.WriteAllText(SyncLogPath, string.Format("[{0:HH:mm:ss.fff}] === PPGT Sync Log Started ===\n", DateTime.Now));
					}
					System.IO.File.AppendAllText(SyncLogPath, string.Format("[{0:HH:mm:ss.fff}] {1}\n", DateTime.Now, formatted));
				}
			}
			catch
			{
			}
		}

		// Token: 0x06000049 RID: 73 RVA: 0x000034E0 File Offset: 0x000016E0
		internal static IEnumerable<T> GetAllComponents<T>(this GameObject gameObject) where T : Component
		{
			List<T> list = new List<T>();
			list.AddRange(gameObject.GetComponents<T>());
			for (int i = 0; i < gameObject.transform.childCount; i++)
			{
				list.AddRange(gameObject.transform.GetChild(i).gameObject.GetAllComponents<T>());
			}
			return list;
		}

		// Token: 0x0600004A RID: 74 RVA: 0x00003534 File Offset: 0x00001734
		internal static void MakeSyncable(GameObject gameObject)
		{
			SyncCore.EnsureSyncable(gameObject);
		}

		internal static void Spawn(SpawnableAsset asset, bool flipped, Vector2 position)
		{
			if (asset == null)
			{
				return;
			}
			GameObject gameObject;
			if (CatalogBehaviour.Main != null)
			{
				SpawnableAsset previousSelected = CatalogBehaviour.Main.SelectedItem;
				CatalogBehaviour.Main.SelectedItem = asset;
				try
				{
					bool isFlipped = flipped;
					gameObject = CatalogBehaviour.Main.PerformInstantiation(asset, position, ref isFlipped, 0f);
				}
				finally
				{
					CatalogBehaviour.Main.SelectedItem = previousSelected;
				}
			}
			else
			{
				gameObject = UnityEngine.Object.Instantiate<GameObject>(asset.Prefab, position, Quaternion.identity);
			}

			if (gameObject == null)
			{
				return;
			}

			if (flipped)
			{
				Vector3 localScale = gameObject.transform.localScale;
				localScale.x *= -1f;
				gameObject.transform.localScale = localScale;
			}

			Utils.GetOrAddComponent<DeregisterBehaviour>(gameObject);
			Utils.GetOrAddComponent<TexturePackApplier>(gameObject);
			Utils.GetOrAddComponent<AudioSourceTimeScaleBehaviour>(gameObject);
			Utils.GetOrAddComponent<SerialiseInstructions>(gameObject).OriginalSpawnableAsset = asset;
			gameObject.name = asset.name;

			if (!CatalogBehaviour.SpawnedGameObjects.Contains(gameObject))
			{
				CatalogBehaviour.SpawnedGameObjects.Add(gameObject);
			}

			SyncCore.EnsureSyncable(gameObject);

			try
			{
				ModdingApi.Events.OnItemSpawned.Invoke(new UserSpawnEventArgs(gameObject, asset));
			}
			catch
			{
			}
		}

		// Token: 0x0600004C RID: 76 RVA: 0x00003748 File Offset: 0x00001948
		internal static void SendMessage(GameObject target, string methodName, object[] parameters, Type[] ignoredTypes)
		{
			foreach (MonoBehaviour monoBehaviour in target.GetComponents<MonoBehaviour>())
			{
				if (!ignoredTypes.Contains(monoBehaviour.GetType()))
				{
					MethodInfo method = monoBehaviour.GetType().GetMethod(methodName);
					if (method != null)
					{
						method.Invoke(monoBehaviour, parameters);
					}
				}
			}
		}

		// Token: 0x0600004D RID: 77 RVA: 0x0000379C File Offset: 0x0000199C
		internal static ObjectFieldsData Convert(GameObject gameObject)
		{
			ObjectFieldsData objectFieldsData = new ObjectFieldsData();
			List<FieldInfo> list = new List<FieldInfo>();
			foreach (MonoBehaviour monoBehaviour in gameObject.GetComponents<MonoBehaviour>())
			{
				if (!(monoBehaviour is PhysicalBehaviour))
				{
					foreach (FieldInfo fieldInfo in monoBehaviour.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
					{
						if ((!(fieldInfo.FieldType != typeof(bool)) || !(fieldInfo.FieldType != typeof(float)) || !(fieldInfo.FieldType != typeof(int)) || !(fieldInfo.FieldType != typeof(string)) || !(fieldInfo.FieldType != typeof(Color)) || fieldInfo.FieldType.IsEnum) && fieldInfo.GetCustomAttributes(typeof(ObsoleteAttribute), true).Length == 0 && fieldInfo.GetCustomAttributes(typeof(NonSerializedAttribute), true).Length == 0 && fieldInfo.GetCustomAttributes(typeof(SkipSerialisationAttribute), true).Length == 0)
						{
							list.Add(fieldInfo);
						}
					}
				}
			}
			objectFieldsData.ClassNames = new string[list.Count];
			objectFieldsData.FieldNames = new string[list.Count];
			objectFieldsData.FieldValues = new object[list.Count];
			for (int k = 0; k < list.Count; k++)
			{
				objectFieldsData.ClassNames[k] = list[k].DeclaringType.AssemblyQualifiedName;
				objectFieldsData.FieldNames[k] = list[k].Name;
				objectFieldsData.FieldValues[k] = list[k].GetValue(gameObject.GetComponent(list[k].DeclaringType));
			}
			return objectFieldsData;
		}

		// Token: 0x0600004E RID: 78 RVA: 0x00003981 File Offset: 0x00001B81
		internal static bool Approximately(float a, float b, float tolerance = 0.001f)
		{
			return Mathf.Abs(a - b) < tolerance;
		}
	}
}
