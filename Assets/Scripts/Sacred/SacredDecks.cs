using System.Collections.Generic;

namespace NeonHarbor.Sacred
{
    /// <summary>
    /// Deck lists for the Sacred Cards duel mode. Main decks are 40-60 cards and extra decks are 4 cards,
    /// matching the modern (Master Rule 5) limits used by the engine.
    /// </summary>
    public static class SacredDecks
    {
        /// <summary>Player deck: a WATER/Thunder harbor build that can reach fusion, synchro and Xyz.</summary>
        public static readonly int[] PlayerMain = new[]
        {
            16, 16,            // Neon Sprite (Tuner)
            21, 21,            // Harbor Oracle (Pendulum)
            15, 15, 15,        // Abyss Fish
            25, 25,            // Beacon Pilot
            22, 22,            // Reef Turtle
            6, 6,              // Chrome Kraken
            7, 7,              // Harbor Siren
            14, 14,            // Storm Petrel
            4, 4,              // Voltage Cat
            8, 8,              // Lantern Spirit
            2, 2,              // Neon Lancer
            3,                  // Dock Guardian
            1,                  // Harbor Dragon (fusion material)
            30, 30,            // Harbor Bolt
            31, 31,            // Neon Recharge
            32, 32,            // Tide Call
            34, 34,            // Reef Shield
            35,                 // Harbor Fog
            36, 36,            // Neon Surge
            37,                 // Recycle
            38,                 // Piercing Light
            39,                 // Extra Fate
            40,                 // Neon Storm
            50, 50,            // Harbor Ward
            52,                 // Floodgate
        };

        public static readonly int[] PlayerExtra = new[] { 17, 18, 19, 26 };

        /// <summary>AI deck: a DARK/Dragon build with a ritual monster and its own extra deck.</summary>
        public static readonly int[] AiMain = new[]
        {
            1, 1, 1,           // Harbor Dragon
            10, 10,            // Zero Harbor
            11, 11,            // The Lantern
            12, 12,            // Fog Wraith
            9, 9,              // Tide Reaper
            13, 13,            // Cargo Golem
            5, 5,              // Signal Wolf
            16, 16,            // Neon Sprite
            21, 21, 25,        // Harbor Oracle and Beacon Pilot
            20,                // Lantern Deity
            33,                // Lantern Rite
            30, 30,            // Harbor Bolt
            31, 31,            // Neon Recharge
            32, 32,            // Tide Call
            34, 34,            // Reef Shield
            35,                 // Harbor Fog
            36, 36,            // Neon Surge
            37,                 // Recycle
            38,                 // Piercing Light
            39,                 // Extra Fate
            40,                 // Neon Storm
            50, 50,            // Harbor Ward
            52,                 // Floodgate
        };

        public static readonly int[] AiExtra = new[] { 17, 18, 19, 26 };

        public static int PlayerMainCount => PlayerMain.Length;
        public static int AiMainCount => AiMain.Length;
    }
}

