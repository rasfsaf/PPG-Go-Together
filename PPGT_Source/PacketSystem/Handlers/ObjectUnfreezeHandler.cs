using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	internal class ObjectUnfreezeHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ObjectUnfreeze;

		internal override void Handle(Packet packet)
		{
			FreezeSync.ApplyRemoteFreeze(packet.ReadUInt(), false);
		}
	}
}
