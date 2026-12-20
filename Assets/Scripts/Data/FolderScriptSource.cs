using System;
using System.Collections.Generic;
using System.IO;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// IScriptSource over a folder of Lua files (ProjectIgnis/CardScripts layout):
    /// constant.lua, utility.lua, ... at the root and c&lt;code&gt;.lua in the root or a subfolder
    /// (official/, unofficial/, ...). Subfolders are indexed lazily on the first miss, because
    /// shared Lua libraries pull in files kept outside the root (utility.lua needs proc_unofficial.lua).
    /// </summary>
    public sealed class FolderScriptSource : IScriptSource
    {
        readonly string[] _roots;
        Dictionary<string, string> _index;

        public FolderScriptSource(params string[] roots) { _roots = roots; }

        public byte[] Load(string name)
        {
            // The core may ask for "./script/c123.lua" or "c123.lua"; normalise to the file name.
            var file = Path.GetFileName(name.Replace('\\', '/'));
            foreach (var root in _roots)
            {
                var p = Path.Combine(root, file);
                if (File.Exists(p)) return File.ReadAllBytes(p);
                var official = Path.Combine(root, "official", file);
                if (File.Exists(official)) return File.ReadAllBytes(official);
            }

            EnsureIndex();
            return _index.TryGetValue(file, out var found) ? File.ReadAllBytes(found) : null;
        }

        void EnsureIndex()
        {
            if (_index != null) return;
            _index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var root in _roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (var path in Directory.EnumerateFiles(root, "*.lua", SearchOption.AllDirectories))
                {
                    string key = Path.GetFileName(path);
                    if (!_index.ContainsKey(key)) _index[key] = path;
                }
            }
        }
    }
}
