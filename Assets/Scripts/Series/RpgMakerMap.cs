using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonHarbor.Series
{
    /// <summary>An exported RPG Maker MZ map: tile ids, collision, characters and exits.</summary>
    [Serializable]
    public sealed class RpgMap
    {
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

        /// <summary>Frame 0 (facing down) of an RPG Maker 4x2 character sheet.</summary>
        public static Texture2D Character(string name)
        {
            string key = "Char_" + name;
            Texture2D sheet = Cached(key);
            if (sheet == null) return null;
            int frame = Mathf.Min(48, sheet.width / 4, sheet.height / 2);
            var tex = new Texture2D(frame, frame, TextureFormat.RGBA32, false);
            tex.SetPixels(sheet.GetPixels(0, sheet.height - frame, frame, frame));
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        /// <summary>Paints one RPG Maker map into a single texture using the tileset PNG.</summary>
        public static Texture2D Render(RpgMap map)
        {
            if (map == null) return null;
            Texture2D sheet = Tileset();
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
                    // GetPixels/SetPixels use bottom-left origins, while the MZ tileset PNG
                    // and the exported map rows are authored top-left. Flip both axes.
                    int sx = (id % SheetColumns) * t;
                    int sy = sheet.height - (id / SheetColumns + 1) * t;
                    if (sx < 0 || sy < 0 || sx + t > sheet.width || sy + t > sheet.height) continue;
                    int dy = (map.height - 1 - y) * t;
                    tex.SetPixels(x * t, dy, t, t, sheet.GetPixels(sx, sy, t, t));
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
