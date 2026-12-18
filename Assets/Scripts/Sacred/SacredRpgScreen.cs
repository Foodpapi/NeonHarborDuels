using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NeonHarbor;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Sacred
{
    /// <summary>
    /// Sacred RPG hub: save summary, opponent roster and the mode's actions
    /// (duel, shop, deck editor, save, main menu).
    /// </summary>
    public sealed class SacredRpgScreen : IGameScreen
    {
        readonly GameBootstrapper game;
        readonly Transform root;
        readonly Text moneyText;
        readonly Text deckText;
        readonly Text rosterText;
        readonly Text messageText;
        readonly List<Button> opponentButtons = new List<Button>();
        readonly List<SacredOpponent> opponentList = new List<SacredOpponent>();
        string message = "";

        public SacredRpgScreen(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;
            SacredRpg.Boot();

            MakeLabel("Title", "Sacred RPG", 58, new Color(0.20f, 0.90f, 1.00f), TextAnchor.MiddleCenter, 0f, -150f, 80f, 1000f);
            moneyText = MakeLabel("Money", "", 30, new Color(0.40f, 1.00f, 0.70f), TextAnchor.MiddleLeft, -700f, -20f, 44f, 420f);
            deckText = MakeLabel("Deck", "", 24, new Color(0.80f, 0.85f, 0.95f), TextAnchor.MiddleLeft, -700f, 20f, 44f, 420f);
            rosterText = MakeLabel("Roster", "", 22, new Color(0.70f, 0.80f, 0.95f), TextAnchor.MiddleLeft, -700f, 60f, 44f, 420f);
            messageText = MakeLabel("Message", "", 24, new Color(1.00f, 0.90f, 0.60f), TextAnchor.MiddleCenter, 0f, -360f, 40f, 900f);

            MakeButton("Shop", "Shop", 240f, 56f, -520f, -440f, () => game.ShowSacredShop());
            MakeButton("Deck", "Deck Editor", 240f, 56f, -180f, -440f, () => game.ShowSacredDeck());
            MakeButton("Save", "Save", 240f, 56f, 180f, -440f, () => { SaveData.Current.Save(); message = "Game saved."; Refresh(); });
            MakeButton("Menu", "Main Menu", 240f, 56f, 520f, -440f, () => game.ShowMainMenu());

            BuildRoster();
            Refresh();
        }

        void BuildRoster()
        {
            opponentList.Clear();
            opponentButtons.Clear();
            foreach (var kv in SacredRpg.Opponents) opponentList.Add(kv.Value);

            for (int i = 0; i < opponentList.Count; i++)
            {
                int index = i;
                var opp = opponentList[i];
                var btn = MakeButton("Opp" + i, "", 680f, 64f, 140f, 200f - i * 80f,
                    () => game.StartSacredRpgDuel(opponentList[index]));
                MakeRaw(btn.transform, "Portrait", SpriteLibrary.Portrait(PortraitKey(opp.displayName)),
                    new Vector2(56f, 56f), new Vector2(-290f, 0f));
                opponentButtons.Add(btn);
            }
        }

        void Refresh()
        {
            var save = SaveData.Current;
            moneyText.text = "Money: " + save.money;
            deckText.text = "Deck: " + SacredRpg.MainCount() + " main / " + SacredRpg.ExtraCount() + " extra";
            rosterText.text = "Beaten: " + SacredRpg.OpponentsBeaten() + " / " + opponentList.Count;
            messageText.text = message;

            for (int i = 0; i < opponentButtons.Count && i < opponentList.Count; i++)
            {
                var opp = opponentList[i];
                bool beaten = save.HasFlag(SacredRpg.WinFlag(opp));
                string label = opp.displayName + "\n" + opp.intro + "\nReward " + opp.rewardMoney + "g" + (beaten ? "  ·  BEATEN" : "");
                opponentButtons[i].GetComponentInChildren<Text>().text = label;
                opponentButtons[i].GetComponentInChildren<Text>().fontSize = 16;
            }
        }

        Text MakeLabel(string name, string text, int size, Color color, TextAnchor align, float x, float y, float h, float w)
        {
            return UIFactory.CreateLabel(root, name, text, size, color, align,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x - w * 0.5f, y - h * 0.5f), new Vector2(x + w * 0.5f, y + h * 0.5f));
        }

        Button MakeButton(string name, string label, float w, float h, float x, float y, Action onClick)
        {
            return UIFactory.CreateButton(root, name, label, new Vector2(w, h), new Vector2(x, y), onClick);
        }

        RawImage MakeRaw(Transform parent, string name, Texture2D texture, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
            var raw = go.GetComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            return raw;
        }

        static string PortraitKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return "player";
            if (name.IndexOf("Ines", StringComparison.OrdinalIgnoreCase) >= 0) return "ines";
            if (name.IndexOf("Ferryman", StringComparison.OrdinalIgnoreCase) >= 0) return "ferryman";
            if (name.IndexOf("Sable", StringComparison.OrdinalIgnoreCase) >= 0) return "sable";
            if (name.IndexOf("Voss", StringComparison.OrdinalIgnoreCase) >= 0) return "voss";
            if (name.IndexOf("Ro", StringComparison.OrdinalIgnoreCase) >= 0) return "ro";
            return "player";
        }

        public void Shutdown() { }
    }
}
