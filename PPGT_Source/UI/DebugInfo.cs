using System;
using PPGT.LobbySystem;
using PPGT.Network;
using PPGT.PacketSystem;
using PPGT.Syncing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PPGT.UI
{
	internal static class DebugInfo
	{
		internal static void Initialize()
		{
			Image bg = UIBuilder.CreatePanel(new Vector2(320f, 180f), new Vector2(16f, -16f), Anchor.TopLeft);
			bg.rectTransform.pivot = new Vector2(0f, 1f);
			bg.color = new Color(0.063f, 0.071f, 0.094f, 0.88f);
			bg.raycastTarget = false;
			ContentSizeFitter fitter = bg.gameObject.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			VerticalLayoutGroup vlg = bg.gameObject.AddComponent<VerticalLayoutGroup>();
			vlg.padding = new RectOffset { left = 10, right = 10, top = 8, bottom = 8 };
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;

			TextMeshProUGUI text = UIBuilder.CreateText(string.Empty, new Vector2(300f, 160f), Anchor.TopLeft);
			text.transform.SetParent(bg.transform, false);
			text.alignment = TextAlignmentOptions.TopLeft;
			text.fontSize = 12f;
			text.richText = true;
			text.color = new Color(0.90f, 0.92f, 0.95f, 1f);
			text.raycastTarget = false;

			DebugInfoUpdater updater = bg.gameObject.AddComponent<DebugInfoUpdater>();
			updater.Label = text;
			updater.Container = bg.gameObject;
			bg.gameObject.SetActive(false);

			GameObject keyHost = new GameObject("PPGT_DebugKeyListener");
			UnityEngine.Object.DontDestroyOnLoad(keyHost);
			keyHost.AddComponent<DebugKeyListener>().Target = updater;

			ModAPI.RegisterInput("[PPGT] Toggle debug info", "ppgtDebugInfo", KeyCode.F12);
		}

		private static bool Enabled;

		private class DebugKeyListener : MonoBehaviour
		{
			internal DebugInfoUpdater Target;

			private void Update()
			{
				if (InputSystem.Down("ppgtDebugInfo"))
				{
					Enabled = !Enabled;
					if (Target != null && Target.Container != null)
					{
						Target.Container.SetActive(Enabled);
					}
				}
			}
		}

		private class DebugInfoUpdater : MonoBehaviour
		{
			internal TextMeshProUGUI Label;
			internal GameObject Container;
			private float _nextUpdate;

			private void Update()
			{
				if (!Enabled || Label == null || Time.unscaledTime < _nextUpdate)
				{
					return;
				}
				_nextUpdate = Time.unscaledTime + 0.25f;

				string text = string.Format(
					"<b><color=#68D391>Go Together v{0}</color></b> <color=#8E96A8>(PPG {1})</color>\n<color=#F6AD55>IDs:</color> Obj={2} Hover={3} Joint={4}",
					Entrypoint.ModVersion,
					Entrypoint.GameVersion,
					UniqueObject.LastId,
					HoverBase.LastId,
					JointBase.LastId);

				if (LobbyManager.LobbyIsExists && LobbyManager.Members != null)
				{
					text += string.Format(
						"\n<b>Room:</b> {0} | <b>Ping:</b> {1} ms ({2})\n<b>Pkt/s:</b> Out={3} In={4}",
						LobbyManager.RoomCode,
						NetworkClient.PingMs,
						NetworkClient.IsUdpActive ? "UDP" : "TCP",
						PacketCounter.OutgoingPackets,
						PacketCounter.IncomingPackets);

					int count = 0;
					for (int i = 0; i < LobbyManager.Members.Length; i++)
					{
						if (LobbyManager.Members[i].HasValue) count++;
					}
					text += string.Format("\n<b>Members ({0}/{1}):</b>", count, LobbyManager.MaxMembers);
					for (int i = 0; i < LobbyManager.Members.Length; i++)
					{
						if (!LobbyManager.Members[i].HasValue) continue;
						uint pid = LobbyManager.Members[i].Value.PlayerId;
						string role = pid == LobbyManager.HostPlayerId ? " [HOST]" : (pid == LobbyManager.MyPlayerId ? " [YOU]" : "");
						string state = pid == LobbyManager.MyPlayerId
							? "Ready"
							: (LobbyManager.LoadedMembers.Contains(pid) ? "Loaded" : (LobbyManager.InitializedMembers.Contains(pid) ? "Init" : "Syncing"));
						text += string.Format("\n  #{0} {1}{2} — {3}", i + 1, LobbyManager.GetName(pid), role, state);
					}
				}

				Label.text = text;
			}
		}
	}
}
