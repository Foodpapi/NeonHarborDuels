using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using NeonHarbor;
using NeonHarbor.Shop;

namespace NeonHarbor.Sacred
{
    /// <summary>One duelable character in the Sacred RPG mode.</summary>
    public sealed class SacredOpponent
    {
        public string id;
        public string displayName;
        public string intro;
        public int[] mainDeck;
        public int[] extraDeck;
        public int rewardMoney;
        public int[] rewardCards = new int[0];
        public string winFlag;
    }

    /// <summary>
    /// Sacred RPG mode state: the shared codex, the opponent roster, the shop inventory, the
    /// persisted save, and the deck builder that turns the save into legal Sacred deck lists.
    /// </summary>
    public static class SacredRpg
    {
        public static CardCodex Codex { get; private set; }
        public static ShopInventory Shop { get; private set; }
        public static readonly Dictionary<string, SacredOpponent> Opponents = new Dictionary<string, SacredOpponent>();
        public static bool Ready { get; private set; }

        public static void Boot()
        {
            if (Ready) return;
            Codex = CardCodex.Load();

            Opponents.Clear();
            string oppPath = Path.Combine(Application.streamingAssetsPath, "Sacred", "opponents.json");
            if (File.Exists(oppPath))
            {
                var loaded = JsonConvert.DeserializeObject<Dictionary<string, SacredOpponent>>(File.ReadAllText(oppPath));
                if (loaded != null)
                {
                    foreach (var kv in loaded)
                    {
                        if (kv.Value == null) continue;
                        if (string.IsNullOrEmpty(kv.Value.id)) kv.Value.id = kv.Key;
                        Opponents[kv.Key] = kv.Value;
                    }
                }
            }

            string shopPath = Path.Combine(Application.streamingAssetsPath, "Sacred", "shop.json");
            Shop = File.Exists(shopPath)
                ? ShopInventory.FromJson(File.ReadAllText(shopPath))
                : ScriptableObject.CreateInstance<ShopInventory>();

            EnsureSave();
            Ready = true;
        }

        /// <summary>Seeds a starter collection and deck the first time the RPG mode is opened.</summary>
        public static void EnsureSave()
        {
            var save = SaveData.Current;
            if (save.deck != null && save.deck.Count > 0)
            {
                if (!save.HasFlag("beacon_pack"))
                {
                    save.AddCard(25u, 2);
                    save.AddCard(26u, 1);
                    save.SetFlag("beacon_pack");
                    save.Save();
                }
                return;
            }
            save.SetFlag("beacon_pack");

            // Preserve currency and purchases when an old save has an empty deck.
            save.deck.Clear();
            foreach (int id in SacredDecks.PlayerMain)
            {
                save.deck.Add((uint)id);
                save.collection.TryGetValue((uint)id, out var n);
                save.collection[(uint)id] = n + 1;
            }
            foreach (int id in SacredDecks.PlayerExtra)
            {
                save.deck.Add((uint)id);
                save.collection.TryGetValue((uint)id, out var n);
                save.collection[(uint)id] = n + 1;
            }
            save.Save();
        }

        public static int Owned(int id)
        {
            if (LocalLibrary.Available(id)) return 3;
            var owned = SaveData.Current.collection;
            if (owned == null) return 0;
            owned.TryGetValue((uint)id, out var n);
            return n;
        }

        public static int CountInDeck(int id)
        {
            int n = 0;
            var deck = SaveData.Current.deck;
            if (deck == null) return 0;
            foreach (uint code in deck) if ((int)code == id) n++;
            return n;
        }

        public static int MainCount()
        {
            int n = 0;
            var deck = SaveData.Current.deck;
            if (deck == null) return 0;
            foreach (uint code in deck)
            {
                var def = Codex != null ? Codex.Get((int)code) : null;
                if (def != null && !def.IsExtraDeck) n++;
            }
            return n;
        }

        public static int ExtraCount()
        {
            int n = 0;
            var deck = SaveData.Current.deck;
            if (deck == null) return 0;
            foreach (uint code in deck)
            {
                var def = Codex != null ? Codex.Get((int)code) : null;
                if (def != null && def.IsExtraDeck) n++;
            }
            return n;
        }

        /// <summary>Why another copy cannot be added, or null if it can.</summary>
        public static string CanAddReason(int id)
        {
            var def = Codex != null ? Codex.Get(id) : null;
            if (def == null) return "Unknown card.";
            int inDeck = CountInDeck(id);
            if (inDeck >= Owned(id)) return "You do not own another copy.";
            if (inDeck >= 3) return "Three copies is the limit.";
            if (def.IsExtraDeck)
            {
                if (ExtraCount() >= 15) return "Extra deck is full (15).";
            }
            else if (MainCount() >= 60) return "Main deck is full (60).";
            return null;
        }

        public static bool CanAdd(int id) => CanAddReason(id) == null;

        /// <summary>Adds one copy to the deck. Returns null on success, otherwise a reason.</summary>
        public static string AddToDeck(int id)
        {
            string problem = CanAddReason(id);
            if (problem != null) return problem;
            SaveData.Current.deck.Add((uint)id);
            return null;
        }

        public static void RemoveFromDeck(int id)
        {
            var deck = SaveData.Current.deck;
            if (deck == null) return;
            for (int i = deck.Count - 1; i >= 0; i--)
                if ((int)deck[i] == id) { deck.RemoveAt(i); return; }
        }

        /// <summary>Main deck from the save; pads with the starter deck if the player has fewer than 40.</summary>
        public static int[] BuildMainDeck()
        {
            var save = SaveData.Current;
            var main = new List<int>();
            var counts = new Dictionary<int, int>();
            if (save.deck != null)
            {
                foreach (uint code in save.deck)
                {
                    int id = (int)code;
                    var def = Codex != null ? Codex.Get(id) : null;
                    if (def == null || def.IsExtraDeck) continue;
                    counts.TryGetValue(id, out var n);
                    if (n >= 3 || main.Count >= 60) continue;
                    counts[id] = n + 1;
                    main.Add(id);
                }
            }

            if (main.Count < 40)
            {
                foreach (int id in SacredDecks.PlayerMain)
                {
                    if (main.Count >= 40) break;
                    counts.TryGetValue(id, out var n);
                    if (n >= 3) continue;
                    counts[id] = n + 1;
                    main.Add(id);
                }
            }
            return main.ToArray();
        }

        public static int[] BuildExtraDeck()
        {
            var save = SaveData.Current;
            var extra = new List<int>();
            var counts = new Dictionary<int, int>();
            if (save.deck != null)
            {
                foreach (uint code in save.deck)
                {
                    int id = (int)code;
                    var def = Codex != null ? Codex.Get(id) : null;
                    if (def == null || !def.IsExtraDeck) continue;
                    counts.TryGetValue(id, out var n);
                    if (n >= 3 || extra.Count >= 15) continue;
                    counts[id] = n + 1;
                    extra.Add(id);
                }
            }
            return extra.ToArray();
        }

        public static string WinFlag(SacredOpponent opp)
        {
            return string.IsNullOrEmpty(opp.winFlag) ? "beat_" + opp.id : opp.winFlag;
        }

        public static int OpponentsBeaten()
        {
            int n = 0;
            foreach (var kv in Opponents)
                if (SaveData.Current.HasFlag(WinFlag(kv.Value))) n++;
            return n;
        }
    }
}

