using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PPGT.UI
{
	internal static class CursorManager
	{
		internal static void Initialize()
		{
			LobbyManager.OnMemberInitialized.AddListener(delegate(uint playerId)
			{
				CursorManager.Refresh();
			});
			LobbyManager.OnMemberJoin.AddListener(delegate(uint playerId)
			{
				CursorManager.Refresh();
			});
			LobbyManager.OnMemberLeave.AddListener(delegate(uint playerId)
			{
				CursorManager.Refresh();
			});
			LobbyManager.OnLobbyLeave.AddListener(new UnityAction(CursorManager.DestroyAll));
			Settings.OnApply.AddListener(delegate
			{
				foreach (CursorManager.CursorBehaviour cursorBehaviour in CursorManager.Cursors.Values)
				{
					cursorBehaviour.gameObject.SetActive(Settings.ShowCursors);
				}
			});
		}

		private static CursorManager.CursorBehaviour GetNewCursor(uint playerId)
		{
			UnityEngine.Color color = LobbyManager.GetColor(playerId);
			Image image = UIBuilder.CreateImage(ModResources.GetSprite("Cursor"), new Vector2(32f, 32f), Vector2.zero);
			image.color = color;
			CursorManager.CursorBehaviour cursorBehaviour = image.gameObject.AddComponent<CursorManager.CursorBehaviour>();
			cursorBehaviour.Initialize(playerId);
			image.gameObject.SetActive(Settings.ShowCursors);
			return cursorBehaviour;
		}

		internal static void EnsureCursor(uint playerId)
		{
			if (!LobbyManager.LobbyIsExists || playerId == LobbyManager.MyPlayerId || playerId == 0U)
			{
				return;
			}
			if (!CursorManager.Cursors.TryGetValue(playerId, out CursorManager.CursorBehaviour existing) || existing == null)
			{
				CursorManager.Cursors[playerId] = CursorManager.GetNewCursor(playerId);
			}
		}

		internal static void Refresh()
		{
			CursorManager.DestroyAll();
			if (LobbyManager.LobbyIsExists)
			{
				CursorManager.CreateAll();
			}
		}

		private static void CreateAll()
		{
			if (LobbyManager.Members == null)
			{
				return;
			}
			for (int i = 0; i < LobbyManager.Members.Length; i++)
			{
				LobbyManager.MemberSlot? member = LobbyManager.Members[i];
				if (member.HasValue && member.Value.PlayerId != LobbyManager.MyPlayerId)
				{
					CursorManager.CursorBehaviour newCursor = CursorManager.GetNewCursor(member.Value.PlayerId);
					CursorManager.Cursors[member.Value.PlayerId] = newCursor;
				}
			}
		}

		private static void DestroyAll()
		{
			foreach (CursorManager.CursorBehaviour cursorBehaviour in CursorManager.Cursors.Values)
			{
				if (cursorBehaviour != null)
				{
					UnityEngine.Object.Destroy(cursorBehaviour.gameObject);
				}
			}
			CursorManager.Cursors.Clear();
		}

		private static readonly Dictionary<uint, CursorManager.CursorBehaviour> Cursors = new Dictionary<uint, CursorManager.CursorBehaviour>();

		internal class CursorBehaviour : MonoBehaviour
		{
			private void Update()
			{
				float t = 1f - Mathf.Exp(-35f * Time.unscaledDeltaTime);
				base.transform.position = Vector2.Lerp(base.transform.position, MousePositionSync.GetScreenPosition(this.m_PlayerId), t);
			}

			internal void Initialize(uint playerId)
			{
				this.m_PlayerId = playerId;
			}

			private uint m_PlayerId;
		}
	}
}
