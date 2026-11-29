using PPGT.LobbySystem;
using PPGT.Network;
using PPGT.Protocol;

namespace PPGT.PacketSystem
{
	internal static class PacketSender
	{
		internal static void SendTo(this Packet packet, uint playerId, DeliveryMode protocol, int channel)
		{
			if (LobbyManager.LobbyIsExists)
			{
				NetworkClient.SendRelay(RouteTarget.SpecificPlayer, playerId, packet.GetBytes(), protocol);
				PacketCounter.IncrementOutgoingPackets();
			}
		}

		internal static void SendTo(this Packet packet, uint playerId, int protocol, int channel)
		{
			packet.SendTo(playerId, protocol == 0 ? DeliveryMode.Unreliable : DeliveryMode.Reliable, channel);
		}

		internal static void SendTo(this Packet packet, uint playerId, int channel)
		{
			packet.SendTo(playerId, DeliveryMode.Reliable, channel);
		}

		internal static void SendToHost(this Packet packet, DeliveryMode protocol, int channel)
		{
			if (LobbyManager.LobbyIsExists)
			{
				NetworkClient.SendRelay(RouteTarget.Host, 0U, packet.GetBytes(), protocol);
				PacketCounter.IncrementOutgoingPackets();
			}
		}

		internal static void SendToHost(this Packet packet, int protocol, int channel)
		{
			packet.SendToHost(protocol == 0 ? DeliveryMode.Unreliable : DeliveryMode.Reliable, channel);
		}

		internal static void SendToHost(this Packet packet, int channel)
		{
			packet.SendToHost(DeliveryMode.Reliable, channel);
		}

		internal static void SendToEveryone(this Packet packet, DeliveryMode protocol, int channel)
		{
			if (LobbyManager.LobbyIsExists)
			{
				NetworkClient.SendRelay(RouteTarget.EveryoneExceptSender, 0U, packet.GetBytes(), protocol);
				PacketCounter.IncrementOutgoingPackets();
			}
		}

		internal static void SendToEveryone(this Packet packet, int protocol, int channel)
		{
			packet.SendToEveryone(protocol == 0 ? DeliveryMode.Unreliable : DeliveryMode.Reliable, channel);
		}

		internal static void SendToEveryone(this Packet packet, int channel)
		{
			packet.SendToEveryone(DeliveryMode.Reliable, channel);
		}
	}
}
