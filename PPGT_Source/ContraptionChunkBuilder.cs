using System;
using System.Collections.Generic;
using PPGT.LobbySystem;
using PPGT.PacketSystem;
using PPGT.Syncing;
using PPGT.UI;
using UnityEngine;

namespace PPGT
{
	internal static class ContraptionChunkBuilder
	{
		internal static bool IsBusy { get; private set; }
		internal static uint PendingOutgoingBaseId;
		internal static bool IsSpawningRemoteContraption;

		internal static bool IsAllLoaded => LoadedMembersCount >= (LobbyManager.OtherMembers.Count + 1);

		internal static void IncrementLoadedMembersCount()
		{
			LoadedMembersCount++;
			if (IsAllLoaded)
			{
				IsBusy = false;
				LoadedMembersCount = 0;
				CoroutineHost.NextFrameCoroutine(new Action(WaitLoadingScreen.Hide));
			}
		}

		internal static void SendContraption(IEnumerable<ObjectState> objectStates, Vector2 position, bool flipped, uint baseId)
		{
			byte[] bytes = Patcher.Serializer.Serialize<IEnumerable<ObjectState>>(objectStates);
			int chunkCount = bytes.Length / MaxChunkSize;
			if (bytes.Length % MaxChunkSize != 0)
			{
				chunkCount++;
			}

			Packet packet = new Packet(PacketType.ContraptionData);
			packet.Write(baseId);
			packet.Write(position);
			packet.Write(flipped);
			packet.Write(chunkCount);
			packet.SendToEveryone(1);

			ModUtils.Log("Sending contraption baseId=0x{0:X8} with {1} chunks ({2} bytes)", baseId, chunkCount, bytes.Length);
			for (int i = 0; i < chunkCount; i++)
			{
				int len = Mathf.Min(MaxChunkSize, bytes.Length - i * MaxChunkSize);
				byte[] chunk = new byte[len];
				Array.Copy(bytes, i * MaxChunkSize, chunk, 0, len);
				Packet chunkPacket = new Packet(PacketType.ContraptionChunk);
				chunkPacket.Write(chunk.Length);
				chunkPacket.Write(chunk);
				chunkPacket.SendToEveryone(1);
			}

			IsBusy = false;
			LoadedMembersCount = 0;
			Current = null;
			CoroutineHost.NextFrameCoroutine(new Action(WaitLoadingScreen.Hide));
		}

		internal static void ReceiveContraption(uint baseId, Vector2 position, bool flipped, int chunkCount)
		{
			if (Current != null)
			{
				ModUtils.Log("ContraptionChunkBuilder overwriting incomplete previous transfer baseId=0x{0:X8}", Current.BaseId);
			}
			IsBusy = true;
			int seq = ++TransferSeq;
			CoroutineHost.DelayedCoroutine(5.0f, delegate
			{
				if (IsBusy && TransferSeq == seq)
				{
					ModUtils.Log("Contraption receive timeout (5s); resetting transfer");
					IsBusy = false;
					LoadedMembersCount = 0;
					Current = null;
					WaitLoadingScreen.Hide();
				}
			});
			Current = new ContraptionData
			{
				BaseId = baseId,
				Position = position,
				Flipped = flipped,
				ChunkCount = chunkCount,
				ReceivedChunks = 0,
				Bytes = new List<byte>()
			};
			ModUtils.Log("Receiving contraption baseId=0x{0:X8} with {1} chunks", baseId, chunkCount);
		}

		internal static void ReceiveChunk(byte[] chunk)
		{
			if (Current == null)
			{
				ModUtils.Log("Contraption chunk received with no active transfer; ignoring.");
				return;
			}
			if (chunk.Length > MaxChunkSize)
			{
				throw new Exception("Chunk is too big");
			}
			Current.Bytes.AddRange(chunk);
			Current.ReceivedChunks++;
			ModUtils.Log("Received chunk {0}/{1} ({2} bytes)", Current.ReceivedChunks, Current.ChunkCount, chunk.Length);
			if (Current.ReceivedChunks >= Current.ChunkCount)
			{
				ContraptionData completed = Current;
				Current = null;
				IsBusy = false;
				LoadedMembersCount = 0;
				try
				{
					SpawnContraption(completed);
				}
				catch (Exception ex)
				{
					Debug.LogError(ex);
				}
				finally
				{
					CoroutineHost.NextFrameCoroutine(new Action(WaitLoadingScreen.Hide));
				}
			}
		}

		internal static void SpawnContraption(ContraptionData data)
		{
			if (data == null)
			{
				throw new Exception("Contraption is null");
			}
			IEnumerable<ObjectState> objectStates = Patcher.Serializer.Deserialize<IEnumerable<ObjectState>>(data.Bytes.ToArray());
			IsSpawningRemoteContraption = true;
			UniqueObject.BeginForcedScope(data.BaseId);
			try
			{
				GameObject[] spawned = ObjectStateConverter.Convert(objectStates, data.Position, data.Flipped);
				if (spawned != null)
				{
					for (int i = 0; i < spawned.Length; i++)
					{
						if (spawned[i] != null)
						{
							SyncCore.EnsureSyncable(spawned[i]);
						}
					}
				}
			}
			finally
			{
				UniqueObject.EndScope();
				IsSpawningRemoteContraption = false;
			}
			new Packet(PacketType.SpawnContraptionComplete).SendToEveryone(1);
		}

		private const int MaxChunkSize = 65535;
		private static int LoadedMembersCount;
		private static int TransferSeq;
		private static ContraptionData Current;

		internal class ContraptionData
		{
			public uint BaseId;
			public List<byte> Bytes;
			public int ChunkCount;
			public int ReceivedChunks;
			public bool Flipped;
			public Vector2 Position;
		}
	}
}
