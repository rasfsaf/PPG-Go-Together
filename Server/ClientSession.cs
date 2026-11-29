using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace PPGT.Server;

public sealed class ClientSession : IAsyncDisposable
{
	private readonly TcpClient _tcp;
	private readonly NetworkStream _stream;
	private readonly Channel<byte[]> _sendQueue;
	private readonly CancellationTokenSource _cts = new CancellationTokenSource();
	private int _disposed;

	public uint PlayerId { get; }
	public uint UdpToken { get; }
	public string RemoteAddress { get; }
	public Room? CurrentRoom { get; set; }
	public byte SlotIndex { get; set; }
	public bool IsInitialized { get; set; }
	public bool IsLoaded { get; set; }
	public IPEndPoint? UdpEndPoint { get; set; }
	public DateTime LastSeenUtc { get; set; }

	// Distributed physics balancer telemetry
	public float EmaFps { get; private set; } = 60f;
	public float FpsJitter { get; private set; }
	public ushort ActiveBodies { get; private set; }
	public ushort RttMs { get; private set; }
	public bool HasTelemetry { get; private set; }

	public void UpdateTelemetry(float emaFps, float fpsJitter, ushort activeBodies, ushort rttMs)
	{
		EmaFps = Math.Clamp(emaFps, 1f, 1000f);
		FpsJitter = Math.Clamp(fpsJitter, 0f, 500f);
		ActiveBodies = activeBodies;
		RttMs = rttMs;
		HasTelemetry = true;
	}

	public float ComputeBalancerScore()
	{
		if (!HasTelemetry)
		{
			return 0f;
		}
		if (EmaFps < 45f)
		{
			return 0f;
		}
		float effectiveFps = Math.Max(1f, EmaFps - 1.5f * FpsJitter);
		float loadFactor = 1f + 0.015f * ActiveBodies;
		float rttPenalty = Math.Min(0.75f, RttMs * 0.004f);
		return (effectiveFps / loadFactor) * (1f - rttPenalty);
	}

	public CancellationToken CancellationToken => _cts.Token;

	public ClientSession(uint playerId, uint udpToken, TcpClient tcp)
	{
		PlayerId = playerId;
		UdpToken = udpToken;
		_tcp = tcp;
		_tcp.NoDelay = true;
		_stream = tcp.GetStream();
		RemoteAddress = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown";
		LastSeenUtc = DateTime.UtcNow;

		_sendQueue = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(2048)
		{
			SingleReader = true,
			SingleWriter = false,
			FullMode = BoundedChannelFullMode.Wait
		});
	}

	public NetworkStream Stream => _stream;

	public void Touch()
	{
		LastSeenUtc = DateTime.UtcNow;
	}

	public bool TryEnqueueTcp(byte[] payload)
	{
		if (Volatile.Read(ref _disposed) != 0)
		{
			return false;
		}
		return _sendQueue.Writer.TryWrite(payload);
	}

	public async Task RunWriterLoopAsync()
	{
		byte[] lengthPrefix = new byte[4];
		try
		{
			await foreach (byte[] payload in _sendQueue.Reader.ReadAllAsync(_cts.Token))
			{
				BitConverter.TryWriteBytes(lengthPrefix, payload.Length);
				await _stream.WriteAsync(lengthPrefix.AsMemory(0, 4), _cts.Token);
				await _stream.WriteAsync(payload.AsMemory(0, payload.Length), _cts.Token);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception)
		{
			Close();
		}
	}

	public void Close()
	{
		if (Interlocked.Exchange(ref _disposed, 1) != 0)
		{
			return;
		}
		_sendQueue.Writer.TryComplete();
		try { _cts.Cancel(); } catch { }
		try { _tcp.Close(); } catch { }
	}

	public async ValueTask DisposeAsync()
	{
		Close();
		_cts.Dispose();
		await Task.CompletedTask;
	}
}
