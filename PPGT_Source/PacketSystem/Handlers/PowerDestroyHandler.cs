using PPGT.Protocol;
using PPGT.Syncing;

namespace PPGT.PacketSystem.Handlers
{
	internal class PowerDestroyHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.PowerDestroy;

		internal override void Handle(Packet packet)
		{
			PowersSync.DestroyPower(packet.ReadPlayerId());
		}
	}
}
