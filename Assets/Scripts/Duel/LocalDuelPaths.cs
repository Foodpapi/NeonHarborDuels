using System.IO;
using UnityEngine;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// Where the local (uncommitted) ocgcore toolchain lives. WindBot, cards.cdb and the card
    /// scripts are kept outside Assets/ so Unity neither imports WindBot's 32-bit DLLs as plugins
    /// nor generates tens of thousands of .meta files for the Lua scripts.
    /// StreamingAssets is the fallback so a build can still ship them if someone puts them back.
    /// </summary>
    public static class LocalDuelPaths
    {
        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath) ?? Application.dataPath;

        public static string WindBotDir => Resolve("WindBotRuntime", "WindBot");
        public static string ScriptsDir => Resolve("CardScripts", "CardScripts");
        public static string CardsCdb => Path.Combine(WindBotDir, "cards.cdb");

        /// <summary>Assets/Decks (or StreamingAssets/Decks in a build).</summary>
        public static string DecksDir
        {
            get
            {
                string assets = Path.Combine(ProjectRoot, "Assets", "Decks");
                if (Directory.Exists(assets)) return assets;
                return Path.Combine(Application.streamingAssetsPath, "Decks");
            }
        }

        static string Resolve(string localName, string streamingName)
        {
            string local = Path.Combine(ProjectRoot, "Local", localName);
            if (Directory.Exists(local)) return local;
            return Path.Combine(Application.streamingAssetsPath, streamingName);
        }
    }
}
