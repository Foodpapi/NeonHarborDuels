using System;
using System.Collections.Generic;
using NeonHarbor.Duel;

namespace NeonHarbor.Sacred
{
    public static class NicoStarter
    {
        const uint Offset = 1000000000;
        const string Granted = "nico.pegasus.v1";
        static readonly List<uint> ids = Load();
        static readonly HashSet<uint> members = new(ids);

        static List<uint> Load()
        {
            var list = new List<uint>();
            if (!DeckListFile.TryLoadStarterDeckPegasus(out var main,out var extra) ||
                main.Length != 50 || extra.Length != 0) return list;
            foreach (uint code in main)
            {
                if (code == 0 || code >= Offset || list.Contains(Offset+code)) return new List<uint>();
                list.Add(Offset+code);
            }
            return list;
        }

        public static bool Contains(uint id) => members.Contains(id);
        public static IEnumerable<uint> Cards => ids.AsReadOnly();

        public static bool Seed(SaveData save)
        {
            if (save.ReadOnly || save.HasFlag(Granted)) return false;
            if (ids.Count != 50)
            {
                UnityEngine.Debug.LogError("Missing or invalid StarterDeckPegasus.ydk. Save unchanged.");
                return false;
            }
            var old = new List<uint>();
            foreach (int i in SacredDecks.PlayerMain) old.Add((uint)i);
            foreach (int i in SacredDecks.PlayerExtra) old.Add((uint)i);
            var remaining = new List<uint>(save.deck);
            bool unchanged = remaining.Count == old.Count && old.TrueForAll(id => remaining.Remove(id));
            if (unchanged)
                foreach (uint id in old)
                    if (save.collection.TryGetValue(id,out int count))
                    {
                        if (count <= 1) save.collection.Remove(id);
                        else save.collection[id] = count-1;
                    }
            if (unchanged || save.deck.Count == 0) save.deck = new List<uint>(ids);
            foreach (uint id in ids) save.AddCard(id,1);
            save.SetFlag(Granted);
            save.SetFlag("beacon_pack");
            return true;
        }

        // Only pure local decks containing a Pegasus card need this path.
        public static bool TryNative(List<uint> deck,out uint[] main)
        {
            main = Array.Empty<uint>();
            if (deck.Count < 40 || deck.Count > 60 || !deck.Exists(Contains) ||
                !deck.TrueForAll(id => Contains(id) || LocalLibrary.Available((int)id))) return false;
            main = deck.ConvertAll(id => id-Offset).ToArray();
            return true;
        }
    }
}
