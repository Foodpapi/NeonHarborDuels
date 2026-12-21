using UnityEngine;

namespace NeonHarbor
{
    // Shared art for the immediate-mode and Canvas duel screens.
    internal static class SunCourt
    {
        static Texture2D stone, back, court;
        public static Texture2D Court => court ? court : court = Resources.Load<Texture2D>("Crown/SunCourt");
        public static Texture2D Stone => stone ? stone : stone = Tile(false);
        public static Texture2D Back => back ? back : back = Tile(true);

        static Texture2D Tile(bool sleeve)
        {
            const int n = 192;
            var t = new Texture2D(n,n,TextureFormat.RGBA32,true) {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[n*n];
            var gold = new Color32(236,191,106,255);
            for (int i=0; i<pixels.Length; i++)
            {
                float x = i%n-95.5f, y = i/n-95.5f;
                float a = Mathf.Abs(x), b = Mathf.Abs(y);
                float edge = 96-Mathf.Max(a,b);
                float r = Mathf.Sqrt(x*x+y*y);
                if (sleeve)
                {
                    bool line = edge<4 || Mathf.Abs(edge-10)<1 || Mathf.Abs(a+b-77)<2 ||
                        Mathf.Abs(r-36)<2 || a+2*b<18 || 2*a+b<18;
                    pixels[i] = line ? gold : Color32.Lerp(new Color32(10,18,35,255),
                        new Color32(39,79,98,255), Mathf.Clamp01(1-r/100));
                }
                else
                {
                    edge = Mathf.Min(edge,(151-a-b)*0.707f);
                    if (edge<0) continue;
                    bool light = (y-x>0) == (edge>6);
                    bool engraving = Mathf.Abs(r-45)<1.2f || Mathf.Abs(a+b-64)<1.2f || edge<13;
                    pixels[i] = edge<9 ? (light ? new Color32(255,240,192,205) : new Color32(39,29,18,195))
                        : new Color32(53,41,26,engraving ? (byte)120 : (byte)49);
                }
            }
            t.SetPixels32(pixels);
            t.Apply(true,true);
            return t;
        }
    }
}
