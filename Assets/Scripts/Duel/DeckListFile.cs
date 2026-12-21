using System;
using System.Collections.Generic;
using System.IO;

namespace NeonHarbor.Duel
{
    /// <summary>Reads a .ydk deck list (card passcodes under #main / #extra; !side is ignored).</summary>
    public static class DeckListFile
    {
        public static bool TryLoad(string path, out uint[] main, out uint[] extra)
        {
            main = Array.Empty<uint>();
            extra = Array.Empty<uint>();
            if (!File.Exists(path)) return false;

            var m = new List<uint>();
            var e = new List<uint>();
            List<uint> cur = m;
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line == "#extra") { cur = e; continue; }
                if (line == "!side") { cur = null; continue; }
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("!")) continue;
                if (uint.TryParse(line, out var code) && code != 0) cur?.Add(code);
            }
            main = m.ToArray();
            extra = e.ToArray();
            return main.Length > 0;
        }

        /// <summary>The preset starting deck shipped at StreamingAssets/Data/StarterDeckPegasus.ydk.</summary>
        public static bool TryLoadStarterDeckPegasus(out uint[] main, out uint[] extra)
        {
            string path = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Data", "StarterDeckPegasus.ydk");
            return TryLoad(path, out main, out extra);
        }
    }
}
