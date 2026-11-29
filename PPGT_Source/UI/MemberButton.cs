using System;
using PPGT.LobbySystem;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PPGT.UI
{
	[RequireComponent(typeof(UIButton))]
	internal class MemberButton : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
	{
		private void Awake()
		{
			LobbyManager.OnMemberInitialized.AddListener(new UnityAction<uint>(this.OnMemberInitialized));
		}

		private void OnDestroy()
		{
			LobbyManager.OnMemberInitialized.RemoveListener(new UnityAction<uint>(this.OnMemberInitialized));
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			this.m_Pointed = true;
			bool isEmpty = !this.m_PlayerId.HasValue;
			if (!isEmpty && LobbyManager.LobbyIsExists && !LobbyManager.InitializedMembers.Contains(this.m_PlayerId.Value) && LobbyManager.HostPlayerId != this.m_PlayerId.Value)
			{
				return;
			}
			this.icon.gameObject.SetActive(true);
			this.icon.transform.localScale = Vector3.one;
			this.icon.sprite = (isEmpty ? ModResources.GetSprite("Invite") : ModResources.GetSprite("Control"));
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			this.m_Pointed = false;
			bool isEmpty = !this.m_PlayerId.HasValue;
			this.icon.gameObject.SetActive(isEmpty);
			this.icon.sprite = (isEmpty ? ModResources.GetSprite("Member") : null);
		}

		private void OnMemberInitialized(uint playerId)
		{
			if (this.m_PlayerId.HasValue && this.m_PlayerId.Value == playerId && LobbyManager.LobbyIsExists)
			{
				if (this.m_Pointed)
				{
					this.icon.gameObject.SetActive(true);
					this.icon.transform.localScale = Vector3.one;
				}
				this.initializing.gameObject.SetActive(false);
				this.button.Interactable = true;
			}
		}

		internal void Initialize(uint? playerId, int slotIndex)
		{
			this.m_PlayerId = playerId;
			bool isEmpty = !this.m_PlayerId.HasValue;
			this.icon.gameObject.SetActive(isEmpty);
			this.button.OnPress.RemoveAllListeners();
			this.indicator.gameObject.SetActive(!isEmpty);

			if (isEmpty)
			{
				this.tooltipTrigger.message = "Copy Room Code (" + LobbyManager.RoomCode + ")";
				this.icon.color = Theme.Current.colorE;
				this.icon.sprite = ModResources.GetSprite("Member");
				this.hostIcon.SetActive(false);
				this.button.ColorScheme = new ColorScheme(Theme.Current.colorB, Theme.Current.colorC, Theme.Current.colorD);
				this.button.Image.sprite = null;
				this.button.OnPress.AddListener(delegate
				{
					GUIUtility.systemCopyBuffer = LobbyManager.RoomCode;
				});
				this.initializing.gameObject.SetActive(false);
				this.button.Interactable = true;
				return;
			}

			bool isHost = LobbyManager.HostPlayerId == this.m_PlayerId.Value;
			bool isSelf = this.m_PlayerId.Value == LobbyManager.MyPlayerId;
			string label = LobbyManager.GetName(this.m_PlayerId.Value) + (isHost ? " (Host)" : string.Empty) + (isSelf ? " (You)" : string.Empty);

			this.tooltipTrigger.message = label;
			this.icon.color = UnityEngine.Color.white;
			this.icon.sprite = ModResources.GetSprite("Control");
			this.hostIcon.SetActive(isHost);

			UnityEngine.Color slotColor = LobbyManager.GetColor(this.m_PlayerId.Value);
			this.button.Image.sprite = ModResources.GetSprite("Avatar");
			this.button.ColorScheme = new ColorScheme(slotColor, slotColor * 0.85f, slotColor * 0.7f);
			this.button.OnPress.AddListener(delegate
			{
				PPGT.UI.DialogBox dialogBox = null;
				RectTransform kickTransform = null;
				if (LobbyManager.IsHost && !isSelf)
				{
					ValueTuple<UIButton, TextMeshProUGUI> kickBtn = UIBuilder.CreateButton("Kick", new Vector2(548.352f, 22.848f * RootCanvas.Canvas.scaleFactor), Vector2.zero);
					kickBtn.Item2.fontSize = 16f;
					kickBtn.Item1.OnPress.AddListener(delegate
					{
						LobbyManager.Kick(this.m_PlayerId.Value);
						if (dialogBox != null)
						{
							dialogBox.Close();
						}
					});
					kickTransform = kickBtn.Item1.RectTransform;
				}
				dialogBox = PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message(label, "Room: " + LobbyManager.RoomCode, kickTransform != null ? new RectTransform[] { kickTransform } : null, null));
			});

			if (isHost || isSelf)
			{
				this.initializing.gameObject.SetActive(false);
				this.button.Interactable = true;
			}
			else
			{
				bool isReady = LobbyManager.InitializedMembers.Contains(this.m_PlayerId.Value);
				this.initializing.gameObject.SetActive(!isReady);
				this.button.Interactable = isReady;
			}
		}

		[SerializeField]
		internal UIButton button;

		[SerializeField]
		internal Image icon;

		[SerializeField]
		internal TooltipTrigger tooltipTrigger;

		[SerializeField]
		internal Image indicator;

		[SerializeField]
		internal GameObject hostIcon;

		[SerializeField]
		internal GameObject initializing;

		private bool m_Pointed;
		private uint? m_PlayerId;
	}
}
