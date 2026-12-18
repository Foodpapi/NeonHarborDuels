using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace NeonHarbor
{
    /// <summary>Everything persisted between sessions: money, card collection, deck, story flags.</summary>
    public class SaveData
    {
        public static SaveData Current { get; private set; } = Load();

        public int money = 500;
        public Dictionary<uint, int> collection = new();
        public List<uint> deck = new();
        public HashSet<string> flags = new();

        // Overworld position, so a reload drops the player back where they were.
        public string mapId = "";
        public int posX;
        public int posY;

        /// <summary>Test hook: when set, Save() writes here instead of the player's real save file.</summary>
        public static string PathOverride;

        static string PathOnDisk => string.IsNullOrEmpty(PathOverride)
            ? System.IO.Path.Combine(Application.persistentDataPath, "save.json")
            : PathOverride;

        public bool HasFlag(string f) => flags.Contains(f);
        public void SetFlag(string f) => flags.Add(f);

        public void AddCard(uint code, int n)
        {
            collection.TryGetValue(code, out var have);
            collection[code] = have + n;
        }

        public bool TrySpend(int amount)
        {
            if (money < amount) return false;
            money -= amount;
            return true;
        }

        public void Save() => File.WriteAllText(PathOnDisk, JsonConvert.SerializeObject(this));

        static SaveData Load()
        {
            try { if (File.Exists(PathOnDisk)) return JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(PathOnDisk)); }
            catch { /* corrupt save: start fresh */ }
            return new SaveData();
        }
    }
}
