using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using NeonHarbor.Series;

namespace NeonHarbor.Tests
{
    /// <summary>Guards the RPG Maker export/import path and the machine-1 RPG.</summary>
    public class YugiWorldTests
    {
        [Test] public void RpgMakerMapsExportIntoUnity()
        {
            var classroom = RpgMap.Load("yugi_classroom");
            var street = RpgMap.Load("yugi_street");
            var shop = RpgMap.Load("yugi_shop");
            Assert.IsNotNull(classroom);
            Assert.IsNotNull(street);
            Assert.IsNotNull(shop);
            Assert.AreEqual(20, classroom.width);
            Assert.AreEqual(15, classroom.height);
            Assert.AreEqual("DuelWorld_A2", classroom.tileset);
            Assert.IsTrue(HasNpc(classroom, "joey"));
            Assert.IsTrue(HasNpc(classroom, "kaiba"));
            Assert.IsTrue(HasNpc(classroom, "tea"));
            Assert.IsTrue(HasNpc(shop, "grandpa"));
            Assert.AreEqual("yugi_street", classroom.ExitAt(19, 7).target);
            Assert.AreEqual("yugi_shop", street.ExitAt(19, 7).target);
            Assert.AreEqual("yugi_street", shop.ExitAt(0, 7).target);
            Assert.IsTrue(classroom.Walkable(19, 7), "classroom exit door must be walkable");
            Assert.IsTrue(shop.Walkable(0, 7), "shop exit door must be walkable");
            Assert.IsTrue(HasTile(classroom, 11), "classroom needs its chalkboard tile");
            Assert.IsTrue(HasTile(street, 27), "street should include a crosswalk");
            Assert.IsTrue(HasTile(shop, 21), "shop should include displayed card shelves");
        }

        [Test] public void RpgMakerTilesAndSpritesRender()
        {
            var sheet = RpgArt.Tileset();
            Assert.IsNotNull(sheet);
            Assert.AreEqual(768, sheet.width);
            Assert.AreEqual(384, sheet.height);

            var yugi = RpgArt.Character("Yugi");
            Assert.IsNotNull(yugi);
            Assert.AreEqual(48, yugi.width);
            Assert.AreEqual(48, yugi.height);

            var map = RpgMap.Load("yugi_classroom");
            var rendered = RpgArt.Render(map);
            Assert.IsNotNull(rendered);
            Assert.AreEqual(20 * 48, rendered.width);
            Assert.AreEqual(15 * 48, rendered.height);
        }

        [Test] public void AnimeCastSpritesheetsAreDistinctAndProperlyPacked()
        {
            string[] names = { "Yugi", "Joey", "Kaiba", "Tea", "Grandpa", "Jaden", "Alexis", "Chazz", "Zane", "Bastion", "Syrus" };
            var signatures = new HashSet<uint>();
            foreach (var name in names)
            {
                var sheet = Resources.Load<Texture2D>("Series/Art/Char_" + name);
                Assert.IsNotNull(sheet, "Missing character sheet " + name);
                Assert.AreEqual(192, sheet.width);
                Assert.AreEqual(96, sheet.height);
                var frame = RpgArt.Character(name);
                Assert.IsNotNull(frame, "Missing front frame " + name);
                Assert.AreEqual(48, frame.width);
                Assert.AreEqual(48, frame.height);
                uint hash = 2166136261;
                foreach (var pixel in frame.GetPixels32())
                {
                    hash = unchecked((hash ^ pixel.r) * 16777619);
                    hash = unchecked((hash ^ pixel.g) * 16777619);
                    hash = unchecked((hash ^ pixel.b) * 16777619);
                    hash = unchecked((hash ^ pixel.a) * 16777619);
                }
                Assert.IsTrue(signatures.Add(hash), "Character art should be distinct: " + name);
            }
        }

        [Test] public void RpgMakerTilesActuallyRender()
        {
            var map = RpgMap.Load("yugi_classroom");
            var tex = RpgArt.Render(map);
            Assert.IsNotNull(tex);
            // The map now places varied pixel-art tiles. The old bottom-left sampling left these blank.
            Color floor = tex.GetPixel(10 * 48 + 30, (map.height - 1 - 2) * 48 + 30);
            Assert.Greater(floor.r, 0.2f, "wood floor should be painted, not the dark clear colour");
            Assert.Greater(floor.g, 0.1f);
            Color chalkboard = tex.GetPixel(9 * 48 + 24, (map.height - 1 - 1) * 48 + 24);
            Assert.Greater(chalkboard.g, chalkboard.r, "chalkboard should render its own green tile art");
        }

        [Test] public void YugiStartsOnWalkableTileAndWallsBlock()
        {
            var map = RpgMap.Load("yugi_classroom");
            Assert.IsTrue(map.Walkable(map.startX, map.startY));
            Assert.IsFalse(map.Walkable(0, 0));
            Assert.IsFalse(map.Walkable(3, 4));   // a desk tile
        }

        [Test] public void EveryEpisodeHasAnRpgScript()
        {
            var index = Resources.Load<TextAsset>("Series/Scripts/index");
            Assert.IsNotNull(index);
            int count = (int)Newtonsoft.Json.Linq.JObject.Parse(index.text)["count"];
            Assert.AreEqual(1215, count);

            var first = Resources.Load<TextAsset>("Series/Scripts/1_1");
            Assert.IsNotNull(first);
            var script = Newtonsoft.Json.Linq.JObject.Parse(first.text);
            Assert.AreEqual("Yugi Muto", (string)script["protagonist"]);
            Assert.AreEqual("The Heart of the Cards", (string)script["title"]);
            var scenes = (Newtonsoft.Json.Linq.JArray)script["scenes"];
            Assert.GreaterOrEqual(scenes.Count, 5);
            Assert.AreEqual("duel", (string)scenes[2]["type"]);
            Assert.AreEqual("walk", (string)scenes[4]["type"]);
        }

        [Test] public void GxWorldIsBuiltFromItsScript()
        {
            var campus = RpgMap.Load("gx_campus");
            Assert.IsNotNull(campus);
            Assert.IsTrue(HasNpc(campus, "alexis"));
            Assert.IsTrue(HasNpc(campus, "chazz"));
            Assert.AreEqual("gx_arena", campus.ExitAt(19, 7).target);
            Assert.IsNotNull(RpgArt.Character("Jaden"));

            var script = Resources.Load<TextAsset>("Series/Scripts/2_1");
            Assert.IsNotNull(script);
            var body = script.text;
            StringAssert.Contains("Jaden Yuki", body);
            StringAssert.Contains("The Next King of Games", body);
            StringAssert.Contains("Walk to Chazz Princeton", body);
        }

        static bool HasTile(RpgMap map, int tileId)
        {
            foreach (var row in map.tiles)
                foreach (var id in row)
                    if (id == tileId) return true;
            return false;
        }

        static bool HasNpc(RpgMap map, string id)
        {
            if (map.npcs == null) return false;
            foreach (var npc in map.npcs) if (npc.id == id) return true;
            return false;
        }
    }
}
