using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	internal class ObjectUseContinuousStartHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ObjectUseContinuousStart;

		internal override void Handle(Packet packet)
		{
			uint id = packet.ReadUInt();
			ushort channel = packet.UnreadLength >= 2 ? packet.ReadUShort() : (ushort)0;
			ActivationSync.ApplyRemoteContinuousStart(id, channel);
		}
	}
}
