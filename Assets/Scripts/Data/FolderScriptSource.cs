using System.IO;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// IScriptSource over a folder of Lua files (ProjectIgnis/CardScripts layout):
    /// constant.lua, utility.lua, ... at the root and c&lt;code&gt;.lua in the same folder or ./official.
    /// </summary>
    public sealed class FolderScriptSource : IScriptSource
    {
        readonly string[] _roots;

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
            return null;
        }
    }
}
