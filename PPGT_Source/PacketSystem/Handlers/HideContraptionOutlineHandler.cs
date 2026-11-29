using PPGT.Protocol;

namespace PPGT.PacketSystem.Handlers
{
	internal class HideContraptionOutlineHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.HideContraptionOutline;

		internal override void Handle(Packet packet)
		{
			ContraptionOutlineVisualizer.Remove(packet.ReadPlayerId());
		}
	}
}
