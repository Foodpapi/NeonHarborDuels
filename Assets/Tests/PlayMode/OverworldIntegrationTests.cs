using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NeonHarbor;
using NeonHarbor.Overworld;
using NeonHarbor.Sacred;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Tests
{
    /// <summary>
    /// Boots the real game in Play mode: the overworld opens, Ines talks, the stall sells a card,
    /// the east road loads Cranes Row, a duel screen starts, and the generated art loads.
    /// </summary>
    public class OverworldIntegrationTests
    {
        GameObject host;
        GameBootstrapper boot;
        int savedMoney;
        Dictionary<uint, int> savedCollection;
        static string TestSavePath => Path.Combine(Application.persistentDataPath, "save.test.json");

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Never let a test run write the player's real save.
            SaveData.PathOverride = TestSavePath;
            savedMoney = SaveData.Current.money;
            savedCollection = new Dictionary<uint, int>(SaveData.Current.collection);

            // Every test starts in the harbor, not wherever the last one (or the player) left off.
            OverworldState.MapId = OverworldState.DefaultMap;
            OverworldState.X = 20;
            OverworldState.Y = 13;
            OverworldState.HasPosition = true;

            var existing = GameBootstrapper.Instance;
            if (existing != null)
            {
                Object.Destroy(existing.gameObject);
                yield return null;
            }

            host = new GameObject("TestBootstrapper");
            boot = host.AddComponent<GameBootstrapper>();
            yield return null;
            Assert.IsInstanceOf<NeonHarborDuels.UI.MainMenuUI>(Field<object>(boot, "currentScreen"));
            boot.ShowOverworld();
            yield return null; // Test the legacy campaign explicitly.
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            yield return null;

            SaveData.Current.money = savedMoney;
            SaveData.Current.collection = savedCollection;

            OverworldState.MapId = OverworldState.DefaultMap;
            OverworldState.X = 20;
            OverworldState.Y = 13;

            SaveData.PathOverride = null;
            if (File.Exists(TestSavePath)) File.Delete(TestSavePath);
        }

        [UnityTest]
        public IEnumerator TitleOffersOnlyRpgChoicesAndReturnsFromOptions()
        {
            boot.ShowMainMenu();
            yield return null;
            var menu = Field<GameObject>(boot, "currentScreenObject");
            var buttons = menu.GetComponentsInChildren<Button>();
            CollectionAssert.AreEqual(new[] { "New Game", "Load Game", "Options" },
                System.Array.ConvertAll(buttons, b => b.GetComponentInChildren<Text>().text));
            Assert.AreEqual(SaveData.Exists, buttons[1].interactable);
            buttons[2].onClick.Invoke();
            Assert.IsFalse(buttons[0].gameObject.activeInHierarchy);
            menu.transform.Find("Options/BackButton").GetComponent<Button>().onClick.Invoke();
            CollectionAssert.AreEqual(buttons, menu.GetComponentsInChildren<Button>());
        }

        [UnityTest]
        public IEnumerator TheHarborBootsAndInesSellsACard()
        {
            var screen = Field<OverworldScreen>(boot, "currentScreen");
            Assert.IsNotNull(screen, "the legacy overworld should open on request");
            Assert.AreEqual("Ferry Landing", Field<Text>(screen, "districtText").text);

            // Stand next to Ines at (14,9) and talk.
            SaveData.Current.money = 1000; // deterministic: the user's save may hold anything
            SetField(screen, "playerCenter", new Vector2(15 * 64 + 32, 9 * 64 + 32));
            Invoke(screen, "Interact");
            yield return null;

            Assert.AreEqual("Ines", Field<Text>(screen, "speakerText").text);
            StringAssert.Contains("station key", Field<Text>(screen, "bodyText").text);

            screen.Choose(0); // Browse the stall
            yield return null;
            Assert.IsTrue(Field<GameObject>(screen, "shopPanel").activeSelf, "the shop should open");

            int money = SaveData.Current.money;
            SaveData.Current.collection.TryGetValue(15u, out int owned);
            Invoke(screen, "Buy", 0); // first entry: card 15 at 100g
            yield return null;
            Assert.AreEqual(money - 100, SaveData.Current.money, "buying should cost the price");
            Assert.AreEqual(owned + 1, SaveData.Current.collection[15u], "buying should add the card");

            Invoke(screen, "CloseShop");
            yield return null;
            Assert.IsFalse(Field<GameObject>(screen, "shopPanel").activeSelf, "the shop should close");
        }

        [UnityTest]
        public IEnumerator CrossingTheEastRoadLoadsCranesRow()
        {
            var screen = Field<OverworldScreen>(boot, "currentScreen");
            Assert.IsNotNull(screen);

            SetField(screen, "playerCenter", new Vector2(38 * 64 + 32, 12 * 64 + 32));
            yield return new WaitForSeconds(1.5f); // fade out, swap, fade in

            var map = Field<HarborMap>(screen, "map");
            Assert.AreEqual("cranes_row", map.id, "walking onto the east exit should load Cranes Row");
            Assert.AreEqual("Cranes Row", Field<Text>(screen, "districtText").text);
        }

        [UnityTest]
        public IEnumerator DuelChoiceStartsTheDuelScreen()
        {
            var savedDeck = new List<uint>(SaveData.Current.deck);
            // Force the Sacred duel screen: a pure Pegasus/local deck is routed to the native overlay instead.
            SaveData.Current.deck = new List<uint> { 1u, 2u, 3u };
            try
            {
                var screen = Field<OverworldScreen>(boot, "currentScreen");
                SetField(screen, "playerCenter", new Vector2(15 * 64 + 32, 9 * 64 + 32));
                Invoke(screen, "Interact");
                yield return null;

                screen.Choose(1); // Duel Ines
                yield return null;
                yield return null;

                var duel = Field<object>(boot, "currentScreen");
                Assert.IsNotNull(duel, "the duel screen should replace the overworld");
                Assert.AreEqual("SacredDuelScreen", duel.GetType().Name);
                Assert.IsNotNull(Field<DuelEngine>(duel, "engine"), "the duel engine should be running");
            }
            finally
            {
                SaveData.Current.deck = savedDeck;
            }
        }

        [Test]
        public void GeneratedArtLoadsForEveryPortraitAndCard()
        {
            foreach (var key in new[] { "ines", "ro", "sable", "voss", "ferryman", "player" })
                Assert.IsNotNull(SpriteLibrary.Portrait(key), "portrait " + key);

            foreach (var card in CardCodex.Load().All)
            {
                // Imported local cards use LocalLibrary.Picture art, not generated sprites.
                if (LocalLibrary.Available(card.id)) continue;
                Assert.IsNotNull(SpriteLibrary.Card(card.id), "card art " + card.id);
            }

            Assert.IsNotNull(SpriteLibrary.Field(), "duel field backdrop");
        }

        // ------------------------------------------------------------------ reflection

        static T Field<T>(object target, string name)
        {
            Assert.IsNotNull(target, "target for field " + name);
            var field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "field " + name + " on " + target.GetType().Name);
            return (T)field.GetValue(target);
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "field " + name + " on " + target.GetType().Name);
            field.SetValue(target, value);
        }

        static void Invoke(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, "method " + name + " on " + target.GetType().Name);
            method.Invoke(target, args);
        }
    }
}

