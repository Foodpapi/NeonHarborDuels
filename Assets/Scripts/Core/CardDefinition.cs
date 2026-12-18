using UnityEngine;

namespace NeonHarborDuels.Core
{
    public enum CardRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3,
    }

    /// <summary>
    /// Static description of a single card. Cards can be authored as assets, but the
    /// bootstrapper also builds a starter set at runtime so the game runs out of the box.
    /// </summary>
    [CreateAssetMenu(fileName = "Card", menuName = "Neon Harbor Duels/Card", order = 1)]
    public sealed class CardDefinition : ScriptableObject
    {
        public string id = string.Empty;
        public string cardName = "Unnamed";

        [TextArea(2, 4)] public string description = string.Empty;

        [Min(0)] public int Cost = 1;
        [Min(0)] public int Attack = 1;
        [Min(0)] public int Health = 1;

        public CardRarity Rarity = CardRarity.Common;
        public Color AccentColor = new Color(0.2f, 0.85f, 1f);

        public string Id => string.IsNullOrWhiteSpace(id) ? cardName : id;
        public string CardName => cardName;
        public string Description => description;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(cardName))
            {
                cardName = "Unnamed";
            }
        }

        public override string ToString()
        {
            return $"{CardName} ({Cost}) {Attack}/{Health}";
        }
    }
}
