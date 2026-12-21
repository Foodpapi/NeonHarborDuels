using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonHarbor.Overworld
{
    /// <summary>Terrain and prop tiles used by the harbor maps. Solid tiles block walking.</summary>
    public enum Tile
    {
        DeepWater = 0,
        Water,
        Sand,
        Grass,
        Path,
        Plaza,
        Dock,
        Road,
        Wall,
        Roof,
        Tree,
        Fence,
        Lamp,
        Flower,
        Stone,
        Crate,
        Crane,
        Bridge,
        Counter,
        Rubble,
    }

    /// <summary>A talk-to character placed on a map. The dialogue file drives shop/duel actions.</summary>
    public sealed class NpcSpawn
    {
        public string id;
        public string name;
        public string role;
        public int x;
        public int y;
        public string dialogue;     // file under StreamingAssets/Dialogue, without extension
        public Color color;
    }

    /// <summary>Walking onto one of these tiles moves the player to another map.</summary>
    public sealed class ExitZone
    {
        public int x;
        public int y;
        public string targetMap;
        public int spawnX;
        public int spawnY;
    }

    /// <summary>
    /// One harbor district: a tile grid plus its characters and exits.
    ///
    /// Maps are authored as ASCII rows so they can be read and edited without the Unity editor:
    ///   <c>~</c> deep water · <c>.</c> water · <c>,</c> sand · <c>G</c> grass · <c>:</c> path ·
    ///   <c>#</c> plaza · <c>D</c> dock · <c>=</c> road · <c>W</c> wall · <c>R</c> roof · <c>T</c> tree ·
    ///   <c>F</c> fence · <c>L</c> lamp · <c>f</c> flowers · <c>S</c> stone · <c>C</c> crate ·
    ///   <c>K</c> crane · <c>B</c> bridge · <c>c</c> counter · <c>x</c> rubble
    /// </summary>
    public sealed class HarborMap
    {
        public string id;
        public string displayName;
        public int width;
        public int height;
        public Tile[] tiles;
        public readonly List<NpcSpawn> npcs = new List<NpcSpawn>();
        public readonly List<ExitZone> exits = new List<ExitZone>();
        public int startX = 20;
        public int startY = 13;

        public Tile At(int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return Tile.DeepWater;
            return tiles[y * width + x];
        }

        /// <summary>True when the player can stand on this tile.</summary>
        public bool Walkable(int x, int y)
        {
            switch (At(x, y))
            {
                case Tile.DeepWater:
                case Tile.Water:
                case Tile.Wall:
                case Tile.Roof:
                case Tile.Tree:
                case Tile.Fence:
                case Tile.Lamp:
                case Tile.Crate:
                case Tile.Crane:
                case Tile.Counter:
                    return false;
                default:
                    return true;
            }
        }

        public ExitZone ExitAt(int x, int y)
        {
            foreach (var e in exits)
                if (e.x == x && e.y == y) return e;
            return null;
        }

        public static Tile CharToTile(char c)
        {
            switch (c)
            {
                case '~': return Tile.DeepWater;
                case '.': return Tile.Water;
                case ',': return Tile.Sand;
                case 'G': return Tile.Grass;
                case ':': return Tile.Path;
                case '#': return Tile.Plaza;
                case 'D': return Tile.Dock;
                case '=': return Tile.Road;
                case 'W': return Tile.Wall;
                case 'R': return Tile.Roof;
                case 'T': return Tile.Tree;
                case 'F': return Tile.Fence;
                case 'L': return Tile.Lamp;
                case 'f': return Tile.Flower;
                case 'S': return Tile.Stone;
                case 'C': return Tile.Crate;
                case 'K': return Tile.Crane;
                case 'B': return Tile.Bridge;
                case 'c': return Tile.Counter;
                case 'x': return Tile.Rubble;
                default: return Tile.DeepWater;
            }
        }

        /// <summary>Builds a map from ASCII rows. Short rows are padded with deep water.</summary>
        public static HarborMap FromAscii(string id, string displayName, string[] rows)
        {
            int h = rows.Length;
            int w = 0;
            foreach (var r in rows) w = Math.Max(w, r.Length);

            var map = new HarborMap
            {
                id = id,
                displayName = displayName,
                width = w,
                height = h,
                tiles = new Tile[w * h],
            };

            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                for (int x = 0; x < w; x++)
                    map.tiles[y * w + x] = CharToTile(x < row.Length ? row[x] : '~');
            }
            return map;
        }

        // ---------------------------------------------------------------- districts

        /// <summary>Ferry Landing: the starting waterfront town with the market stall and the docks.</summary>
        public static HarborMap FerryLanding()
        {
            var map = FromAscii("ferry_landing", "Ferry Landing", new[]
            {
            "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
            "~GGTTGGGGTTGGGGGGTTGGGGGGTTGGGGGTTGGGGG~",
            "~GGGGGGfGGGGGGGGGGGGfGGGGGGGGGGGGGGfGGG~",
            "~GGGGGTGGGGGGGTGGGGGGGTGGGGGGGTGGGGGTGG~",
            "~GTGGGGGGGGGfGGGGGGGGGGGGGGfTGGGGGGGGGG~",
            "~GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG~",
            "~,,RRRRRR,,,RRRRRR,,,RRRRRR,:,RRRRRR,,,~",
            "~,,RWWWWR,,,RRRRRR,,,RWWWWR,:,RWWWWR,,,~",
            "~,,RRRRRR,,,,RRRR,,,,RRRRRR,:,RRRRRR,,,~",
            "~,,,,:######################:,,,,,,,,,,~",
            "~,,,,:########cc############:,,,,,,,,,,~",
            "~,,,,:######################:,,,,,,,,,,~",
            "~=L=======L=========L=========L=====BBB~",
            "~===================================BBB~",
            "~,,RRRRRR,CC,,,,,,,,,,,,,,,,:,RRRRRR,,,~",
            "~,,RWWWWR,C,,,,,,,,,,,,,,,,,:,RWWWWR,,,~",
            "~,,RRRRRR,,,,,,,,,,,,,,,,,,,:,RRRRRR,,,~",
            "~,,,,,,DDDDDD,,,,DDD,,,,,,,,,,,,,,,,,,,~",
            "~......DDDDDD....DDD...................~",
            "~......DDDDDD....DDD...................~",
            "~......DDDDDD....DDD...................~",
            "~......DDDDDD..........................~",
            "~......................................~",
            "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
            });

            map.npcs.Add(new NpcSpawn
            {
                id = "ines",
                name = "Ines",
                role = "Stall vendor",
                x = 14,
                y = 9,
                dialogue = "harbor_vendor",
                color = new Color(0.95f, 0.62f, 0.28f),
            });
            map.npcs.Add(new NpcSpawn
            {
                id = "ferryman",
                name = "Old Ferryman",
                role = "Dockhand",
                x = 10,
                y = 19,
                dialogue = "old_ferryman",
                color = new Color(0.55f, 0.72f, 0.85f),
            });

            map.exits.Add(new ExitZone { x = 38, y = 12, targetMap = "cranes_row", spawnX = 2, spawnY = 12 });
            map.exits.Add(new ExitZone { x = 38, y = 13, targetMap = "cranes_row", spawnX = 2, spawnY = 12 });

            map.startX = 20;
            map.startY = 13;
            return map;
        }

        /// <summary>Cranes Row: the working dock to the east, with container cranes and warehouses.</summary>
        public static HarborMap CranesRow()
        {
            var map = FromAscii("cranes_row", "Cranes Row", new[]
            {
            "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
            "~GGGGTTGGGGGGGGTTGGGGGGGGTTGGGGGGGTTGGG~",
            "~GGTGGGGfGGGGGGGGGGGGGTGGGGGfGGGGGGGGGG~",
            "~GGGGGGGGGTGGGGGGGfGTGGGGGGGGGTGGGGGfGG~",
            "~GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG~",
            "~,,,,,:,,,,,,,,,,,,,,,,,,,,,,,,,,:,,,,,~",
            "~,RRRRRR,,,,RRRRRRR,,,,RRRRRRR,,,:,,,,,~",
            "~,RWWWWR,,,,RWWWWWR,,,,RWWWWWR,,,:,,,,,~",
            "~,RWWWWR,,,,RRRRRRR,,,,RWWWWWR,,,:,,,,,~",
            "~,RRRRRR,,,,,,,,,,,,,,,RRRRRRR,,,:,,,,,~",
            "~,,,,,:,,,RRRRRRR,,,,,,,,,,,,,,,,:,,,,,~",
            "~,,,,,:,,,RRRRRRR,,,,,,,,,,,,,,,,:,,,,,~",
            "~=======L=========L=========L=======L==~",
            "~,,,,,:,,,,,,,,,,,,,,,,,,,,,,,,,,:,,,,,~",
            "~,,,,,:,,,,,CCCCC,,,,,,,CCCCC,,,,:,,,,,~",
            "~,,,,,:,,,,,CCCCC,,,,,,,CCCCC,,,,:,,,,,~",
            "~,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,~",
            "~...DDDDDD..........DDDDDD....DDDDDD...~",
            "~...DDKDDD..........DDKDDD....DDKKDD...~",
            "~...DDKDDD..........DDKDDD....DDDDDD...~",
            "~...DDDDDD..........DDDDDD....DDDDDD...~",
            "~...DDDDDD..........DDDDDD.............~",
            "~......................................~",
            "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
            });

            map.npcs.Add(new NpcSpawn
            {
                id = "ro",
                name = "Dockhand Ro",
                role = "Longshore bruiser",
                x = 12,
                y = 16,
                dialogue = "cranes_ro",
                color = new Color(0.85f, 0.45f, 0.38f),
            });

            map.exits.Add(new ExitZone { x = 1, y = 12, targetMap = "ferry_landing", spawnX = 36, spawnY = 12 });

            map.exits.Add(new ExitZone { x = 38, y = 12, targetMap = "market", spawnX = 2, spawnY = 12 });
            map.startX = 2;
            map.startY = 12;
            return map;
        }

        public static HarborMap Market()
        {
            var map = FromAscii("market", "Market Arcade", new string[]
            {
                "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
                "~GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG~",
                "~GGGGGGGGGGGGGGG#########GGGGGGGGGGGGGG~",
                "~GGGGGGGGGGGGGGGL#######LGGGGGGGGGGGGGG~",
                "~GGTRRRRRGTRRRRR########TRRRRRGTRRRRRGG~",
                "~GGGRRRRRGGRRRRR#########RRRRRGGRRRRRGG~",
                "~GGGRRRRRGGRRRRR#########RRRRRGGRRRRRGG~",
                "~GGGcccccGGccccc#########cccccGGcccccGG~",
                "~GGGGG:GGGGGG:GGL#######LGG:GGGGGG:GGGG~",
                "~GGGGGGGGGGGGGGG#########GGGGGGGGGGGGGG~",
                "~GGGGGGGGGGGGGGG#########GGGGGGGGGGGGGG~",
                "~G==============#########=============G~",
                "~B==============#########=============B~",
                "~B==============#########=============B~",
                "~G==============#########=============G~",
                "~GGGGGGGGGGGGGGG#########GGGGGGGGGGGGGG~",
                "~GGTRRRRRGTRRRRR########TRRRRRGTRRRRRGG~",
                "~GGGRRRRRGGRRRRRL#######LRRRRRGGRRRRRGG~",
                "~GGGRRRRRGGRRRRR#########RRRRRGGRRRRRGG~",
                "~GGGcccccGGccccc#########cccccGGcccccGG~",
                "~GGGGG:GGGGGG:GGL#######LGG:GGGGGG:GGGG~",
                "~GGGGGGGGGGGGGGG#########GGGGGGGGGGGGGG~",
                "~GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG~",
                "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
            });
            map.startX = 2;
            map.startY = 12;
            map.npcs.Add(new NpcSpawn {
                id = "sable", name = "Sable", role = "Signal reader",
                x = 20, y = 10, dialogue = "sable", color = new Color(0.8f, 0.4f, 0.9f)
            });
            map.exits.Add(new ExitZone { x = 1, y = 12, targetMap = "cranes_row", spawnX = 37, spawnY = 12 });
            map.exits.Add(new ExitZone { x = 38, y = 12, targetMap = "beacon", spawnX = 2, spawnY = 12 });
            return map;
        }

        public static HarborMap Beacon()
        {
            var map = FromAscii("beacon", "Old Lighthouse", new string[]
            {
                "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
                "~......................................~",
                "~......................................~",
                "~.........SSSSSRRRRRRRRRRRSSSS.........~",
                "~.........SSSSSRRRRRRRRRRRSSSS.........~",
                "~.........SL####WWWLLLWWW###LS.........~",
                "~.........SS####WWWLLLWWW###SS.........~",
                "~.........SS####WWW:::WWW###SS.........~",
                "~.........SS#######:::######SS.........~",
                "~.........SS################SS.........~",
                "~.........SL################LS.........~",
                "~.........SS################SS.........~",
                "~BBBBBBBBBSS################SS.........~",
                "~BBBBBBBBBSS################SS.........~",
                "~.........SS################SS.........~",
                "~.........SL################LS.........~",
                "~.........SS################SS.........~",
                "~.........SS################SS.........~",
                "~.........SS#####DDDDDDD####SS.........~",
                "~.........SLSSSSSDDDDDDDSSSSLS.........~",
                "~.........SSSSSSSDDDDDDDSSSSSS.........~",
                "~................DDDDDDD...............~",
                "~................DDDDDDD...............~",
                "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
            });
            map.startX = 2;
            map.startY = 12;
            map.npcs.Add(new NpcSpawn {
                id = "voss", name = "Harbor Master Voss", role = "Keeper",
                x = 20, y = 10, dialogue = "voss", color = new Color(0.3f, 0.8f, 0.8f)
            });
            map.exits.Add(new ExitZone { x = 1, y = 12, targetMap = "market", spawnX = 37, spawnY = 12 });
            return map;
        }


        /// <summary>Duel World machine 1: Domino City school. You are Yugi Muto, living episode one.</summary>
        public static HarborMap YugiClassroom()
        {
            var map = FromAscii("yugi_classroom", "Domino City  /  Classroom", new[]
            {
            "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::ccccc:::ccccc:::ccccc:::ccccc:::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
            });
            map.npcs.Add(new NpcSpawn { id = "joey", name = "Joey Wheeler", role = "Classmate",
                x = 9, y = 19, dialogue = "yugi_joey", color = new Color(0.72f, 0.42f, 0.24f) });
            map.npcs.Add(new NpcSpawn { id = "kaiba", name = "Seto Kaiba", role = "Rival",
                x = 29, y = 19, dialogue = "yugi_kaiba", color = new Color(0.5f, 0.7f, 0.95f) });
            map.npcs.Add(new NpcSpawn { id = "tea", name = "Tea Gardner", role = "Classmate",
                x = 19, y = 21, dialogue = "yugi_tea", color = new Color(0.9f, 0.55f, 0.7f) });
            map.exits.Add(new ExitZone { x = 37, y = 12, targetMap = "yugi_street", spawnX = 3, spawnY = 12 });
            map.startX = 20; map.startY = 19;
            return map;
        }

        /// <summary>The road after school. Walk east to reach the card shop.</summary>
        public static HarborMap YugiStreet()
        {
            var map = FromAscii("yugi_street", "Domino City  /  After School", new[]
            {
            "SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "S======================================S",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRS",
            "SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS",
            });
            map.exits.Add(new ExitZone { x = 1, y = 12, targetMap = "yugi_classroom", spawnX = 36, spawnY = 12 });
            map.exits.Add(new ExitZone { x = 38, y = 12, targetMap = "yugi_shop", spawnX = 3, spawnY = 12 });
            map.startX = 3; map.startY = 12;
            return map;
        }

        /// <summary>Sugoroku Mutou's card shop. Grandpa is waiting inside.</summary>
        public static HarborMap YugiShop()
        {
            var map = FromAscii("yugi_shop", "Domino City  /  Grandpa's Card Shop", new[]
            {
            "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W:::c::::::::::::::::::::::::::::::c:::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::ccccccccccccccccccccccccc:::::W",
            "W::::::::ccccccccccccccccccccccccc:::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "W::::::::::::::::::::::::::::::::::::::W",
            "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
            });
            map.npcs.Add(new NpcSpawn { id = "grandpa", name = "Sugoroku Mutou", role = "Grandpa",
                x = 20, y = 10, dialogue = "yugi_grandpa", color = new Color(0.66f, 0.5f, 0.78f) });
            map.exits.Add(new ExitZone { x = 1, y = 12, targetMap = "yugi_street", spawnX = 36, spawnY = 12 });
            map.startX = 3; map.startY = 12;
            return map;
        }

        static readonly Dictionary<string, Func<HarborMap>> Factories = new Dictionary<string, Func<HarborMap>>
        {
            { "ferry_landing", FerryLanding },
            { "cranes_row", CranesRow },
            { "market", Market },
            { "beacon", Beacon },
            { "yugi_classroom", YugiClassroom },
            { "yugi_street", YugiStreet },
            { "yugi_shop", YugiShop },
        };

        public static bool TryGet(string id, out HarborMap map)
        {
            map = null;
            if (string.IsNullOrEmpty(id)) return false;
            Func<HarborMap> factory;
            if (!Factories.TryGetValue(id, out factory)) return false;
            map = factory();
            return map != null;
        }

        public static HarborMap Get(string id)
        {
            HarborMap map;
            return TryGet(id, out map) ? map : FerryLanding();
        }
    }

    /// <summary>
    /// Where the player is in the harbor. Kept outside the screen so a duel or a trip to the menu
    /// does not throw the position away.
    /// </summary>
    public static class OverworldState
    {
        public const string DefaultMap = "ferry_landing";

        public static string MapId = DefaultMap;
        public static int X = 20;
        public static int Y = 13;
        public static bool HasPosition;

        public static void Save()
        {
            var save = SaveData.Current;
            save.mapId = MapId;
            save.posX = X;
            save.posY = Y;
            save.Save();
        }

        /// <summary>Reads the saved district and tile once, the first time the overworld is opened.</summary>
        public static void EnsureLoaded()
        {
            if (HasPosition) return;

            var save = SaveData.Current;
            if (!string.IsNullOrEmpty(save.mapId) && HarborMap.TryGet(save.mapId, out _))
                MapId = save.mapId;

            X = Mathf.Max(0, save.posX);
            Y = Mathf.Max(0, save.posY);
            HasPosition = true;
        }
    }
}
