using System.Collections.Generic;
using UnityEngine;

namespace NeonHarbor.Overworld
{
    /// <summary>
    /// Paints a <see cref="HarborMap"/> into a texture at runtime. No sprite assets are shipped, so the
    /// whole district is drawn in code: water, sand, grass, stone, planks, roofs and props.
    /// </summary>
    public static class MapArt
    {
        public const int DefaultTilePixels = 64;

        // ------------------------------------------------------------ palette

        static readonly Color32 DeepWater = new Color32(24, 58, 68, 255);
        static readonly Color32 Water = new Color32(42, 98, 110, 255);
        static readonly Color32 WaterLight = new Color32(66, 128, 140, 255);
        static readonly Color32 Sand = new Color32(214, 196, 158, 255);
        static readonly Color32 SandDark = new Color32(192, 172, 134, 255);
        static readonly Color32 Grass = new Color32(120, 156, 100, 255);
        static readonly Color32 GrassDark = new Color32(100, 134, 84, 255);
        static readonly Color32 GrassLight = new Color32(142, 176, 118, 255);
        static readonly Color32 Path = new Color32(196, 176, 140, 255);
        static readonly Color32 PathDark = new Color32(174, 154, 120, 255);
        static readonly Color32 Plaza = new Color32(178, 172, 160, 255);
        static readonly Color32 PlazaDark = new Color32(152, 146, 136, 255);
        static readonly Color32 Dock = new Color32(146, 110, 74, 255);
        static readonly Color32 DockDark = new Color32(116, 86, 56, 255);
        static readonly Color32 Road = new Color32(158, 152, 144, 255);
        static readonly Color32 RoadDark = new Color32(132, 126, 120, 255);
        static readonly Color32 Wall = new Color32(206, 192, 168, 255);
        static readonly Color32 WallDark = new Color32(172, 158, 136, 255);
        static readonly Color32 Roof = new Color32(178, 96, 72, 255);
        static readonly Color32 RoofDark = new Color32(146, 76, 56, 255);
        static readonly Color32 Tree = new Color32(84, 126, 72, 255);
        static readonly Color32 TreeDark = new Color32(64, 100, 56, 255);
        static readonly Color32 TreeLight = new Color32(108, 152, 92, 255);
        static readonly Color32 Fence = new Color32(126, 96, 64, 255);
        static readonly Color32 Lamp = new Color32(54, 58, 64, 255);
        static readonly Color32 LampGlow = new Color32(255, 232, 168, 255);
        static readonly Color32 Stone = new Color32(140, 140, 134, 255);
        static readonly Color32 StoneDark = new Color32(112, 112, 108, 255);
        static readonly Color32 Crate = new Color32(158, 124, 82, 255);
        static readonly Color32 CrateDark = new Color32(124, 96, 60, 255);
        static readonly Color32 Crane = new Color32(198, 162, 74, 255);
        static readonly Color32 CraneDark = new Color32(146, 118, 52, 255);
        static readonly Color32 Bridge = new Color32(150, 116, 78, 255);
        static readonly Color32 BridgeDark = new Color32(118, 90, 60, 255);
        static readonly Color32 Counter = new Color32(168, 128, 84, 255);
        static readonly Color32 CounterTop = new Color32(196, 158, 110, 255);
        static readonly Color32 Rubble = new Color32(126, 124, 118, 255);
        static readonly Color32 RubbleDark = new Color32(100, 98, 94, 255);

        static readonly Color32[] FlowerColors = new[]
        {
            new Color32(226, 150, 170, 255),
            new Color32(240, 214, 140, 255),
            new Color32(232, 232, 220, 255),
            new Color32(196, 150, 214, 255),
        };

        // ------------------------------------------------------------ helpers

        static uint Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791);
            h ^= h >> 13;
            h *= 1274126177u;
            h ^= h >> 16;
            return h;
        }

        static float Rnd(int x, int y, int seed) => (Hash(x, y, seed) & 0xFFFF) / 65535f;

        static Color32 Mul(Color32 c, float k)
        {
            return new Color32(
                (byte)Mathf.Clamp(c.r * k, 0f, 255f),
                (byte)Mathf.Clamp(c.g * k, 0f, 255f),
                (byte)Mathf.Clamp(c.b * k, 0f, 255f),
                255);
        }

        static Color32 Mix(Color32 a, Color32 b, float t)
        {
            return new Color32(
                (byte)Mathf.Lerp(a.r, b.r, t),
                (byte)Mathf.Lerp(a.g, b.g, t),
                (byte)Mathf.Lerp(a.b, b.b, t),
                255);
        }

        // ------------------------------------------------------------ painting

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>Renders (and caches) the district texture. Safe to call on every map change.</summary>
        public static Texture2D Render(HarborMap map, int tilePixels)
        {
            string key = map.id + "@" + tilePixels;
            Texture2D cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            int ts = Mathf.Max(8, tilePixels);
            int w = map.width * ts;
            int h = map.height * ts;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "HarborMap_" + map.id,
            };

            var px = new Color32[w * h];
            for (int ty = 0; ty < map.height; ty++)
            {
                for (int tx = 0; tx < map.width; tx++)
                {
                    Tile tile = map.At(tx, ty);
                    int x0 = tx * ts, y0 = ty * ts;
                    for (int y = 0; y < ts; y++)
                    {
                        int row = (y0 + y) * w;
                        for (int x = 0; x < ts; x++)
                            px[row + x0 + x] = Shade(tile, x, y, ts, x0 + x, y0 + y);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();

            Cache[key] = tex;
            return tex;
        }

        static Color32 Shade(Tile t, int lx, int ly, int ts, int ax, int ay)
        {
            float grain = Rnd(ax, ay, 11);

            switch (t)
            {
                case Tile.DeepWater:
                    return Mul(DeepWater, 0.9f + grain * 0.2f);

                case Tile.Water:
                {
                    float k = 0.92f + grain * 0.16f;
                    if (ly % 12 == 0 || ly % 12 == 1) k *= 1.22f;   // wave crest
                    if ((ax + ay) % 47 == 0) k *= 1.3f;             // sparkle
                    return Mul(Water, k);
                }

                case Tile.Sand:
                    return grain > 0.93f ? SandDark : Mul(Sand, 0.96f + grain * 0.08f);

                case Tile.Grass:
                    if (grain > 0.9f) return GrassLight;
                    if (grain < 0.16f) return GrassDark;
                    return Mul(Grass, 0.95f + grain * 0.1f);

                case Tile.Flower:
                {
                    Color32 c = Mul(Grass, 0.95f + grain * 0.1f);
                    int dx = lx - ts / 2, dy = ly - ts / 2;
                    int cell = Mathf.Min(FlowerColors.Length - 1, (int)(Rnd(ax / 16, ay / 16, 5) * FlowerColors.Length));
                    if ((dx * dx + dy * dy) < 9) return FlowerColors[cell];
                    if ((lx % 13 == 0) && (ly % 13 == 0)) return FlowerColors[(cell + 1) % FlowerColors.Length];
                    return c;
                }

                case Tile.Path:
                    if (grain > 0.9f) return PathDark;
                    return Mul(Path, 0.95f + grain * 0.1f);

                case Tile.Plaza:
                {
                    int cellX = lx / 32, cellY = ly / 32;
                    float cell = Rnd(cellX, cellY, 7);
                    Color32 c = Mul(Plaza, 0.92f + cell * 0.16f);
                    if (lx % 32 == 0 || ly % 32 == 0) return PlazaDark;   // grout
                    return c;
                }

                case Tile.Road:
                {
                    int row = ly / 16;
                    int cellX = (lx + (row % 2) * 8) / 16;
                    float cell = Rnd(cellX, row, 9);
                    Color32 c = Mul(Road, 0.9f + cell * 0.2f);
                    if (ly % 16 == 0 || (lx + (row % 2) * 8) % 16 == 0) return RoadDark;
                    return c;
                }

                case Tile.Dock:
                case Tile.Bridge:
                {
                    int plank = ly / 8;
                    float p = Rnd(plank, 0, 13);
                    Color32 c = Mul(t == Tile.Bridge ? Bridge : Dock, 0.88f + p * 0.24f);
                    if (ly % 8 == 0) return DockDark;
                    if ((lx + plank * 9) % 21 == 0) return DockDark;     // nail
                    if (t == Tile.Bridge && (ly < 5 || ly >= ts - 5)) return BridgeDark;
                    return c;
                }

                case Tile.Wall:
                {
                    int row = ly / 12;
                    float p = Rnd(lx / 8, row, 17);
                    Color32 c = Mul(Wall, 0.9f + p * 0.18f);
                    if (ly % 12 == 0) return WallDark;
                    if ((lx + (row % 2) * 8) % 16 == 0) return WallDark;
                    return c;
                }

                case Tile.Roof:
                {
                    int row = ly / 8;
                    float p = Rnd(lx / 6, row, 19);
                    Color32 c = Mul(Roof, 0.86f + p * 0.28f);
                    if (ly % 8 == 0) return RoofDark;
                    return c;
                }

                case Tile.Tree:
                {
                    int dx = lx - ts / 2, dy = ly - ts / 2;
                    float d2 = dx * dx + dy * dy;
                    float r = ts * 0.44f;
                    Color32 ground = Mul(Grass, 0.95f + grain * 0.1f);
                    if (d2 < r * r)
                    {
                        float edge = d2 / (r * r);
                        Color32 leaf = edge > 0.72f ? TreeDark : (edge < 0.3f ? TreeLight : Tree);
                        return Mul(leaf, 0.9f + grain * 0.2f);
                    }
                    if (grain > 0.9f) return GrassLight;
                    return ground;
                }

                case Tile.Fence:
                {
                    Color32 ground = Mul(Grass, 0.95f + grain * 0.1f);
                    if (ly % 16 == 4 || ly % 16 == 9) return Fence;
                    if (lx % 16 == 2) return Mul(Fence, 0.8f);
                    return ground;
                }

                case Tile.Lamp:
                {
                    Color32 ground = Mul(Plaza, 0.9f + grain * 0.15f);
                    int dx = lx - ts / 2, dy = ly - ts / 2;
                    if (dx * dx + dy * dy < 49) return LampGlow;
                    if (Mathf.Abs(dx) <= 2 && ly > 10) return Lamp;
                    return ground;
                }

                case Tile.Stone:
                {
                    int dx = lx - ts / 2, dy = ly - ts / 2;
                    if (dx * dx + dy * dy > (ts * 0.42f) * (ts * 0.42f)) return Mul(Sand, 0.95f + grain * 0.1f);
                    return grain > 0.5f ? Stone : StoneDark;
                }

                case Tile.Crate:
                {
                    Color32 c = Mul(Crate, 0.9f + grain * 0.2f);
                    if (lx < 3 || ly < 3 || lx >= ts - 3 || ly >= ts - 3) return CrateDark;
                    if (lx == ly || lx == ts - 1 - ly) return Mul(CrateDark, 1.1f);
                    return c;
                }

                case Tile.Crane:
                {
                    Color32 c = Mul(Dock, 0.88f + grain * 0.24f);
                    if (ly % 8 == 0) return DockDark;
                    // mast + jib + trolley, drawn as dark steel
                    if (Mathf.Abs(lx - ts / 2) <= 3) return CraneDark;
                    if (Mathf.Abs(ly - 10) <= 3 && lx < ts - 6) return CraneDark;
                    if (Mathf.Abs(lx - (ts - 12)) <= 2 && ly < 26) return CraneDark;
                    if (Mathf.Abs(lx - ts / 2) <= 7 && Mathf.Abs(ly - 10) <= 7) return Crane;
                    return c;
                }

                case Tile.Counter:
                {
                    if (ly < 10) return Mul(CounterTop, 0.94f + grain * 0.12f);
                    return Mul(Counter, 0.9f + grain * 0.18f);
                }

                case Tile.Rubble:
                    return grain > 0.82f ? RubbleDark : Mul(Rubble, 0.9f + grain * 0.2f);

                default:
                    return Mul(Sand, 0.95f + grain * 0.1f);
            }
        }

        // ------------------------------------------------------------ characters

        /// <summary>Draws a small top-down figure (shadow, body, head, hair) tinted per character.</summary>
        public static Texture2D Character(Color body, Color hair, int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "HarborCharacter",
            };

            var px = new Color32[size * size];
            int c = size / 2;
            float unit = size / 64f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fx = (x - c) / unit;
                    float fy = (y - c) / unit;
                    Color32 col = new Color32(0, 0, 0, 0);

                    // soft ground shadow
                    float shadow = (fx * fx) / (15f * 15f) + ((fy - 22f) * (fy - 22f)) / (6f * 6f);
                    if (shadow < 1f)
                        col = new Color32(0, 0, 0, (byte)(70 * (1f - shadow)));

                    // body
                    float bodyD = (fx * fx) / (13f * 13f) + ((fy - 6f) * (fy - 6f)) / (16f * 16f);
                    if (bodyD < 1f)
                        col = new Color32(body.r, body.g, body.b, 255);

                    // head
                    float headD = (fx * fx) + ((fy + 12f) * (fy + 12f));
                    if (headD < 11f * 11f)
                        col = new Color32(240, 214, 188, 255);

                    // hair cap
                    if (headD < 12f * 12f && fy < -11f)
                        col = new Color32(hair.r, hair.g, hair.b, 255);

                    px[y * size + x] = col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
