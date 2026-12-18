using UnityEngine;

namespace NeonHarborDuels.Core
{
    /// <summary>
    /// Tunable settings for Neon Harbor Duels. The bootstrapper creates a default
    /// instance at runtime so the game is playable without any authored assets.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Neon Harbor Duels/Game Config", order = 0)]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Identity")]
        public string GameTitle = "Neon Harbor Duels";

        [SerializeField] private string gameVersion = "0.1.0";

        [Header("Duel Rules")]
        [Min(1)] public int StartingHealth = 30;
        [Min(1)] public int StartingMana = 1;
        [Min(1)] public int MaxMana = 10;
        [Min(1)] public int StartingHandSize = 5;
        [Min(1)] public int DeckSize = 24;
        [Min(0)] public int OpponentTurnDamage = 2;

        public string Version => string.IsNullOrWhiteSpace(gameVersion) ? "0.1.0" : gameVersion;
    }
}
