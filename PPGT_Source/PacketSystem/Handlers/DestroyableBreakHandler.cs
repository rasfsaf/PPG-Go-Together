using System.Reflection;
using PPGT.Protocol;
using UnityEngine;
using UnityEngine.Events;

namespace PPGT.PacketSystem.Handlers
{
	internal class DestroyableBreakHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.DestroyableBreak;

		internal override void Handle(Packet packet)
		{
			uint id = packet.ReadUInt();
			uint baseId = packet.ReadUInt();
			CoroutineHost.DelayedCoroutine(PPGT.Syncing.RigidbodySync.PlaybackBufferDelay, delegate
			{
				UniqueObject uniqueObject;
				DestroyableBehaviour destroyableBehaviour;
				if (!UniqueObject.Base.TryGetValue(id, out uniqueObject) || uniqueObject == null || !uniqueObject.TryGetComponent<DestroyableBehaviour>(out destroyableBehaviour) || destroyableBehaviour == null)
				{
					return;
				}
				FieldInfo field = typeof(DestroyableBehaviour).GetField("broken", BindingFlags.Instance | BindingFlags.NonPublic);
				if ((bool)field.GetValue(destroyableBehaviour))
				{
					return;
				}
				field.SetValue(destroyableBehaviour, true);
				GameObject gameObject = UnityEngine.Object.Instantiate<GameObject>(destroyableBehaviour.DebrisPrefab, destroyableBehaviour.transform.position, destroyableBehaviour.transform.rotation);
				UniqueObject.BeginForcedScope(baseId);
				try
				{
					typeof(DestroyableBehaviour).GetMethod("OnDebrisCreated", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(destroyableBehaviour, new object[]
					{
						gameObject,
						Vector2.zero
					});
				}
				finally
				{
					UniqueObject.EndScope();
				}
				UnityEvent onBreak = destroyableBehaviour.OnBreak;
				if (onBreak != null)
				{
					onBreak.Invoke();
				}
			});
		}
	}
}
