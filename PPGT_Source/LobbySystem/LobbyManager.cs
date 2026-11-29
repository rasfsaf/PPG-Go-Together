using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PPGT.Network;
using PPGT.PacketSystem;
using PPGT.Protocol;
using PPGT.Syncing;
using PPGT.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace PPGT.LobbySystem
{
	internal static class LobbyManager
	{
		internal struct MemberSlot
		{
			internal uint PlayerId;
			internal byte SlotIndex;
		}

		internal const ushort MaxPlayers = 12;
		private const string ServerAddressPrefKey = "PPGT_ServerAddress";
		private const string NicknamePrefKey = "PPGT_Nickname";

		internal static readonly UnityEngine.Color[] Colors = new UnityEngine.Color[]
		{
			new UnityEngine.Color(1f, 0.57f, 0f),
			new UnityEngine.Color(0f, 0.36f, 0.88f),
			new UnityEngine.Color(0.28f, 0.91f, 0f),
			new UnityEngine.Color(1f, 1f, 0f),
			new UnityEngine.Color(0.8f, 0.04f, 0f),
			new UnityEngine.Color(0.8f, 0f, 0.5f),
			new UnityEngine.Color(0f, 0.87f, 0.84f),
			new UnityEngine.Color(0.44f, 0f, 0.8f),
			new UnityEngine.Color(0f, 0.9f, 0.55f),
			UnityEngine.Color.white,
			UnityEngine.Color.black,
			UnityEngine.Color.grey
		};

		internal static bool IsAllInitialized => InitializedMembers.Count >= OtherMembers.Count;
		internal static bool IsAllLoaded => LoadedMembers.Count >= OtherMembers.Count;

		internal const string DefaultServerAddress = "127.0.0.1:7777";
		internal static bool LobbyIsExists { get; private set; }
		internal static bool IsConnecting { get; private set; }
		internal static string RoomCode { get; private set; } = string.Empty;
		internal static string ServerAddress { get; private set; } = DefaultServerAddress;
		internal static ushort MaxMembers { get; private set; } = 2;
		internal static uint MyPlayerId { get; private set; }
		internal static byte MySlot { get; private set; }
		internal static uint HostPlayerId { get; private set; }
		internal static bool MapIsRunning { get; private set; }

		internal static bool IsHost => LobbyIsExists && MyPlayerId != 0 && MyPlayerId == HostPlayerId;

		internal static MemberSlot?[] Members { get; private set; }
		internal static readonly List<MemberSlot> OtherMembers = new List<MemberSlot>();

		internal static readonly UnityEvent<string> OnLobbyCreationFail = new UnityEvent<string>();
		internal static readonly UnityEvent OnLobbyJoin = new UnityEvent();
		internal static readonly UnityEvent<string> OnLobbyJoinFail = new UnityEvent<string>();
		internal static readonly UnityEvent OnLobbyLeave = new UnityEvent();
		internal static readonly UnityEvent<uint> OnMemberJoin = new UnityEvent<uint>();
		internal static readonly UnityEvent<uint> OnMemberLeave = new UnityEvent<uint>();
		internal static readonly UnityEvent<uint> OnMemberInitialized = new UnityEvent<uint>();
		internal static readonly UnityEvent OnMemberLoadedAll = new UnityEvent();
		internal static readonly UnityEvent OnMemberInitializedAll = new UnityEvent();
		internal static readonly UnityEvent OnHostChanged = new UnityEvent();
		internal static readonly UnityEvent<uint> OnMemberProfileChanged = new UnityEvent<uint>();

		internal static readonly List<uint> InitializedMembers = new List<uint>();
		internal static readonly List<uint> LoadedMembers = new List<uint>();

		private static readonly Dictionary<uint, UnityEngine.Color> PlayerIdToColor = new Dictionary<uint, UnityEngine.Color>();
		private static readonly Dictionary<uint, string> PlayerIdToName = new Dictionary<uint, string>();
		private static bool PendingCreate;

		internal static string MyNickname { get; private set; } = "Player";

		internal static string GetSavedNickname()
		{
			string saved = PlayerPrefs.GetString(NicknamePrefKey, "Player");
			return SanitizeNickname(saved);
		}

		internal static void SaveNickname(string nickname)
		{
			string clean = SanitizeNickname(nickname);
			MyNickname = clean;
			PlayerPrefs.SetString(NicknamePrefKey, clean);
			PlayerPrefs.Save();
			if (LobbyIsExists && MyPlayerId != 0)
			{
				PlayerIdToName[MyPlayerId] = clean;
				SendProfileToEveryone();
				OnMemberProfileChanged.Invoke(MyPlayerId);
			}
		}

		private static string SanitizeNickname(string nickname)
		{
			if (string.IsNullOrWhiteSpace(nickname))
			{
				return "Player";
			}
			string clean = nickname.Trim();
			if (clean.Length > 24)
			{
				clean = clean.Substring(0, 24);
			}
			return clean;
		}

		internal static string GetName(uint playerId)
		{
			string name;
			if (PlayerIdToName.TryGetValue(playerId, out name) && !string.IsNullOrWhiteSpace(name))
			{
				return name;
			}
			if (Members != null)
			{
				for (int i = 0; i < Members.Length; i++)
				{
					if (Members[i].HasValue && Members[i].Value.PlayerId == playerId)
					{
						return "Player #" + (i + 1);
					}
				}
			}
			return "Player " + playerId;
		}

		internal static void SetName(uint playerId, string name)
		{
			if (playerId == 0 || string.IsNullOrWhiteSpace(name))
			{
				return;
			}
			string clean = SanitizeNickname(name);
			PlayerIdToName[playerId] = clean;
			OnMemberProfileChanged.Invoke(playerId);
		}

		internal static void SendProfileToEveryone()
		{
			if (!LobbyIsExists || MyPlayerId == 0)
			{
				return;
			}
			Packet pkt = new Packet(PacketType.PlayerProfile);
			pkt.WritePlayerId(MyPlayerId);
			pkt.Write(MyNickname);
			pkt.SendToEveryone(0);
		}

		internal static void SendProfileTo(uint targetPlayerId)
		{
			if (!LobbyIsExists || MyPlayerId == 0)
			{
				return;
			}
			Packet pkt = new Packet(PacketType.PlayerProfile);
			pkt.WritePlayerId(MyPlayerId);
			pkt.Write(MyNickname);
			pkt.SendTo(targetPlayerId, 0);
		}

		internal static string GetSavedServerAddress()
		{
			string saved = PlayerPrefs.GetString(ServerAddressPrefKey, DefaultServerAddress);
			return string.IsNullOrWhiteSpace(saved) ? DefaultServerAddress : saved.Trim();
		}

		internal static void SaveServerAddress(string address)
		{
			string clean = string.IsNullOrWhiteSpace(address) ? DefaultServerAddress : address.Trim();
			ServerAddress = clean;
			PlayerPrefs.SetString(ServerAddressPrefKey, clean);
			PlayerPrefs.Save();
		}

		internal static UnityEngine.Color GetColor(uint playerId)
		{
			UnityEngine.Color color;
			if (PlayerIdToColor.TryGetValue(playerId, out color))
			{
				return color;
			}
			return UnityEngine.Color.white;
		}

		internal static void Initialize()
		{
			ServerAddress = GetSavedServerAddress();
			MyNickname = GetSavedNickname();
		}

		internal static void QuickPlay(string serverAddress = null)
		{
			Settings.Load();
			string addr = string.IsNullOrWhiteSpace(serverAddress) ? GetSavedServerAddress() : serverAddress;
			SaveServerAddress(addr);
			if (LobbyIsExists)
			{
				LeaveLobby();
			}
			PendingCreate = true;
			IsConnecting = true;
			NetworkClient.ConnectAndQuickJoin(ServerAddress, Entrypoint.GameVersion, Entrypoint.ModVersion, 6);
		}

		internal static void CreateLobby(string serverAddress, int maxPlayers)
		{
			Settings.Load();
			SaveServerAddress(serverAddress);
			if (LobbyIsExists)
			{
				LeaveLobby();
			}
			PendingCreate = true;
			IsConnecting = true;
			ushort clamped = (ushort)Mathf.Clamp(maxPlayers, 2, MaxPlayers);
			NetworkClient.ConnectAndCreateRoom(ServerAddress, Entrypoint.GameVersion, Entrypoint.ModVersion, clamped);
		}

		internal static void Join(string serverAddress, string roomCode)
		{
			SaveServerAddress(serverAddress);
			if (LobbyIsExists)
			{
				LeaveLobby();
			}
			PendingCreate = false;
			IsConnecting = true;
			NetworkClient.ConnectAndJoinRoom(ServerAddress, (roomCode ?? string.Empty).Trim().ToUpperInvariant(), Entrypoint.GameVersion, Entrypoint.ModVersion);
		}

		internal static void LeaveLobby()
		{
			bool wasInLobby = LobbyIsExists;
			if (wasInLobby)
			{
				try
				{
					NetworkClient.SendControl(ControlOp.C2S_LeaveRoom, null);
				}
				catch { }
			}
			NetworkClient.Disconnect();
			ResetState();
			if (wasInLobby)
			{
				ModUtils.Log("Left room cleanly.", Array.Empty<object>());
				OnLobbyLeave.Invoke();
			}
		}

		internal static void Kick(uint playerId)
		{
			if (IsHost && playerId != MyPlayerId)
			{
				NetworkClient.SendControl(ControlOp.C2S_KickPlayer, w => w.Write(playerId));
			}
		}

		internal static void SetMapRunning(bool running)
		{
			MapIsRunning = running;
			if (IsHost)
			{
				NetworkClient.SendControl(ControlOp.C2S_SetMapRunning, w => w.Write(running));
			}
		}

		internal static void HandleControlEvent(ControlOp op, byte[] data)
		{
			using (MemoryStream ms = new MemoryStream(data))
			using (BinaryReader r = new BinaryReader(ms))
			{
				switch (op)
				{
					case ControlOp.S2C_Pong:
						NetworkClient.UpdatePing(r.ReadInt64());
						break;

					case ControlOp.S2C_UdpAck:
						NetworkClient.MarkUdpAck();
						break;

					case ControlOp.S2C_Error:
					{
						string reason = WireIO.ReadUtf8(r);
						bool wasCreate = PendingCreate;
						IsConnecting = false;
						PendingCreate = false;
						NetworkClient.Disconnect();
						ResetState();
						if (wasCreate) OnLobbyCreationFail.Invoke(reason);
						else OnLobbyJoinFail.Invoke(reason);
						break;
					}

					case ControlOp.S2C_Welcome:
						HandleWelcome(r);
						break;

					case ControlOp.S2C_MemberJoined:
					{
						uint joinedId = r.ReadUInt32();
						byte slot = r.ReadByte();
						HandleMemberJoined(joinedId, slot);
						break;
					}

					case ControlOp.S2C_MemberLeft:
					{
						uint leftId = r.ReadUInt32();
						uint newHostId = r.ReadUInt32();
						HandleMemberLeft(leftId, newHostId);
						break;
					}

					case ControlOp.S2C_HostChanged:
					{
						uint newHostId = r.ReadUInt32();
						HandleHostChanged(newHostId);
						break;
					}

					case ControlOp.S2C_Kicked:
					{
						string reason = WireIO.ReadUtf8(r);
						NetworkClient.Disconnect();
						ResetState();
						OnLobbyLeave.Invoke();
						PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message("Kicked", reason, null, null));
						break;
					}

					case ControlOp.S2C_IslandAuthority:
						IslandAuthority.HandleIslandAuthority(r);
						break;

					case ControlOp.S2C_BalancerScores:
						IslandAuthority.HandleBalancerScores(r);
						break;
				}
			}
		}

		internal static void HandleUnexpectedDisconnect(string reason)
		{
			if (IsConnecting)
			{
				bool wasCreate = PendingCreate;
				IsConnecting = false;
				PendingCreate = false;
				NetworkClient.Disconnect();
				ResetState();
				if (wasCreate) OnLobbyCreationFail.Invoke(reason);
				else OnLobbyJoinFail.Invoke(reason);
				return;
			}

			if (LobbyIsExists)
			{
				NetworkClient.Disconnect();
				ResetState();
				OnLobbyLeave.Invoke();
				PPGT.UI.DialogBox.Show(new PPGT.UI.DialogBox.Message("Disconnected", "Lost connection to server: " + reason, null, null));
			}
		}

		private static void HandleWelcome(BinaryReader r)
		{
			uint playerId = r.ReadUInt32();
			uint udpToken = r.ReadUInt32();
			ushort udpPort = r.ReadUInt16();
			string roomCode = WireIO.ReadUtf8(r);
			ushort maxPlayers = r.ReadUInt16();
			uint hostId = r.ReadUInt32();
			bool mapRunning = r.ReadBoolean();
			byte count = r.ReadByte();

			ResetState();
			IsConnecting = false;
			PendingCreate = false;
			LobbyIsExists = true;
			MyPlayerId = playerId;
			RoomCode = roomCode;
			MaxMembers = maxPlayers;
			HostPlayerId = hostId;
			MapIsRunning = mapRunning;
			Members = new MemberSlot?[maxPlayers];

			for (int i = 0; i < count; i++)
			{
				uint pid = r.ReadUInt32();
				byte slot = r.ReadByte();
				bool init = r.ReadBoolean();
				bool loaded = r.ReadBoolean();

				if (slot < maxPlayers)
				{
					Members[slot] = new MemberSlot { PlayerId = pid, SlotIndex = slot };
					PlayerIdToColor[pid] = Colors[slot % Colors.Length];
					if (pid == MyPlayerId)
					{
						MySlot = slot;
					}
					else
					{
						OtherMembers.Add(new MemberSlot { PlayerId = pid, SlotIndex = slot });
						if (init && !InitializedMembers.Contains(pid))
						{
							InitializedMembers.Add(pid);
						}
						if (loaded && !LoadedMembers.Contains(pid))
						{
							LoadedMembers.Add(pid);
						}
					}
				}
			}

			NetworkClient.ParseAddress(ServerAddress, out string host, out _);
			NetworkClient.ActivateUdp(playerId, udpToken, udpPort, host);

			ModUtils.Log("Joined room {0} (playerId={1}, slot={2}, host={3})", roomCode, playerId, MySlot, hostId);
			PlayerIdToName[MyPlayerId] = MyNickname;
			SendProfileToEveryone();

			if (!IsHost)
			{
				Packet packet = new Packet(PacketType.MemberInitialize);
				packet.WritePlayerId(MyPlayerId);
				packet.SendToEveryone(0);
			}

			if (SceneManager.GetActiveScene().buildIndex != 0)
			{
				UnityEngine.Object.FindObjectsOfType<SceneSwitchBehaviour>(true).FirstOrDefault(ssb => ssb.SceneName == "Menu")?.Switch();
			}

			OnLobbyJoin.Invoke();
		}

		private static void HandleMemberJoined(uint playerId, byte slot)
		{
			if (!LobbyIsExists || slot >= MaxMembers)
			{
				return;
			}

			Members[slot] = new MemberSlot { PlayerId = playerId, SlotIndex = slot };
			PlayerIdToColor[playerId] = Colors[slot % Colors.Length];
			if (playerId != MyPlayerId && !OtherMembers.Any(m => m.PlayerId == playerId))
			{
				OtherMembers.Add(new MemberSlot { PlayerId = playerId, SlotIndex = slot });
			}

			if (IsHost)
			{
				Settings.SendPacketTo(playerId);
			}
			else if (InitializedMembers.Contains(MyPlayerId) || !IsHost)
			{
				Packet packet = new Packet(PacketType.MemberInitialize);
				packet.WritePlayerId(MyPlayerId);
				packet.SendTo(playerId, 0);
			}
			SendProfileTo(playerId);

			OnMemberJoin.Invoke(playerId);
		}

		private static void HandleMemberLeft(uint playerId, uint newHostId)
		{
			if (!LobbyIsExists)
			{
				return;
			}

			for (int i = 0; i < Members.Length; i++)
			{
				if (Members[i].HasValue && Members[i].Value.PlayerId == playerId)
				{
					Members[i] = null;
					break;
				}
			}
			OtherMembers.RemoveAll(m => m.PlayerId == playerId);
			PlayerIdToColor.Remove(playerId);
			PlayerIdToName.Remove(playerId);
			InitializedMembers.Remove(playerId);
			LoadedMembers.Remove(playerId);

			bool hostChanged = newHostId != 0 && newHostId != HostPlayerId;
			if (newHostId != 0)
			{
				HostPlayerId = newHostId;
			}

			OnMemberLeave.Invoke(playerId);
			if (hostChanged)
			{
				HandleHostChanged(newHostId);
			}
		}

		private static void HandleHostChanged(uint newHostId)
		{
			if (!LobbyIsExists)
			{
				return;
			}
			HostPlayerId = newHostId;
			ModUtils.Log("Host changed to player {0} (IsHost={1})", newHostId, IsHost);

			if (IsHost && SceneManager.GetActiveScene().buildIndex == 1)
			{
				NetworkPhysicalObject.ClaimAllOnHostMigration();
				GameSettings.SendPacket();
				Settings.SendPacketToEveryone();
			}

			OnHostChanged.Invoke();
		}

		private static void ResetState()
		{
			LobbyIsExists = false;
			IsConnecting = false;
			RoomCode = string.Empty;
			MaxMembers = 2;
			MyPlayerId = 0;
			MySlot = 0;
			HostPlayerId = 0;
			MapIsRunning = false;
			Members = null;
			OtherMembers.Clear();
			PlayerIdToColor.Clear();
			PlayerIdToName.Clear();
			InitializedMembers.Clear();
			LoadedMembers.Clear();
		}
	}
}
