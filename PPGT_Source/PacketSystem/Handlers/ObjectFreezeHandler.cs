using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	internal class ObjectFreezeHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ObjectFreeze;

		internal override void Handle(Packet packet)
		{
			FreezeSync.ApplyRemoteFreeze(packet.ReadUInt(), true);
		}
	}
}
