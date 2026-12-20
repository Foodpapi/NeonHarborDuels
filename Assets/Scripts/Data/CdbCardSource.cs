using System.Collections.Generic;
using System.IO;
using SQLite;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// ICardSource over a YGOPro/EDOPro cards.cdb (SQLite, table "datas").
    /// Needs a native sqlite3 library for the platform in Assets/Plugins (WindBot ships a Windows sqlite3.dll).
    /// </summary>
    public sealed class CdbCardSource : ICardSource, System.IDisposable
    {
        const uint TypeLink = 0x4000000, TypePendulum = 0x1000000;

        class Datas
        {
            [PrimaryKey] public long id { get; set; }
            public long alias { get; set; }
            public long setcode { get; set; }
            public long type { get; set; }
            public long atk { get; set; }
            public long def { get; set; }
            public long level { get; set; }
            public long race { get; set; }
            public long attribute { get; set; }
        }

        readonly SQLiteConnection _db;
        readonly Dictionary<uint, Datas> _cache = new();

        public CdbCardSource(string cdbPath)
        {
            if (!File.Exists(cdbPath)) throw new FileNotFoundException("cards.cdb not found", cdbPath);
            _db = new SQLiteConnection(cdbPath, SQLiteOpenFlags.ReadOnly);
        }

        public bool TryGet(uint code, out OcgNative.CardData data, out ushort[] setcodes)
        {
            if (!_cache.TryGetValue(code, out var row))
            {
                var rows = _db.Query<Datas>("SELECT id, alias, setcode, type, atk, def, level, race, attribute FROM datas WHERE id = ?", (long)code);
                row = rows.Count > 0 ? rows[0] : null;
                _cache[code] = row;
            }
            data = default; setcodes = System.Array.Empty<ushort>();
            if (row == null) return false;

            uint type = (uint)row.type;
            data.code = code;
            data.alias = (uint)row.alias;
            data.type = type;
            data.attack = (int)row.atk;
            data.attribute = (uint)row.attribute;
            data.race = (ulong)row.race;
            data.level = (uint)(row.level & 0xFF);
            if ((type & TypePendulum) != 0)
            {
                data.lscale = (uint)((row.level >> 24) & 0xFF);
                data.rscale = (uint)((row.level >> 16) & 0xFF);
            }
            if ((type & TypeLink) != 0) { data.link_marker = (uint)row.def; data.defense = 0; }
            else data.defense = (int)row.def;

            // setcode packs up to four 16-bit archetype ids.
            var list = new List<ushort>();
            for (int i = 0; i < 4; i++)
            {
                var sc = (ushort)((row.setcode >> (16 * i)) & 0xFFFF);
                if (sc != 0) list.Add(sc);
            }
            setcodes = list.ToArray();
            return true;
        }

        readonly Dictionary<uint, string> _names = new();

        /// <summary>Card name from the texts table, or the code if it is missing.</summary>
        public string Name(uint code)
        {
            if (code == 0) return "?";
            if (_names.TryGetValue(code, out var n)) return n;
            n = _db.ExecuteScalar<string>("SELECT name FROM texts WHERE id = ?", (long)code) ?? code.ToString();
            return _names[code] = n;
        }

        /// <summary>
        /// Effect/prompt description. Ids >= 10000 are card strings: code = id >> 4, line = id &amp; 0xF (texts.str1..str16).
        /// Smaller ids are system strings from strings.conf, which this project does not load yet.
        /// </summary>
        public string Describe(ulong desc)
        {
            if (desc < 10000) return desc == 0 ? "" : $"[system string {desc}]";
            uint code = (uint)(desc >> 4); int line = (int)(desc & 0xF) + 1;
            return _db.ExecuteScalar<string>($"SELECT str{line} FROM texts WHERE id = ?", (long)code) ?? $"[{code}:{line}]";
        }

        public string CardText(uint code) =>
            _db.ExecuteScalar<string>("SELECT [desc] FROM texts WHERE id = ?", (long)code) ?? "";

        public void Dispose() => _db.Dispose();
    }
}
