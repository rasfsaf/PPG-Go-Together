using PPGT.LobbySystem;
using UnityEngine;

namespace PPGT.Syncing
{
	[SkipSerialisation]
	internal class UsingSync : MonoBehaviour
	{
		private PhysicalBehaviour _phys;

		private void Awake()
		{
			_phys = GetComponent<PhysicalBehaviour>();
			enabled = false;
		}

		internal void SetContinuous(bool active, ushort channel = 0)
		{
			UseContinuous = active;
			Channel = channel;
			enabled = active;
		}

		private void Update()
		{
			if (!LobbyManager.LobbyIsExists)
			{
				SetContinuous(false);
				return;
			}
			if (UseContinuous)
			{
				using (ActivationSync.BeginRemoteScope())
				{
					ActivationPropagation act = new ActivationPropagation(true, Channel, gameObject);
					act.Target = gameObject;
					if (_phys != null)
					{
						Utils.Activations.SendContinuous(act, _phys);
					}
					else
					{
						gameObject.BroadcastMessage("UseContinuous", act, SendMessageOptions.DontRequireReceiver);
					}
				}
			}
		}

		internal bool UseContinuous;
		internal ushort Channel;
	}
}
