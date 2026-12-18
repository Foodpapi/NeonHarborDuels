using System.Collections.Generic;
using UnityEngine;

namespace NeonHarborDuels.UI
{
    /// <summary>
    /// Loads the original PNG art shipped under <c>Assets/Resources/Sprites</c>.
    ///
    /// Every texture in that folder is drawn from code by the project's sprite generator, so the
    /// game ships no third-party or ripped artwork. Missing textures return null and the caller
    /// simply keeps the flat-colour widget, which keeps the game usable before the art is imported.
    /// </summary>
    public static class SpriteLibrary
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>Returns the named texture, or null when it is not in the Resources folder.</summary>
        public static Texture2D Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            Texture2D cached;
            if (Cache.TryGetValue(key, out cached)) return cached;

            string path = "Sprites/" + key;
            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex == null)
            {
                // A texture imported as a Sprite still exposes its Texture2D.
                Sprite sprite = Resources.Load<Sprite>(path);
                if (sprite != null) tex = sprite.texture;
            }

            Cache[key] = tex;
            return tex;
        }

        /// <summary>Portrait for a character key: ines, ro, sable, voss, ferryman, player.</summary>
        public static Texture2D Portrait(string key) => Get("Portraits/" + key);

        /// <summary>Original card art for a Sacred card id.</summary>
        public static Texture2D Card(int id) => Get("Cards/card_" + id);

        /// <summary>The harbor duel-field backdrop.</summary>
        public static Texture2D Field() => Get("Duel/field");
    }
}
