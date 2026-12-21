using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonHarbor.Series
{
    /// <summary>An exported RPG Maker MZ map: tile ids, collision, characters and exits.</summary>
    [Serializable]
    public sealed class RpgMap
    {
        [NonSerialized] public EpisodeStage stage;
        public string id;
        public string displayName;
        public string tileset;
        public int tileSize = 48;
        public int width, height, startX, startY;
        public int[][] tiles;
        public int[][] solid;
        public RpgNpc[] npcs;
        public RpgExit[] exits;

        public static RpgMap Load(string id)
        {
            if (id != null && id.StartsWith("yugi_take_",StringComparison.Ordinal)) return EpisodeStage.Load(id);
            var asset = Resources.Load<TextAsset>("Series/Maps/" + id);
            return asset == null ? null : Newtonsoft.Json.JsonConvert.DeserializeObject<RpgMap>(asset.text);
        }

        public bool Walkable(int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return false;
            return solid == null || solid[y][x] == 0;
        }

        public RpgExit ExitAt(int x, int y)
        {
            if (exits == null) return null;
            foreach (var e in exits) if (e.x == x && e.y == y) return e;
            return null;
        }
    }

    [Serializable]
    public sealed class RpgNpc
    {
        public string id, name, sprite;
        public int x, y;
    }

    [Serializable]
    public sealed class RpgExit
    {
        public int x, y, spawnX, spawnY;
        public string target;
    }

    /// <summary>Draws RPG Maker tilesets/spritesheets into textures Unity can show on the map.</summary>
    public static class RpgArt
    {
        const int SheetColumns = 16;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Tileset()
        {
            return Cached("Tiles_DuelWorld_A2");
        }

        // Machine1Cast rows are top-down. Columns are front, profile, profile, back.
        static readonly string[] Cast = { "Yugi", "Joey", "Kaiba", "Tea" };

        public static Texture2D Character(string name, int direction = 0)
        {
            if (name.StartsWith("@",StringComparison.Ordinal))
                return Resources.Load<Texture2D>("Crown/Actors/" + name.Substring(1));
            int row = Array.IndexOf(Cast, name);
            string key = "frame/" + name + "/" + direction;
            if (cache.TryGetValue(key, out var result)) return result;
            if (name=="Pharaoh") return Character("Yugi",direction);
            bool supplied = name is "Mai" or "Mokuba" or "Bakura" or "Marik" or "Noah";
            var sheet = Cached(row >= 0 ? "Machine1Cast" : "Char_" + name);
            if (sheet == null) return cache[key]=EpisodeStage.Sprite(name,direction);
            int size = sheet.width / 4;
            int x = row < 0 && !supplied ? 0 : direction * size;
            int y = sheet.height - (Math.Max(row, 0) + 1) * size;
            result = new Texture2D(size, size, TextureFormat.RGBA32, false);
            result.SetPixels(sheet.GetPixels(x, y, size, size));
            result.filterMode = FilterMode.Point;
            result.wrapMode = TextureWrapMode.Clamp;
            result.Apply();
            cache[key] = result;
            return result;
        }

        // Exported map ID -> cell on the supplied 10x3 sheet, indexed from top left.
        static readonly Dictionary<int,int> DominoTiles = new Dictionary<int,int> {
            {1,0}, {2,1}, {3,2}, {4,19}, {5,9}, {6,21}, {7,4}, {9,6}, {10,16}, {30,28},
            {11,7}, {12,8}, {14,19}, {16,10}, {17,0}, {18,11}, {19,12},
            {20,0}, {21,20}, {22,22}, {23,23}, {26,26}, {27,17}, {31,29}
        };

        static Color[] DominoTile(Texture2D sheet, int id, int size)
        {
            int cell = DominoTiles[id];
            // Skip title, dividers and the dark two-pixel border around each cell.
            int left = 4 + Mathf.RoundToInt((cell % 10) * 101.5f);
            int top = 57 + (cell / 10) * 102;
            int height = id == 4 ? 32 : 96; // unmarked asphalt above the stripe
            var pixels = sheet.GetPixels(left, sheet.height - top - height, 96, height);
            var tile = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tile[y*size+x] = pixels[(y*height/size)*96 + x*96/size];
            return tile;
        }

        /// <summary>Paints one RPG Maker map into a single texture using the tileset PNG.</summary>
        public static Texture2D Render(RpgMap map)
        {
            if (map == null) return null;
            // These sheets are already arranged in map order. Draw in one pass.
            if (map.tileset?.StartsWith("Liner",StringComparison.Ordinal)==true)
            {
                var art=Cached(map.tileset);
                if(art!=null) return UnityEngine.Object.Instantiate(art);
                throw new InvalidOperationException("Missing map art "+map.tileset);
            }
            bool domino = map.tileset == "Domino" || map.id != null && map.id.StartsWith("yugi_", StringComparison.Ordinal);
            Texture2D sheet = domino ? Cached("Map tiles") : Tileset();
            var palette = new Dictionary<int, Color[]>();
            if (sheet == null) return null;

            int t = map.tileSize;
            var tex = new Texture2D(map.width * t, map.height * t, TextureFormat.RGBA32, false);
            var clear = new Color[tex.width * tex.height];
            for (int i = 0; i < clear.Length; i++) clear[i] = new Color(0.08f, 0.1f, 0.16f, 1f);
            tex.SetPixels(clear);

            for (int y = 0; y < map.height; y++)
                for (int x = 0; x < map.width; x++)
                {
                    int id = map.tiles == null ? 0 : map.tiles[y][x];
                    if (id <= 0) continue;
                    if (map.stage!=null && id>=101 && id<=112)
                    {
                        if (!palette.TryGetValue(id,out var special))
                            palette[id]=special=EpisodeStage.Tile(id,t);
                        tex.SetPixels(x*t,y*t,t,t,special);
                        continue;
                    }
                    if (domino && DominoTiles.ContainsKey(id))
                    {
                        if (!palette.TryGetValue(id, out var tile))
                            palette[id] = tile = DominoTile(sheet, id, t);
                        tex.SetPixels(x*t, y*t, t, t, tile);
                        continue;
                    }
                    if (domino) continue;
                    int sx = (id % SheetColumns) * t;
                    int sy = sheet.height - (1 + id / SheetColumns) * t;
                    if (sx + t > sheet.width || sy + t > sheet.height) continue;
                    tex.SetPixels(x * t, y * t, t, t, sheet.GetPixels(sx, sy, t, t));
                }
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        static Texture2D Cached(string resource)
        {
            if (cache.TryGetValue(resource, out var tex)) return tex;
            tex = Resources.Load<Texture2D>("Series/Art/" + resource);
            cache[resource] = tex;
            return tex;
        }
    }
}
