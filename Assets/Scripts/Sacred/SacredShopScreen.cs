using System;
using System.Collections.Generic;
using NeonHarbor;
using NeonHarbor.Shop;
using UnityEngine;
using UnityEngine.UI;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Sacred
{
    /// <summary>
    /// Sacred shop: buy from the stall inventory and sell from the collection.
    /// Reuses <see cref="ShopService"/> and <see cref="SaveData"/>; names come from the Sacred codex.
    /// </summary>
    public sealed class SacredShopScreen : IGameScreen
    {
        const int SellPerPage = 16;
        const int SellRatioDivisor = 2;

        readonly GameBootstrapper game;
        readonly Transform root;
        readonly ShopInventory shop;
        readonly CardCodex codex;
        readonly Text moneyText;
        readonly Text hintText;
        readonly Text messageText;
        readonly List<Button> buyButtons = new List<Button>();
        readonly List<Button> sellButtons = new List<Button>();
        readonly List<KeyValuePair<uint, int>> sellEntries = new List<KeyValuePair<uint, int>>();
        readonly Dictionary<string, int> sold = new Dictionary<string, int>();
        int sellPage;
        string message = "";

        public SacredShopScreen(GameBootstrapper game, Transform root, ShopInventory shop)
        {
            this.game = game;
            this.root = root;
            this.shop = shop;
            codex = SacredRpg.Codex ?? CardCodex.Load();

            MakeLabel("Title", "Harbor Stall", 48, new Color(0.20f, 0.90f, 1.00f), TextAnchor.MiddleCenter, 0f, -150f, 70f, 900f);
            moneyText = MakeLabel("Money", "", 30, new Color(0.40f, 1.00f, 0.70f), TextAnchor.MiddleLeft, -700f, -40f, 44f, 420f);
            hintText = MakeLabel("Hint", "Selling adds the money but removes the card from your collection.",
                20, new Color(0.55f, 0.65f, 0.80f), TextAnchor.MiddleCenter, 0f, -380f, 34f, 900f);
            messageText = MakeLabel("Message", "", 24, new Color(1.00f, 0.90f, 0.60f), TextAnchor.MiddleCenter, 0f, -470f, 40f, 900f);

            MakeLabel("BuyHeader", "Buy", 28, new Color(0.80f, 0.85f, 0.95f), TextAnchor.MiddleLeft, -600f, 220f, 36f, 400f);
            MakeLabel("SellHeader", "Sell", 28, new Color(0.80f, 0.85f, 0.95f), TextAnchor.MiddleLeft, 300f, 220f, 36f, 400f);

            MakeButton("Leave", "Leave", 240f, 56f, 0f, -440f, () => game.ShowSacredRpg());
            MakeButton("Prev", "Prev", 150f, 48f, 300f, -380f, () => { sellPage--; Refresh(); });
            MakeButton("Next", "Next", 150f, 48f, 470f, -380f, () => { sellPage++; Refresh(); });

            BuildBuy();
            BuildSell();
            Refresh();
        }

        void BuildBuy()
        {
            buyButtons.Clear();
            if (shop == null) return;
            for (int i = 0; i < shop.entries.Count; i++)
            {
                int index = i;
                buyButtons.Add(MakeButton("Buy" + i, "", 640f, 30f, -380f, 180f - i * 30f, () => Buy(index)));
            }
        }

        void BuildSell()
        {
            sellButtons.Clear();
            for (int i = 0; i < SellPerPage; i++)
            {
                int row = i;
                sellButtons.Add(MakeButton("Sell" + i, "", 640f, 28f, 380f, 180f - i * 30f, () => SellAt(row)));
            }
        }

        void Buy(int i)
        {
            if (shop == null || i < 0 || i >= shop.entries.Count) return;
            var e = shop.entries[i];
            var result = ShopService.Buy(shop, i);
            switch (result)
            {
                case PurchaseResult.Ok:
                    var key = shop.shopId + ":" + e.cardCode;
                    sold.TryGetValue(key, out var n);
                    sold[key] = n + 1;
                    message = "Bought " + CardName(e.cardCode) + ".";
                    break;
                case PurchaseResult.NotEnoughMoney: message = "Not enough money."; break;
                case PurchaseResult.OutOfStock: message = "Sold out."; break;
                default: message = "Not available yet."; break;
            }
            Refresh();
        }

        void SellAt(int row)
        {
            int entry = sellPage * SellPerPage + row;
            if (entry < 0 || entry >= sellEntries.Count) return;
            var kv = sellEntries[entry];
            int price = SellPrice(kv.Key);
            int n = ShopService.Sell(kv.Key, price);
            message = n > 0 ? ("Sold " + CardName(kv.Key) + " x" + n + ".") : "Nothing to sell.";
            Refresh();
        }

        int SellPrice(uint code)
        {
            if (shop != null)
                foreach (var e in shop.entries)
                    if (e.cardCode == code) return Mathf.Max(1, e.price / SellRatioDivisor);
            return 50;
        }

        string CardName(uint code)
        {
            var def = codex.Get((int)code);
            return def != null ? def.name : ("Card " + code);
        }

        void Refresh()
        {
            var save = SaveData.Current;
            moneyText.text = "Money: " + save.money;
            messageText.text = message;

            if (shop != null)
            {
                for (int i = 0; i < buyButtons.Count && i < shop.entries.Count; i++)
                {
                    var e = shop.entries[i];
                    bool locked = !string.IsNullOrEmpty(e.requiresFlag) && !save.HasFlag(e.requiresFlag);
                    string stock = e.stock < 0 ? "unlimited" : (e.stock - SoldCount(e.cardCode)).ToString();
                    buyButtons[i].GetComponentInChildren<Text>().text =
                        CardName(e.cardCode) + "  ·  " + e.price + "g  ·  stock " + stock + (locked ? "  ·  locked" : "");
                    buyButtons[i].GetComponentInChildren<Text>().fontSize = 15;
                    buyButtons[i].interactable = !locked;
                }
            }

            sellEntries.Clear();
            if (save.collection != null)
            {
                foreach (var kv in save.collection)
                    if (kv.Value > 0 && codex.Get((int)kv.Key) != null)
                        sellEntries.Add(kv);
            }

            int pages = Mathf.Max(1, Mathf.CeilToInt(sellEntries.Count / (float)SellPerPage));
            sellPage = Mathf.Clamp(sellPage, 0, pages - 1);

            for (int i = 0; i < sellButtons.Count; i++)
            {
                int idx = sellPage * SellPerPage + i;
                if (idx >= sellEntries.Count)
                {
                    sellButtons[i].gameObject.SetActive(false);
                    continue;
                }
                var kv = sellEntries[idx];
                sellButtons[i].gameObject.SetActive(true);
                sellButtons[i].GetComponentInChildren<Text>().text =
                    CardName(kv.Key) + " x" + kv.Value + "  ·  sell " + SellPrice(kv.Key) + "g";
                sellButtons[i].GetComponentInChildren<Text>().fontSize = 15;
            }
        }

        int SoldCount(uint code)
        {
            if (shop == null) return 0;
            sold.TryGetValue(shop.shopId + ":" + code, out var n);
            return n;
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

        public void Shutdown() { }
    }
}
