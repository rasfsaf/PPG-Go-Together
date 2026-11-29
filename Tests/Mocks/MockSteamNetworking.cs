using System;
using System.Collections.Generic;

namespace PPGT.SmokeTests.Mocks
{
	public struct SteamId : IEquatable<SteamId>
	{
		public ulong Value;
		public SteamId(ulong v) { Value = v; }
		public bool Equals(SteamId other) => Value == other.Value;
		public override bool Equals(object obj) => obj is SteamId s && Equals(s);
		public override int GetHashCode() => Value.GetHashCode();
		public override string ToString() => Value.ToString();
	}

	public enum P2PSend
	{
		Unreliable = 0,
		UnreliableNoDelay = 1,
		Reliable = 2,
		ReliableWithBuffering = 3
	}

	public static class MockSteamNetworking
	{
		public static List<(SteamId target, byte[] data, int channel, P2PSend protocol)> SentPackets = new();
		public static bool ShouldSucceed = true;
		public static int SendCallCount => SentPackets.Count;

		public static bool SendP2PPacket(SteamId target, byte[] data, int length, int channel, P2PSend protocol)
		{
			if (!ShouldSucceed) return false;
			byte[] copy = new byte[length];
			Array.Copy(data, copy, length);
			SentPackets.Add((target, copy, channel, protocol));
			return true;
		}

		public static void Reset()
		{
			SentPackets.Clear();
			ShouldSucceed = true;
		}
	}
}
