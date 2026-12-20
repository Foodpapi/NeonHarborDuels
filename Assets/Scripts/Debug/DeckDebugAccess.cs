using System;
using UnityEngine;

namespace NeonHarbor.DebugTools
{
    public static class DeckDebugAccess
    {
        public static bool Enabled { get; internal set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Enabled=false;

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
