using System;
using System.Collections.Generic;

namespace PPGT.SmokeTests.Mocks
{
	public class MockMember
	{
		public SteamId Id { get; set; }
		public string Name { get; set; }
	}

	public class MockLobby
	{
		public MockMember Owner { get; set; }
		public List<MockMember> Members { get; } = new();
		public bool Exists { get; set; }
	}

	public static class MockLobbyManager
	{
		public static MockLobby CurrentLobby { get; set; }
		public static bool LobbyIsExists => CurrentLobby != null && CurrentLobby.Exists;
		public static bool IsHost { get; set; }
		public static List<SteamId> InitializedMembers { get; } = new();
		public static List<SteamId> LoadedMembers { get; } = new();
		public static List<MockMember> OtherMembers { get; } = new();

		public static event Action<SteamId> OnMemberInitialized;
		public static event Action OnMemberInitializedAll;
		public static event Action OnMemberLoadedAll;
		public static event Action<string> OnLobbyJoinFail;

		public static void Reset()
		{
			CurrentLobby = null;
			IsHost = false;
			InitializedMembers.Clear();
			LoadedMembers.Clear();
			OtherMembers.Clear();
			OnMemberInitialized = null;
			OnMemberInitializedAll = null;
			OnMemberLoadedAll = null;
			OnLobbyJoinFail = null;
		}

		public static void SimulateMemberInitialize(SteamId id)
		{
			if (!InitializedMembers.Contains(id))
				InitializedMembers.Add(id);
			OnMemberInitialized?.Invoke(id);
			if (OtherMembers.Count > 0 && InitializedMembers.Count >= OtherMembers.Count)
				OnMemberInitializedAll?.Invoke();
		}

		public static void SimulateMemberLoad(SteamId id)
		{
			if (!LoadedMembers.Contains(id))
				LoadedMembers.Add(id);
			if (OtherMembers.Count > 0 && LoadedMembers.Count >= OtherMembers.Count)
				OnMemberLoadedAll?.Invoke();
		}

		public static void SimulateLobbyJoinFail(string reason)
		{
			OnLobbyJoinFail?.Invoke(reason);
		}
	}
}
