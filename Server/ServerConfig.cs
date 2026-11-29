using System.Net;
using System.Text.Json;
using PPGT.Protocol;

namespace PPGT.Server;

public sealed class ServerConfig
{
	public string BindAddress { get; set; } = "0.0.0.0";
	public int TcpPort { get; set; } = ProtocolConstants.DefaultPort;
	public int UdpPort { get; set; } = ProtocolConstants.DefaultPort;
	public int MaxRooms { get; set; } = 64;
	public int ClientTimeoutSeconds { get; set; } = 20;
	public bool StrictVersionCheck { get; set; } = true;

	public IPAddress GetBindIPAddress()
	{
		return IPAddress.TryParse(BindAddress, out IPAddress? ip) ? ip : IPAddress.Any;
	}

	public static ServerConfig Load(string[] args)
	{
		ServerConfig config = new ServerConfig();

		string jsonPath = Path.Combine(AppContext.BaseDirectory, "server.json");
		if (File.Exists(jsonPath))
		{
			try
			{
				ServerConfig? fromFile = JsonSerializer.Deserialize<ServerConfig>(File.ReadAllText(jsonPath));
				if (fromFile != null)
				{
					config = fromFile;
				}
			}
			catch (Exception ex)
			{
				Console.Error.WriteLine($"[Config] Failed to parse server.json: {ex.Message}");
			}
		}

		ApplyEnv(config);
		ApplyArgs(config, args);

		config.TcpPort = Math.Clamp(config.TcpPort, 1, 65535);
		config.UdpPort = Math.Clamp(config.UdpPort, 1, 65535);
		config.MaxRooms = Math.Clamp(config.MaxRooms, 1, 1024);
		config.ClientTimeoutSeconds = Math.Clamp(config.ClientTimeoutSeconds, 5, 300);

		return config;
	}

	private static void ApplyEnv(ServerConfig config)
	{
		string? bind = Environment.GetEnvironmentVariable("PPGT_BIND");
		if (!string.IsNullOrWhiteSpace(bind)) config.BindAddress = bind.Trim();

		if (int.TryParse(Environment.GetEnvironmentVariable("PPGT_PORT"), out int tcpPort))
			config.TcpPort = tcpPort;

		if (int.TryParse(Environment.GetEnvironmentVariable("PPGT_UDP_PORT"), out int udpPort))
			config.UdpPort = udpPort;

		if (int.TryParse(Environment.GetEnvironmentVariable("PPGT_MAX_ROOMS"), out int maxRooms))
			config.MaxRooms = maxRooms;

		if (int.TryParse(Environment.GetEnvironmentVariable("PPGT_TIMEOUT"), out int timeout))
			config.ClientTimeoutSeconds = timeout;

		string? strict = Environment.GetEnvironmentVariable("PPGT_STRICT_VERSION");
		if (bool.TryParse(strict, out bool strictVal))
			config.StrictVersionCheck = strictVal;
	}

	private static void ApplyArgs(ServerConfig config, string[] args)
	{
		for (int i = 0; i < args.Length; i++)
		{
			string arg = args[i];
			if (arg == "--bind" && i + 1 < args.Length) config.BindAddress = args[++i];
			else if (arg == "--port" && i + 1 < args.Length && int.TryParse(args[++i], out int p)) config.TcpPort = p;
			else if (arg == "--udp-port" && i + 1 < args.Length && int.TryParse(args[++i], out int up)) config.UdpPort = up;
			else if (arg == "--max-rooms" && i + 1 < args.Length && int.TryParse(args[++i], out int mr)) config.MaxRooms = mr;
			else if (arg == "--timeout" && i + 1 < args.Length && int.TryParse(args[++i], out int t)) config.ClientTimeoutSeconds = t;
			else if (arg == "--no-version-check") config.StrictVersionCheck = false;
		}
	}
}
