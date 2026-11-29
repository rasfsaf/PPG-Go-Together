using PPGT.Protocol;

namespace PPGT.PacketSystem.Handlers
{
	internal class ShowContraptionOutlineHandler : PacketHandler
	{
		internal override PacketType Type => PacketType.ShowContraptionOutline;

		internal override void Handle(Packet packet)
		{
			uint playerId = packet.ReadPlayerId();
			bool flipped = packet.ReadBool();
			int len = packet.ReadInt();
			byte[] bytes = packet.ReadBytes(len);
			ContraptionOutline outline = Patcher.Serializer.Deserialize<ContraptionOutline>(bytes);
			ContraptionOutlineVisualizer.Add(playerId, outline, flipped);
		}
	}
}
