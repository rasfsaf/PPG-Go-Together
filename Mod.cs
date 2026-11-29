using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace PPGT
{
	public class Mod
	{
		internal static string LogPath;

		private static string ComputeSha256(byte[] data)
		{
			using (SHA256 sha = SHA256.Create())
			{
				byte[] hash = sha.ComputeHash(data);
				return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
			}
		}

		public static void OnLoad()
		{
			LogPath = Path.Combine(ModAPI.Metadata.MetaLocation, "status.txt");
			File.WriteAllText(LogPath, "[" + DateTime.Now + "] OnLoad started\n");
			try
			{
				string harmonyPath = Path.Combine(ModAPI.Metadata.MetaLocation, "0Harmony.dll");
				string ppgtPath = Path.Combine(ModAPI.Metadata.MetaLocation, "PPGT.dll");

				if (!File.Exists(harmonyPath)) throw new FileNotFoundException("0Harmony.dll not found", harmonyPath);
				if (!File.Exists(ppgtPath)) throw new FileNotFoundException("PPGT.dll not found", ppgtPath);

				byte[] hb = File.ReadAllBytes(harmonyPath);
				string hHash = ComputeSha256(hb);
				File.AppendAllText(LogPath, "0Harmony.dll read OK (SHA256: " + hHash + ")\n");

				byte[] pb = File.ReadAllBytes(ppgtPath);
				string pHash = ComputeSha256(pb);
				File.AppendAllText(LogPath, "PPGT.dll read OK (SHA256: " + pHash + ")\n");

				string hashFile = Path.Combine(ModAPI.Metadata.MetaLocation, "hashes.txt");
				if (File.Exists(hashFile))
				{
					string[] expected = File.ReadAllLines(hashFile);
					if (expected.Length >= 2)
					{
						if (expected[0].Trim() != hHash) File.AppendAllText(LogPath, "WARNING: 0Harmony.dll hash mismatch! Expected: " + expected[0].Trim() + "\n");
						if (expected[1].Trim() != pHash) File.AppendAllText(LogPath, "WARNING: PPGT.dll hash mismatch! Expected: " + expected[1].Trim() + "\n");
					}
				}

				Assembly.Load(hb);
				File.AppendAllText(LogPath, "Harmony loaded OK\n");

				Assembly ppgt = Assembly.Load(pb);
				Version ppgtVersion = ppgt.GetName().Version;
				File.AppendAllText(LogPath, "PPGT loaded OK (version: " + ppgtVersion + ")\n");

				Type entrypoint = ppgt.GetType("PPGT.Entrypoint");
				if (entrypoint == null) throw new Exception("Required type not found: PPGT.Entrypoint");
				entrypoint.GetMethod("Load").Invoke(null, null);
				File.AppendAllText(LogPath, "Entrypoint.Load() called OK\n");
			}
			catch (Exception ex)
			{
				File.AppendAllText(LogPath, "FATAL: " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace + "\n");
			}
		}
	}
}
