using System;
using System.Diagnostics;
using System.IO;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// Starts an unmodified WindBot process that joins the loopback host.
    /// Put a WindBot build in StreamingAssets/WindBot (WindBot.exe, bots.json, Decks/, cards.cdb, ...).
    /// WindBot command line: Name=, Deck=, Host=, Port=, Version=, Hand=, Dialog=, AssetPath=, DbPaths= ...
    /// </summary>
    public sealed class WindBotLauncher : IDisposable
    {
        Process _proc;

        public void Start(string windBotDir, string botName, string deckName, int port, string dbPath)
        {
            var exe = Path.Combine(windBotDir, "WindBot.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("WindBot.exe not found", exe);

            var args = $"Name=\"{botName}\" Deck=\"{deckName}\" Host=127.0.0.1 Port={port} " +
                       $"Version=0 DbPath=\"{dbPath}\" AssetPath=\"{windBotDir}\"";
            _proc = Process.Start(new ProcessStartInfo(exe, args)
            {
                WorkingDirectory = windBotDir,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
        }

        public void Dispose()
        {
            try { if (_proc != null && !_proc.HasExited) _proc.Kill(); } catch { }
            _proc?.Dispose();
        }
    }
}
