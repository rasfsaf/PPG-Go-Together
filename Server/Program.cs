using System.Runtime.InteropServices;

namespace PPGT.Server;

internal static class Program
{
	public static async Task<int> Main(string[] args)
	{
		ServerConfig config = ServerConfig.Load(args);
		using CancellationTokenSource cts = new CancellationTokenSource();

		Console.CancelKeyPress += (_, e) =>
		{
			e.Cancel = true;
			cts.Cancel();
		};

		if (!OperatingSystem.IsWindows())
		{
			PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx =>
			{
				ctx.Cancel = true;
				cts.Cancel();
			});
		}

		await using RelayServer server = new RelayServer(config);
		await server.RunAsync(cts.Token);
		return 0;
	}
}
