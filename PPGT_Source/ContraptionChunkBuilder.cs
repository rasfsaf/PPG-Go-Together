using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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
			byte[] rawBytes = Patcher.Serializer.Serialize<IEnumerable<ObjectState>>(objectStates);
			byte[] bytes = CompressBytes(rawBytes);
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

			ModUtils.Log("Sending contraption baseId=0x{0:X8} with {1} chunks ({2} -> {3} bytes)", baseId, chunkCount, rawBytes.Length, bytes.Length);
			int sendSeq = ++OutgoingSeq;

			if (chunkCount <= ChunksPerFrame)
			{
				SendChunkRange(bytes, 0, chunkCount);
				FinishOutgoingTransfer();
				return;
			}

			SendChunkRange(bytes, 0, ChunksPerFrame);
			if (CoroutineHost.StartRoutine(StreamRemainingChunks(bytes, ChunksPerFrame, chunkCount, sendSeq)) == null)
			{
				SendChunkRange(bytes, ChunksPerFrame, chunkCount);
				FinishOutgoingTransfer();
			}
		}

		private static void SendChunkRange(byte[] bytes, int startChunk, int endChunk)
		{
			for (int i = startChunk; i < endChunk; i++)
			{
				int len = Mathf.Min(MaxChunkSize, bytes.Length - i * MaxChunkSize);
				byte[] chunk = new byte[len];
				Array.Copy(bytes, i * MaxChunkSize, chunk, 0, len);
				Packet chunkPacket = new Packet(PacketType.ContraptionChunk);
				chunkPacket.Write(chunk.Length);
				chunkPacket.Write(chunk);
				chunkPacket.SendToEveryone(1);
			}
		}

		private static IEnumerator StreamRemainingChunks(byte[] bytes, int nextChunk, int chunkCount, int sendSeq)
		{
			while (nextChunk < chunkCount)
			{
				yield return null;
				if (OutgoingSeq != sendSeq || !LobbyManager.LobbyIsExists)
				{
					yield break;
				}
				int endChunk = Mathf.Min(chunkCount, nextChunk + ChunksPerFrame);
				SendChunkRange(bytes, nextChunk, endChunk);
				nextChunk = endChunk;
			}
			FinishOutgoingTransfer();
		}

		private static void FinishOutgoingTransfer()
		{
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
			LastChunkTime = Time.unscaledTime;
			CoroutineHost.StartRoutine(WatchTransferTimeout(seq));
			Current = new ContraptionData
			{
				BaseId = baseId,
				Position = position,
				Flipped = flipped,
				ChunkCount = chunkCount,
				ReceivedChunks = 0,
				Bytes = new List<byte>(Mathf.Max(0, chunkCount) * 16384)
			};
			ModUtils.Log("Receiving contraption baseId=0x{0:X8} with {1} chunks", baseId, chunkCount);
		}

		private static IEnumerator WatchTransferTimeout(int seq)
		{
			WaitForSecondsRealtime wait = new WaitForSecondsRealtime(1.0f);
			while (IsBusy && TransferSeq == seq && Current != null)
			{
				yield return wait;
				if (!IsBusy || TransferSeq != seq || Current == null)
				{
					yield break;
				}
				if (Time.unscaledTime - LastChunkTime > ReceiveInactivityTimeoutSec)
				{
					ModUtils.Log("Contraption receive inactivity timeout ({0}s, received {1}/{2} chunks); resetting transfer",
						ReceiveInactivityTimeoutSec, Current.ReceivedChunks, Current.ChunkCount);
					IsBusy = false;
					LoadedMembersCount = 0;
					Current = null;
					WaitLoadingScreen.Hide();
					yield break;
				}
			}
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
			LastChunkTime = Time.unscaledTime;
			Current.Bytes.AddRange(chunk);
			Current.ReceivedChunks++;
			if (Current.ReceivedChunks == Current.ChunkCount || Current.ReceivedChunks % 16 == 0)
			{
				ModUtils.Log("Received chunk {0}/{1} ({2} bytes)", Current.ReceivedChunks, Current.ChunkCount, chunk.Length);
			}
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
			byte[] payload = DecompressBytesIfNeeded(data.Bytes.ToArray());
			IEnumerable<ObjectState> objectStates = Patcher.Serializer.Deserialize<IEnumerable<ObjectState>>(payload);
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

		private static byte[] CompressBytes(byte[] raw)
		{
			using (MemoryStream ms = new MemoryStream())
			{
				using (GZipStream gz = new GZipStream(ms, System.IO.Compression.CompressionLevel.Fastest, leaveOpen: true))
				{
					gz.Write(raw, 0, raw.Length);
				}
				return ms.ToArray();
			}
		}

		private static byte[] DecompressBytesIfNeeded(byte[] data)
		{
			if (data == null || data.Length < 2 || data[0] != 0x1F || data[1] != 0x8B)
			{
				return data;
			}
			using (MemoryStream input = new MemoryStream(data))
			using (GZipStream gz = new GZipStream(input, CompressionMode.Decompress))
			using (MemoryStream output = new MemoryStream())
			{
				gz.CopyTo(output);
				return output.ToArray();
			}
		}

		private const int MaxChunkSize = 65535;
		private const int ChunksPerFrame = 16;
		private const float ReceiveInactivityTimeoutSec = 15.0f;
		private static int LoadedMembersCount;
		private static int TransferSeq;
		private static int OutgoingSeq;
		private static float LastChunkTime;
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
