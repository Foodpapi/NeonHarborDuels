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

        public void Start(string windBotDir, string botName, string deckName, int port, string dbPath, string deckFile = null)
        {
            var exe = Path.Combine(windBotDir, "WindBot.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("WindBot.exe not found", exe);

            var args = $"Name=\"{botName}\" Deck=\"{deckName}\" Host=127.0.0.1 Port={port} " +
                       $"Version=0 DbPath=\"{dbPath}\" AssetPath=\"{windBotDir}\"";
            // A specific .ydk (absolute path) overrides the executor's own deck list.
            if (!string.IsNullOrEmpty(deckFile)) args += $" DeckFile=\"{deckFile}\"";
            var psi = new ProcessStartInfo(exe, args)
            {
                WorkingDirectory = windBotDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            _proc = Process.Start(psi);

            // Keep the bot's console output on disk - it is the only window into its decisions.
            string logPath = Path.Combine(windBotDir, "windbot.log");
            try { File.WriteAllText(logPath, ""); } catch { }
            _proc.OutputDataReceived += (s, e) => AppendLog(logPath, e.Data);
            _proc.ErrorDataReceived += (s, e) => AppendLog(logPath, e.Data);
            _proc.BeginOutputReadLine();
            _proc.BeginErrorReadLine();
        }

        static void AppendLog(string path, string line)
        {
            if (line == null) return;
            try { lock (typeof(WindBotLauncher)) File.AppendAllText(path, line + Environment.NewLine); } catch { }
        }

        public void Dispose()
        {
            try { if (_proc != null && !_proc.HasExited) _proc.Kill(); } catch { }
            _proc?.Dispose();
        }
    }
}
