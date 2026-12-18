using System;
using System.IO;
using NeonHarbor.Duel;
using NeonHarbor.Overworld;
using NeonHarbor.Shop;
using UnityEngine;

namespace NeonHarbor.World
{
    /// <summary>Shop screen (buy list + sell list) and a small notice box, in immediate-mode GUI.</summary>
    public class ShopUI : MonoBehaviour
    {
        ShopInventory _shop; Action _onClose; string _message = "";
        string _notice; Action _onNoticeClosed;
        Vector2 _buyScroll, _sellScroll;
        CdbCardSource _cards;

        CdbCardSource Cards => _cards ??= new CdbCardSource(
            Path.Combine(Application.streamingAssetsPath, "WindBot", "cards.cdb"));

        public void Open(ShopInventory shop, Action onClose)
        {
            _shop = shop; _onClose = onClose; _message = ""; GridPlayerController.InputLocked = true;
        }

        public void Notice(string text, Action onClosed) { _notice = text; _onNoticeClosed = onClosed; }

        const int SellRatioDivisor = 2; // cards sell for half their shop price (or 50 if the shop doesn't list them)

        int SellPrice(uint code)
        {
            if (_shop != null)
                foreach (var e in _shop.entries) if (e.cardCode == code) return Mathf.Max(1, e.price / SellRatioDivisor);
            return 50;
        }

        void OnGUI()
        {
            if (_notice != null)
            {
                GUILayout.BeginArea(new Rect(Screen.width / 2 - 220, Screen.height / 2 - 60, 440, 120), GUI.skin.box);
                GUILayout.Label(_notice);
                if (GUILayout.Button("OK")) { var cb = _onNoticeClosed; _notice = null; _onNoticeClosed = null; cb?.Invoke(); }
                GUILayout.EndArea();
                return;
            }
            if (_shop == null) return;

            var save = SaveData.Current;
            GUILayout.BeginArea(new Rect(40, 40, Screen.width - 80, Screen.height - 80), GUI.skin.box);
            GUILayout.Label($"<b>Shop</b>     Money: {save.money}     {_message}");
            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.Width((Screen.width - 100) / 2));
            GUILayout.Label("Buy");
            _buyScroll = GUILayout.BeginScrollView(_buyScroll);
            for (int i = 0; i < _shop.entries.Count; i++)
            {
                var e = _shop.entries[i];
                if (GUILayout.Button($"{Cards.Name(e.cardCode)} - {e.price}"))
                    _message = ShopService.Buy(_shop, i) switch
                    {
                        PurchaseResult.Ok => "Bought " + Cards.Name(e.cardCode),
                        PurchaseResult.NotEnoughMoney => "Not enough money.",
                        PurchaseResult.OutOfStock => "Sold out.",
                        _ => "Not available yet.",
                    };
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            GUILayout.Label("Sell");
            _sellScroll = GUILayout.BeginScrollView(_sellScroll);
            foreach (var kv in new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<uint, int>>(save.collection))
            {
                if (kv.Value <= 0) continue;
                int price = SellPrice(kv.Key);
                if (GUILayout.Button($"{Cards.Name(kv.Key)} x{kv.Value} - sell for {price}"))
                {
                    ShopService.Sell(kv.Key, price);
                    _message = "Sold " + Cards.Name(kv.Key);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            if (GUILayout.Button("Leave"))
            {
                _shop = null; GridPlayerController.InputLocked = false;
                var cb = _onClose; _onClose = null; cb?.Invoke();
            }
            GUILayout.EndArea();
        }

        void OnDestroy() => _cards?.Dispose();
    }
}
