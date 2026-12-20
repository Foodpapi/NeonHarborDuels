using System.Collections.Generic;
using NeonHarbor;
using UnityEngine;

namespace NeonHarbor.DebugTools
{
    /// <summary>
    /// Debug-only switchboard for the F8 deck editor (<see cref="NeonHarbor.Sacred.LocalLibrary"/>).
    /// It is off by default; only <see cref="DeckDebugMode"/> - a component that exists solely in
    /// Assets/Scenes/MainDebug.unity - switches it on. In every normal scene the flag stays false,
    /// so gameplay is untouched.
    ///
    /// To remove the feature once the game is finished: delete MainDebug.unity and this whole
    /// Debug folder, then delete the blocks marked "DEBUG:" in LocalLibrary.cs.
    /// </summary>
    public static class DeckDebugAccess
    {
        /// <summary>True only in the debug scene: every card becomes addable and grants collection copies.</summary>
        public static bool Enabled { get; set; }

        /// <summary>Adds copies of a card to the collection and saves. Does nothing unless debug mode is on.</summary>
        public static void Grant(int id, int copies)
        {
            if (!Enabled || copies <= 0) return;

            var save = SaveData.Current;
            if (save.collection == null) save.collection = new Dictionary<uint, int>();
            save.collection.TryGetValue((uint)id, out var owned);
            save.collection[(uint)id] = owned + copies;
            save.Save();
            Debug.Log($"[NeonHarborDuels] DEBUG grant: +{copies} of card {id} (now {owned + copies}).");
        }
    }
}
