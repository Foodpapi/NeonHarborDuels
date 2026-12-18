using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace NeonHarbor.Shop
{
    [CreateAssetMenu(menuName = "Neon Harbor/Shop")]
    public class ShopInventory : ScriptableObject
    {
        public string shopId;
        public List<Entry> entries = new();

        /// <summary>Builds an inventory at runtime from JSON ({"shopId":..., "entries":[{cardCode,price,stock,requiresFlag}]}).</summary>
        public static ShopInventory FromJson(string json)
        {
            var inv = CreateInstance<ShopInventory>();
            JsonConvert.PopulateObject(json, inv);
            return inv;
        }

        [System.Serializable]
        public struct Entry
        {
            public uint cardCode;
            public int price;
            [Tooltip("-1 = unlimited stock")] public int stock;
            public string requiresFlag;
        }
    }

    public enum PurchaseResult { Ok, NotEnoughMoney, OutOfStock, Locked }

    public static class ShopService
    {
        // Remaining stock per shop+card for this session.
        static readonly Dictionary<string, int> Sold = new();

        public static PurchaseResult Buy(ShopInventory shop, int index, int qty = 1)
        {
            var e = shop.entries[index];
            var save = SaveData.Current;

            if (!string.IsNullOrEmpty(e.requiresFlag) && !save.HasFlag(e.requiresFlag)) return PurchaseResult.Locked;

            var key = shop.shopId + ":" + e.cardCode;
            Sold.TryGetValue(key, out var sold);
            if (e.stock >= 0 && sold + qty > e.stock) return PurchaseResult.OutOfStock;

            if (!save.TrySpend(e.price * qty)) return PurchaseResult.NotEnoughMoney;

            save.AddCard(e.cardCode, qty);
            Sold[key] = sold + qty;
            save.Save();
            return PurchaseResult.Ok;
        }

        public static int Sell(uint code, int unitPrice, int qty = 1)
        {
            var save = SaveData.Current;
            save.collection.TryGetValue(code, out var have);
            qty = Mathf.Min(qty, have);
            if (qty <= 0) return 0;
            save.collection[code] = have - qty;
            save.money += unitPrice * qty;
            save.Save();
            return qty;
        }
    }
}
