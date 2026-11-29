using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	internal class ObjectUseContinuousStopHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ObjectUseContinuousStop;

		internal override void Handle(Packet packet)
		{
			ActivationSync.ApplyRemoteContinuousStop(packet.ReadUInt());
		}
	}
}
