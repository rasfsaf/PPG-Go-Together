using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PPGT.SmokeTests.Mocks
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
		CursorPosition = 72
	}

	public class MockPacket : IDisposable
	{
		private readonly MemoryStream stream;
		private readonly BinaryWriter writer;
		private readonly BinaryReader reader;
		private bool disposed;
		public PacketType Type { get; }

		public MockPacket(PacketType type)
		{
			Type = type;
			stream = new MemoryStream();
			writer = new BinaryWriter(stream);
			reader = new BinaryReader(stream);
		}

		public MockPacket(PacketType type, byte[] data)
		{
			Type = type;
			stream = new MemoryStream(data);
			writer = new BinaryWriter(stream);
			reader = new BinaryReader(stream);
		}

		public void Dispose()
		{
			if (!disposed)
			{
				disposed = true;
				writer?.Dispose();
				reader?.Dispose();
				stream?.Dispose();
			}
		}

		public void Write(SteamId id) => writer.Write(id.Value);
		public void Write(string s) => writer.Write(s ?? "");
		public void Write(bool b) => writer.Write(b);
		public void Write(float f) => writer.Write(f);
		public void Write(int i) => writer.Write(i);
		public void WriteVector2(float x, float y) { writer.Write(x); writer.Write(y); }

		public SteamId ReadSteamId() => new SteamId(reader.ReadUInt64());
		public string ReadString() => reader.ReadString();
		public bool ReadBool() => reader.ReadBoolean();
		public float ReadFloat() => reader.ReadSingle();
		public int ReadInt() => reader.ReadInt32();
		public (float x, float y) ReadVector2() => (reader.ReadSingle(), reader.ReadSingle());

		public byte[] GetBytes()
		{
			writer.Flush();
			return stream.ToArray();
		}

		public void ResetRead() => stream.Position = 0;
	}
}
