using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	internal class ObjectUseHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ObjectUse;

		internal override void Handle(Packet packet)
		{
			uint id = packet.ReadUInt();
			ushort channel = packet.UnreadLength >= 2 ? packet.ReadUShort() : (ushort)0;
			ActivationSync.ApplyRemoteOnce(id, channel);
		}
	}
}
