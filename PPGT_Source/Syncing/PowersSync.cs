using System;
using System.Collections;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using PPGT.Protocol;
using UnityEngine;

namespace PPGT.Syncing
{
	// Token: 0x0200002C RID: 44
	internal class PowersSync : MonoBehaviour
	{
		// Token: 0x06000198 RID: 408 RVA: 0x000096D8 File Offset: 0x000078D8
		private void Awake()
		{
			PowersSync.Instance = this;
			base.StartCoroutine(this.Sync());
			base.StartCoroutine(this.Refresh());
		}

		// Token: 0x06000199 RID: 409 RVA: 0x000096FC File Offset: 0x000078FC
		private void Update()
		{
			this.UpdatePositions();
			if (DialogBox.IsAnyDialogboxOpen || Global.ActiveUiBlock || Global.main.UILock || TriggerEditorBehaviour.IsBeingEdited || Patcher.SelectedPowerIndex == -1 || Patcher.SelectedPowerIndex == 3 || Patcher.SelectedPowerIndex == 4)
			{
				this.m_Active = false;
				return;
			}
			this.m_Active = Input.GetMouseButton(0);
			if (Input.GetMouseButtonDown(0))
			{
				Packet packet = new Packet(PacketType.PowerSpawn);
				packet.WritePlayerId(LobbyManager.MyPlayerId);
				packet.Write((ushort)Patcher.SelectedPowerIndex);
				packet.Write(Global.main.MousePosition);
				packet.SendToEveryone(1);
			}
			if (Input.GetMouseButtonUp(0))
			{
				Packet packet2 = new Packet(PacketType.PowerDestroy);
				packet2.WritePlayerId(LobbyManager.MyPlayerId);
				packet2.SendToEveryone(1);
			}
		}

		// Token: 0x0600019A RID: 410 RVA: 0x000097B8 File Offset: 0x000079B8
		private void FixedUpdate()
		{
			if (this.m_Active)
			{
				this.m_MouseMovement = new Vector2(Global.main.MousePosition.x - this.m_OldMousePos.x, Global.main.MousePosition.y - this.m_OldMousePos.y) * 45f;
				this.m_OldMousePos = Global.main.MousePosition;
			}
			if (LobbyManager.IsHost)
			{
				this.HandleObject();
			}
		}

		// Token: 0x0600019B RID: 411 RVA: 0x0000983A File Offset: 0x00007A3A
		private IEnumerator Refresh()
		{
			using (Dictionary<PowersSync.Power, Transform>.ValueCollection.Enumerator enumerator = this.m_Effects.Values.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					ParticleSystemRenderer particleSystemRenderer;
					if (enumerator.Current.TryGetComponent<ParticleSystemRenderer>(out particleSystemRenderer))
					{
						Debug.Log(particleSystemRenderer.isVisible);
					}
				}
			}
			yield return null;
			yield break;
		}

		// Token: 0x0600019C RID: 412 RVA: 0x00009849 File Offset: 0x00007A49
		private IEnumerator Sync()
		{
			for (;;)
			{
				if (this.m_Active && !Global.main.Paused)
				{
					Packet packet = new Packet(PacketType.PowerPosition);
					packet.WritePlayerId(LobbyManager.MyPlayerId);
					packet.Write(Global.main.MousePosition);
					packet.Write(this.m_MouseMovement);
					packet.SendToEveryone(1);
					yield return new WaitForSecondsRealtime(0.1f);
				}
				yield return null;
			}
			yield break;
		}

		// Token: 0x0600019D RID: 413 RVA: 0x00009858 File Offset: 0x00007A58
		internal static void SpawnPower(uint playerId, PowersSync.Power power)
		{
			if (!PowersSync.ActivePowers.ContainsKey(playerId))
			{
				PowersSync.ActivePowers.Add(playerId, power);
				PowersSync.CreateEffect(power);
			}
		}

		// Token: 0x0600019E RID: 414 RVA: 0x0000987C File Offset: 0x00007A7C
		private static void CreateEffect(PowersSync.Power power)
		{
			GameObject gameObject = null;
			switch (power.Type)
			{
			case 0:
				gameObject = UnityEngine.Object.Instantiate<GameObject>(Resources.Load<GameObject>("Prefabs/Pull tool effect"), power.Position, Quaternion.identity);
				break;
			case 1:
				gameObject = UnityEngine.Object.Instantiate<GameObject>(Resources.Load<GameObject>("Prefabs/Push tool effect"), power.Position, Quaternion.identity);
				break;
			case 2:
				gameObject = UnityEngine.Object.Instantiate<GameObject>(Resources.Load<GameObject>("Prefabs/Lift tool effect"), power.Position, Quaternion.identity);
				break;
			}
			if (gameObject)
			{
				PowersSync.Instance.m_Effects.Add(power, gameObject.transform);
			}
		}

		// Token: 0x0600019F RID: 415 RVA: 0x00009928 File Offset: 0x00007B28
		internal static void DestroyPower(uint playerId)
		{
			if (PowersSync.ActivePowers.ContainsKey(playerId))
			{
				PowersSync.Power power = PowersSync.ActivePowers[playerId];
				ParticleSystem component = PowersSync.Instance.m_Effects[power].GetComponent<ParticleSystem>();
				var mainModule = component.main;
				mainModule.stopAction = ParticleSystemStopAction.Destroy;
				component.Stop();
				PowersSync.Instance.m_Effects.Remove(power);
				PowersSync.ActivePowers.Remove(playerId);
			}
		}

		// Token: 0x060001A0 RID: 416 RVA: 0x00009994 File Offset: 0x00007B94
		internal static void Receive(uint playerId, Vector2 position, Vector2 mouseMovement)
		{
			if (PowersSync.ActivePowers.ContainsKey(playerId))
			{
				PowersSync.ActivePowers[playerId].Position = position;
				PowersSync.ActivePowers[playerId].MouseMovement = mouseMovement;
			}
		}

		// Token: 0x060001A1 RID: 417 RVA: 0x000099C8 File Offset: 0x00007BC8
		private void UpdatePositions()
		{
			foreach (KeyValuePair<PowersSync.Power, Transform> keyValuePair in this.m_Effects)
			{
				keyValuePair.Value.position = Vector2.Lerp(keyValuePair.Value.position, keyValuePair.Key.Position, Time.unscaledDeltaTime * 25f);
			}
		}

		// Token: 0x060001A2 RID: 418 RVA: 0x00009A54 File Offset: 0x00007C54
		private void HandleObject()
		{
			if (PowersSync.ActivePowers.Count == 0)
			{
				return;
			}
			foreach (PowersSync.Power power in PowersSync.ActivePowers.Values)
			{
				this.HandleObject(power);
			}
		}

		// Token: 0x060001A3 RID: 419 RVA: 0x00009AB8 File Offset: 0x00007CB8
		private void HandleObject(PowersSync.Power power)
		{
			Collider2D[] array = new Collider2D[256];
			int num = Physics2D.OverlapCircleNonAlloc(power.Position, 15f, array, 9728);
			for (int i = 0; i < num; i++)
			{
				PhysicalBehaviour physicalBehaviour;
				if (Global.main.PhysicalObjectsInWorldByTransform.TryGetValue(array[i].transform, out physicalBehaviour))
				{
					if (power.Type == 0)
					{
						Vector2 vector = new Vector2(power.Position.x - physicalBehaviour.transform.position.x, power.Position.y - physicalBehaviour.transform.position.y);
						float num2 = Mathf.Max(0.25f, vector.magnitude);
						if (num2 < 5f)
						{
							physicalBehaviour.rigidbody.velocity *= 0.92f;
							physicalBehaviour.rigidbody.angularVelocity *= 0.92f;
						}
						Vector2 vector2 = vector / num2;
						physicalBehaviour.rigidbody.AddForce((this.GetFalloff(550f, vector.sqrMagnitude, 150f) * vector2 + this.GetFalloff(1f, vector.sqrMagnitude, 1f) * power.MouseMovement) * physicalBehaviour.rigidbody.mass, ForceMode2D.Force);
					}
					else if (power.Type == 1)
					{
						Vector2 vector3 = new Vector2(power.Position.x - physicalBehaviour.transform.position.x, power.Position.y - physicalBehaviour.transform.position.y);
						float num3 = Mathf.Max(0.25f, vector3.magnitude);
						if (num3 < 5f)
						{
							physicalBehaviour.rigidbody.velocity *= 0.95f;
							physicalBehaviour.rigidbody.angularVelocity *= 0.95f;
						}
						Vector2 vector4 = -vector3 / num3;
						physicalBehaviour.rigidbody.AddForce((this.GetFalloff(550f, vector3.sqrMagnitude, 150f) * vector4 + this.GetFalloff(1f, vector3.sqrMagnitude, 1f) * power.MouseMovement) * physicalBehaviour.rigidbody.mass, ForceMode2D.Force);
					}
					else if (power.Type == 2)
					{
						Vector2 vector5 = (Vector2)power.Position - (Vector2)physicalBehaviour.transform.position;
						physicalBehaviour.rigidbody.AddForce((this.GetFalloff(550f, vector5.sqrMagnitude, 150f) * Vector2.up + this.GetFalloff(1f, vector5.sqrMagnitude, 1f) * power.MouseMovement) * physicalBehaviour.rigidbody.mass, ForceMode2D.Force);
					}
				}
			}
		}

		// Token: 0x060001A4 RID: 420 RVA: 0x00009DBC File Offset: 0x00007FBC
		private float GetFalloff(float intensity, float sqrDistance, float max)
		{
			return Mathf.Min(max, 4f * intensity / sqrDistance + this.m_MouseMovement.sqrMagnitude * 0.05f);
		}

		// Token: 0x040000B6 RID: 182
		private const float UpdateRate = 0.1f;

		// Token: 0x040000B7 RID: 183
		private static PowersSync Instance;

		// Token: 0x040000B8 RID: 184
		private static readonly Dictionary<uint, PowersSync.Power> ActivePowers = new Dictionary<uint, PowersSync.Power>();

		// Token: 0x040000B9 RID: 185
		private readonly Dictionary<PowersSync.Power, Transform> m_Effects = new Dictionary<PowersSync.Power, Transform>();

		// Token: 0x040000BA RID: 186
		private bool m_Active;

		// Token: 0x040000BB RID: 187
		private Vector2 m_MouseMovement;

		// Token: 0x040000BC RID: 188
		private Vector2 m_OldMousePos;

		// Token: 0x020000A7 RID: 167
		internal class Power
		{
			// Token: 0x040001BE RID: 446
			internal Vector2 MouseMovement;

			// Token: 0x040001BF RID: 447
			internal Vector2 Position;

			// Token: 0x040001C0 RID: 448
			internal ushort Type;
		}
	}
}
