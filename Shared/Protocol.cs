using System;
using System.IO;
using System.Text;

namespace PPGT.PacketSystem
{
	public enum PacketType
	{
		MemberInitialize = 0,
		MemberLoad = 1,
		Restart = 2,
		Settings = 3,
		GameSettings = 4,
		Kick = 5,
		SceneSwitch = 6,
		SpawnObject = 7,
		SpawnContraption = 8,
		ContraptionData = 9,
		ContraptionChunk = 10,
		SpawnContraptionComplete = 11,
		ShowContraptionOutline = 12,
		HideContraptionOutline = 13,
		RigidbodySync = 14,
		TransformSync = 15,
		TransformScaleSync = 16,
		StartObjectDragging = 17,
		StopObjectDragging = 18,
		ObjectDelete = 19,
		ObjectCreationUndo = 20,
		ObjectPasteUndo = 21,
		ObjectUse = 22,
		ObjectUseContinuousStart = 23,
		ObjectUseContinuousStop = 24,
		ObjectFreeze = 25,
		ObjectUnfreeze = 26,
		ObjectWeightless = 27,
		ObjectWeightful = 28,
		ObjectToggleCollision = 29,
		ObjectGripAttach = 30,
		ObjectGripDrop = 31,
		ObjectRotation = 32,
		ObjectPhysProperties = 33,
		ObjectTemperature = 34,
		ObjectIgnite = 35,
		ObjectIgniteAt = 36,
		ObjectIgniteAction = 37,
		ClearEverything = 38,
		ClearDebris = 39,
		PersonScale = 40,
		PersonPose = 41,
		SetSprite = 42,
		DestroyableBreak = 43,
		ExplosiveExplode = 44,
		BombExplode = 45,
		ExplosiveArmed = 46,
		JointBreak = 47,
		Stabbed = 48,
		UnStabbed = 49,
		Stabbing = 50,
		PowerSpawn = 51,
		PowerPosition = 52,
		PowerDestroy = 53,
		CreateDistanceWire = 54,
		CreateFixedWire = 55,
		CreateSpringWire = 56,
		CreatePin = 57,
		CreateSerpentineBelt = 58,
		CreateLink = 59,
		HoverDestroy = 60,
		LimbSync = 61,
		LimbBone = 62,
		LimbCrush = 63,
		PersonSync = 64,
		SkinDamage = 65,
		BleedingParticle = 66,
		MachineryDestroy = 67,
		EnvironmentalSettings = 68,
		SlowmotionToggle = 69,
		PauseToggle = 70,
		ObjectFields = 71,
		CursorPosition = 72,
		ChatMessage = 73,
		PlayerProfile = 74,
		CreateSliderWire = 75,
		ObjectEmpHit = 76
	}
}

namespace PPGT.Protocol
{

	public enum DeliveryMode : byte
	{
		Unreliable = 0,
		Reliable = 2
	}

	public enum FrameKind : byte
	{
		Control = 1,
		Relay = 2
	}

	public enum RouteTarget : byte
	{
		EveryoneExceptSender = 0,
		Host = 1,
		SpecificPlayer = 2
	}

	public enum ControlOp : byte
	{
		C2S_CreateRoom = 1,
		C2S_JoinRoom = 2,
		C2S_LeaveRoom = 3,
		C2S_Ping = 4,
		C2S_SetMapRunning = 5,
		C2S_KickPlayer = 6,
		C2S_QuickJoin = 7,
		C2S_ClientTelemetry = 8,
		C2S_ClaimIsland = 9,

		S2C_Welcome = 10,
		S2C_Error = 11,
		S2C_MemberJoined = 12,
		S2C_MemberLeft = 13,
		S2C_HostChanged = 14,
		S2C_Kicked = 15,
		S2C_Pong = 16,
		S2C_UdpAck = 17,
		S2C_IslandAuthority = 18,
		S2C_BalancerScores = 19
	}

	public struct RoomMemberInfo
	{
		public uint PlayerId;
		public byte SlotIndex;
		public bool IsInitialized;
		public bool IsLoaded;
	}

	public static class ProtocolConstants
	{
		public const int DefaultPort = 7777;
		public const uint UdpMagic = 0x50504754; // "PPGT"
		public const int MaxTcpFrameBytes = 16 * 1024 * 1024;
		public const int MaxPlayersLimit = 12;
		public const int ProtocolVersion = 1;
	}

	public static class WireIO
	{
		public static void WriteUtf8(BinaryWriter writer, string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				writer.Write((ushort)0);
				return;
			}
			byte[] bytes = Encoding.UTF8.GetBytes(value);
			if (bytes.Length > ushort.MaxValue)
			{
				throw new InvalidOperationException("Control string exceeds max length");
			}
			writer.Write((ushort)bytes.Length);
			writer.Write(bytes);
		}

		public static string ReadUtf8(BinaryReader reader)
		{
			ushort len = reader.ReadUInt16();
			if (len == 0)
			{
				return string.Empty;
			}
			byte[] bytes = reader.ReadBytes(len);
			if (bytes.Length != len)
			{
				throw new EndOfStreamException("Unexpected end of stream while reading UTF-8 string");
			}
			return Encoding.UTF8.GetString(bytes);
		}
	}
}
