using System;
using System.Collections.Generic;
using System.IO;
using NeonHarbor.Duel;
using UnityEngine;

namespace NeonHarbor.DebugTools
{
    public static class DeckDebugAccess
    {
        public static bool Enabled { get; internal set; }

        /// <summary>Explicit .ydk picked in debug mode; overrides the player's deck for native duels.</summary>
        public static string SelectedDeckFile { get; set; }

        public static string SelectedDeckName =>
            string.IsNullOrEmpty(SelectedDeckFile) ? "(none)" : Path.GetFileNameWithoutExtension(SelectedDeckFile);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled=false; SelectedDeckFile=null; }

        /// <summary>All .ydk files under Assets/Decks, sorted.</summary>
        public static List<string> AvailableDecks()
        {
            var list = new List<string>();
            string dir = LocalDuelPaths.DecksDir;
            if (Directory.Exists(dir)) list.AddRange(Directory.GetFiles(dir, "*.ydk"));
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        /// <summary>Cycles the debug deck through Assets/Decks/*.ydk and back to none.</summary>
        public static string CycleDeck()
        {
            var files = AvailableDecks();
            if (files.Count == 0) { SelectedDeckFile = null; return SelectedDeckName; }
            int i = string.IsNullOrEmpty(SelectedDeckFile)
                ? -1
                : files.FindIndex(f => string.Equals(f, SelectedDeckFile, StringComparison.OrdinalIgnoreCase));
            i++;
            SelectedDeckFile = i >= files.Count ? null : files[i];
            return SelectedDeckName;
        }

        /// <summary>Replaces the player's deck with the picked .ydk, if debug mode has one.</summary>
        public static bool ApplyOverride(ref uint[] main, ref uint[] extra)
        {
            if (!Enabled || string.IsNullOrEmpty(SelectedDeckFile)) return false;
            if (!DeckListFile.TryLoad(SelectedDeckFile, out var m, out var e)) return false;
            main = m;
            extra = e;
            Debug.Log("[NeonHarborDuels] DEBUG deck override: " + SelectedDeckName);
            return true;
        }

        // Inventory is deliberately independent from the editor's unsaved deck draft.
        public static string Grant(int id, int copies)
        {
            if (!Enabled) return "Only available in MainDebug.";
            var save=SaveData.Current;
            if (save.ReadOnly) return "Protected save. No cards granted.";
            return Apply(save,id,copies,save.Save);
        }

        internal static string Apply(SaveData save,int id,int copies,Action write)
        {
            if (id<=0 || copies<=0 || save.ReadOnly) return "Cannot grant this card.";
            uint key=(uint)id;
            bool existed=save.collection.TryGetValue(key,out var old);
            if (old>int.MaxValue-copies) return "Collection limit reached.";
            save.collection[key]=old+copies;
            try { write(); }
            catch(Exception e)
            {
                if(existed) save.collection[key]=old; else save.collection.Remove(key);
                Debug.LogWarning("Card grant failed: "+e.Message);
                return "Save failed. Collection unchanged.";
            }
            return null;
        }
    }
}
