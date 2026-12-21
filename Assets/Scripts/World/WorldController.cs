using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using NeonHarbor.Dialogue;
using NeonHarbor.Duel;
using NeonHarbor.Overworld;
using NeonHarbor.Shop;
using UnityEngine;

namespace NeonHarbor.World
{
    /// <summary>One duelable character, loaded from StreamingAssets/Data/opponents.json.</summary>
    public class OpponentDef
    {
        public string displayName;
        public string windBotDeck;           // name of a deck in WindBot's Decks folder
        public int rewardMoney;
        public List<uint> rewardCards = new();
        public string winFlag;               // set when the player wins (default "beat_<id>")
    }

    /// <summary>
    /// Wires dialogue actions to the shop and duel screens. Created automatically in every scene, so a scene only
    /// needs a player, an NPC and colliders. Actions: "shop:&lt;shopId&gt;" and "duel:&lt;opponentId&gt;".
    /// </summary>
    public class WorldController : MonoBehaviour
    {
        static WorldController _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("World");
            DontDestroyOnLoad(go);
            go.AddComponent<DialogueRunner>();
            go.AddComponent<DialogueUI>();
            go.AddComponent<ShopUI>();
            var duel = go.AddComponent<DuelDebugView>();
            duel.enabled = false;
            _instance = go.AddComponent<WorldController>();
        }

        DialogueRunner _dialogue; ShopUI _shop; DuelDebugView _duel;
        Dictionary<string, OpponentDef> _opponents;

        void Start()
        {
            _dialogue = GetComponent<DialogueRunner>();
            _shop = GetComponent<ShopUI>();
            _duel = GetComponent<DuelDebugView>();
            _dialogue.ActionRequested += OnAction;
            var path = Path.Combine(Application.streamingAssetsPath, "Data", "opponents.json");
            _opponents = File.Exists(path)
                ? JsonConvert.DeserializeObject<Dictionary<string, OpponentDef>>(File.ReadAllText(path))
                : new Dictionary<string, OpponentDef>();
        }

        void OnAction(string action)
        {
            var parts = action.Split(':', 2);
            if (parts[0] == "shop") OpenShop(parts[1]);
            else if (parts[0] == "duel") StartDuel(parts[1]);
            else { Debug.LogWarning("Unknown dialogue action: " + action); _dialogue.Resume(); }
        }

        void OpenShop(string shopId)
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Data", "shops", shopId + ".json");
            if (!File.Exists(path)) { Debug.LogError("Missing shop file " + path); _dialogue.Resume(); return; }
            _shop.Open(ShopInventory.FromJson(File.ReadAllText(path)), _dialogue.Resume);
        }

        void StartDuel(string opponentId)
        {
            if (!_opponents.TryGetValue(opponentId, out var opp)) { Debug.LogError("Unknown opponent " + opponentId); _dialogue.Resume(); return; }

            Sacred.SacredRpg.Boot();
            string problem = null;
            DeckBuilder.Result deck;
            if (Sacred.NicoStarter.TryNative(SaveData.Current.deck,out var codes))
                deck = new DeckBuilder.Result { Main = codes, Extra = System.Array.Empty<uint>() };
            else
                using (var cards = new CdbCardSource(LocalDuelPaths.CardsCdb))
                    deck = DeckBuilder.FromCollection(SaveData.Current, cards, out problem);
            if (deck == null && DeckListFile.TryLoadStarterDeckPegasus(out var starterMain, out var starterExtra))
            {
                // Starting deck: Starter Deck: Pegasus until the collection can field a legal deck.
                deck = new DeckBuilder.Result { Main = starterMain, Extra = starterExtra };
                problem = null;
            }
            if (deck == null) { _shop.Notice(problem, _dialogue.Resume); return; }

            GridPlayerController.InputLocked = true;
            _duel.Begin(deck.Main, deck.Extra, opp.displayName, opp.windBotDeck, winner =>
            {
                var save = SaveData.Current;
                if (winner == 0)
                {
                    save.money += opp.rewardMoney;
                    foreach (var c in opp.rewardCards) save.AddCard(c, 1);
                    save.SetFlag(string.IsNullOrEmpty(opp.winFlag) ? "beat_" + opponentId : opp.winFlag);
                    save.Save();
                }
                _dialogue.Resume();
            });
        }
    }

    /// <summary>Turns the player's collection into a legal-looking deck: up to 3 copies per card, 40-60 main cards.</summary>
    public static class DeckBuilder
    {
        const uint ExtraTypes = 0x40 | 0x2000 | 0x800000 | 0x4000000;
        public class Result { public uint[] Main, Extra; }

        public static Result FromCollection(SaveData save, ICardSource cards, out string problem)
        {
            var main = new List<uint>(); var extra = new List<uint>();
            foreach (var kv in save.collection)
            {
                if (!cards.TryGet(kv.Key, out var d, out _)) continue;
                int copies = Mathf.Min(kv.Value, 3);
                bool isExtra = (d.type & ExtraTypes) != 0;
                for (int i = 0; i < copies; i++)
                {
                    if (isExtra) { if (extra.Count < 15) extra.Add(kv.Key); }
                    else if (main.Count < 60) main.Add(kv.Key);
                }
            }
            if (main.Count < 40)
            {
                problem = $"You need at least 40 cards to duel (you have {main.Count}). Buy more at the stall.";
                return null;
            }
            problem = null;
            return new Result { Main = main.ToArray(), Extra = extra.ToArray() };
        }
    }
}
