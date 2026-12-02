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

		_sendQueue = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(16384)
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

	private long _droppedTcpCount;

	public bool TryEnqueueTcp(byte[] payload)
	{
		if (Volatile.Read(ref _disposed) != 0)
		{
			return false;
		}
		if (!_sendQueue.Writer.TryWrite(payload))
		{
			long dropped = Interlocked.Increment(ref _droppedTcpCount);
			if (dropped == 1 || dropped % 100 == 0)
			{
				Console.Error.WriteLine($"[Server] TCP send queue full for playerId={PlayerId} (dropped={dropped})");
			}
			return false;
		}
		return true;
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
