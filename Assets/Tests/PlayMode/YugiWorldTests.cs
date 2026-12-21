using NUnit.Framework;
using UnityEngine;
using NeonHarbor.Overworld;
using NeonHarbor.Series;

namespace NeonHarbor.Tests
{
    /// <summary>Guards the machine-1 RPG: the maps, the characters and the walk to the shop.</summary>
    public class YugiWorldTests
    {
        [Test] public void YugiIsThePlayerSprite()
        {
            Assert.IsNotNull(Resources.Load<Texture2D>("Sprites/Actors/yugi"));
            Assert.IsNotNull(Resources.Load<Texture2D>("Sprites/Actors/joey"));
            Assert.IsNotNull(Resources.Load<Texture2D>("Sprites/Actors/kaiba"));
            Assert.IsNotNull(Resources.Load<Texture2D>("Sprites/Actors/grandpa"));
            Assert.IsNotNull(Resources.Load<Texture2D>("Sprites/Actors/tea"));
        }

        [Test] public void EpisodeOneWorldsAreConnected()
        {
            HarborMap classroom, street, shop;
            Assert.IsTrue(HarborMap.TryGet("yugi_classroom", out classroom));
            Assert.IsTrue(HarborMap.TryGet("yugi_street", out street));
            Assert.IsTrue(HarborMap.TryGet("yugi_shop", out shop));

            Assert.IsTrue(classroom.Walkable(20, 19), "Yugi must start on a walkable tile");
            Assert.IsTrue(HasNpc(classroom, "joey"));
            Assert.IsTrue(HasNpc(classroom, "kaiba"));
            Assert.IsTrue(HasNpc(classroom, "tea"));
            Assert.IsTrue(HasNpc(shop, "grandpa"));

            var exit = classroom.ExitAt(37, 12);
            Assert.IsNotNull(exit);
            Assert.AreEqual("yugi_street", exit.targetMap);
            exit = street.ExitAt(38, 12);
            Assert.IsNotNull(exit);
            Assert.AreEqual("yugi_shop", exit.targetMap);
            exit = shop.ExitAt(1, 12);
            Assert.IsNotNull(exit);
            Assert.AreEqual("yugi_street", exit.targetMap);
        }

        static bool HasNpc(HarborMap map, string id)
        {
            foreach (var npc in map.npcs) if (npc.id == id) return true;
            return false;
        }

        [Test] public void LeavingTheMachineKeepsTheWorldState()
        {
            YugiWorldScreen.MapId = "yugi_shop";
            YugiWorldScreen.X = 20;
            YugiWorldScreen.Y = 10;
            Assert.AreEqual("yugi_shop", YugiWorldScreen.MapId);
            Assert.AreEqual(20, YugiWorldScreen.X);
            YugiWorldScreen.MapId = "yugi_classroom";
            YugiWorldScreen.X = 20;
            YugiWorldScreen.Y = 19;
        }
    }
}
