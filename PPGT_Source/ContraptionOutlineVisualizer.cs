using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using UnityEngine;
using UnityEngine.Events;

namespace PPGT
{
	internal class ContraptionOutlineVisualizer : MonoBehaviour
	{
		private void Awake()
		{
			ContraptionOutlineVisualizer.Instance = this;
			LobbyManager.OnMemberLeave.AddListener(new UnityAction<uint>(this.OnMemberLeave));
		}

		private void OnDestroy()
		{
			LobbyManager.OnMemberLeave.RemoveListener(new UnityAction<uint>(this.OnMemberLeave));
		}

		internal static void Add(uint playerId, ContraptionOutline outline, bool flipped)
		{
			if (ContraptionOutlineVisualizer.Instance != null && !ContraptionOutlineVisualizer.Instance.m_Outlines.ContainsKey(playerId))
			{
				ContraptionOutlineBehaviour contraptionOutlineBehaviour = new GameObject("Outline").AddComponent<ContraptionOutlineBehaviour>();
				contraptionOutlineBehaviour.Initialize(playerId, outline, flipped);
				ContraptionOutlineVisualizer.Instance.m_Outlines.Add(playerId, contraptionOutlineBehaviour);
			}
		}

		internal static void Remove(uint playerId)
		{
			if (ContraptionOutlineVisualizer.Instance != null && ContraptionOutlineVisualizer.Instance.m_Outlines.ContainsKey(playerId))
			{
				UnityEngine.Object.Destroy(ContraptionOutlineVisualizer.Instance.m_Outlines[playerId].gameObject);
				ContraptionOutlineVisualizer.Instance.m_Outlines.Remove(playerId);
			}
		}

		private void OnMemberLeave(uint playerId)
		{
			if (this.m_Outlines.ContainsKey(playerId))
			{
				UnityEngine.Object.Destroy(this.m_Outlines[playerId].gameObject);
				this.m_Outlines.Remove(playerId);
			}
		}

		private static ContraptionOutlineVisualizer Instance;
		private readonly Dictionary<uint, ContraptionOutlineBehaviour> m_Outlines = new Dictionary<uint, ContraptionOutlineBehaviour>();
	}
}
