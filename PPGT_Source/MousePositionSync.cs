using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using PPGT.Protocol;
using UnityEngine;
using UnityEngine.Events;

namespace PPGT
{
	internal class MousePositionSync : MonoBehaviour
	{
		private static Camera CachedCamera
		{
			get
			{
				if (MousePositionSync.Camera == null)
				{
					MousePositionSync.Camera = Camera.main;
				}
				return MousePositionSync.Camera;
			}
		}

		private void Update()
		{
			if (LobbyManager.LobbyIsExists)
			{
				this.m_Time += Time.unscaledDeltaTime;
				this.m_HeartbeatTime += Time.unscaledDeltaTime;
				if (this.m_Time >= 0.025f)
				{
					this.m_Time = 0f;
					Camera cam = Camera.main;
					if (Settings.ShowCursors && cam != null)
					{
						Vector2 vector = cam.ScreenToWorldPoint(Input.mousePosition);
						bool moved = !ModUtils.Approximately(vector.x, this.m_LastPosition.x, 0.001f) || !ModUtils.Approximately(vector.y, this.m_LastPosition.y, 0.001f);
						if (moved || this.m_HeartbeatTime >= 0.5f)
						{
							this.m_HeartbeatTime = 0f;
							Packet packet = new Packet(PacketType.CursorPosition);
							packet.WritePlayerId(LobbyManager.MyPlayerId);
							packet.Write(vector);
							packet.SendToEveryone(0, 0);
							this.m_LastPosition = vector;
						}
					}
				}
			}
		}

		internal static void Initialize()
		{
			UnityEngine.Object.DontDestroyOnLoad(new GameObject("MousePositionSync").AddComponent<MousePositionSync>().gameObject);
			LobbyManager.OnMemberLeave.AddListener(delegate(uint playerId)
			{
				MousePositionSync.Positions.Remove(playerId);
			});
			LobbyManager.OnLobbyLeave.AddListener(new UnityAction(MousePositionSync.Positions.Clear));
		}

		internal static void Receive(uint playerId, Vector2 position)
		{
			MousePositionSync.Positions[playerId] = position;
			PPGT.UI.CursorManager.EnsureCursor(playerId);
		}

		internal static Vector2 GetWorldPosition(uint playerId)
		{
			Vector2 pos;
			if (!MousePositionSync.Positions.TryGetValue(playerId, out pos))
			{
				return Vector2.zero;
			}
			return pos;
		}

		internal static Vector2 GetScreenPosition(uint playerId)
		{
			if (MousePositionSync.CachedCamera == null)
			{
				return Vector2.zero;
			}
			return MousePositionSync.CachedCamera.WorldToScreenPoint(MousePositionSync.GetWorldPosition(playerId));
		}

		private static readonly Dictionary<uint, Vector2> Positions = new Dictionary<uint, Vector2>();
		private static Camera Camera;
		private Vector2 m_LastPosition;
		private float m_Time;
		private float m_HeartbeatTime;
	}
}
