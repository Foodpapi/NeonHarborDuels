using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonHarborDuels.Core
{
    /// <summary>
    /// In-memory registry of every card available to a duel.
    /// </summary>
    public sealed class CardDatabase
    {
        private readonly List<CardDefinition> cards = new List<CardDefinition>();

        public IReadOnlyList<CardDefinition> Cards => cards;

        public int Count => cards.Count;

        public void Add(CardDefinition card)
        {
            if (card != null)
            {
                cards.Add(card);
            }
        }

        public CardDefinition Get(int index)
        {
            if (cards.Count == 0)
            {
                return null;
            }

            return cards[Mathf.Clamp(index, 0, cards.Count - 1)];
        }

        public CardDefinition FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            for (int i = 0; i < cards.Count; i++)
            {
                if (string.Equals(cards[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return cards[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Builds the built-in starter set used when the project has no card assets yet.
        /// </summary>
        public static CardDatabase CreateStarterSet()
        {
            var database = new CardDatabase();

            for (int i = 0; i < StarterCards.Length; i++)
            {
                var card = ScriptableObject.CreateInstance<CardDefinition>();
                StarterCards[i](card);
                database.Add(card);
            }

            return database;
        }

        private static readonly Action<CardDefinition>[] StarterCards = BuildStarterCards();

        private static Action<CardDefinition>[] BuildStarterCards()
        {
            return new Action<CardDefinition>[]
            {
                c => Configure(c, "neon-drone", "Neon Drone",
                    "A scrap-built scout that hums with harbor static.",
                    1, 2, 1, CardRarity.Common, new Color(0.30f, 0.85f, 1.00f)),

                c => Configure(c, "dock-pug", "Dock Pug",
                    "Loyal, damp, and surprisingly bitey.",
                    1, 1, 2, CardRarity.Common, new Color(0.55f, 0.80f, 0.40f)),

                c => Configure(c, "voltage-cat", "Voltage Cat",
                    "Nine lives, all of them charged.",
                    2, 3, 2, CardRarity.Common, new Color(1.00f, 0.85f, 0.30f)),

                c => Configure(c, "harbor-siren", "Harbor Siren",
                    "Her song reroutes the traffic lights.",
                    2, 2, 3, CardRarity.Rare, new Color(0.90f, 0.40f, 1.00f)),

                c => Configure(c, "chrome-kraken", "Chrome Kraken",
                    "It ships in from the fog. Nobody orders it.",
                    3, 4, 4, CardRarity.Rare, new Color(0.20f, 0.95f, 0.85f)),

                c => Configure(c, "signal-wolf", "Signal Wolf",
                    "Hunts in packs across the radio bands.",
                    3, 5, 3, CardRarity.Rare, new Color(0.40f, 0.65f, 1.00f)),

                c => Configure(c, "tide-reaper", "Tide Reaper",
                    "Collects what the harbor owes.",
                    4, 6, 4, CardRarity.Epic, new Color(0.85f, 0.25f, 0.35f)),

                c => Configure(c, "neon-leviathan", "Neon Leviathan",
                    "The billboard on its back never turns off.",
                    5, 7, 7, CardRarity.Epic, new Color(0.20f, 0.55f, 1.00f)),

                c => Configure(c, "zero-harbor", "Zero Harbor",
                    "A ghost frequency wearing a coat.",
                    6, 8, 6, CardRarity.Legendary, new Color(1.00f, 0.30f, 0.60f)),

                c => Configure(c, "the-lantern", "The Lantern",
                    "It lights the way. It also sees you.",
                    7, 10, 8, CardRarity.Legendary, new Color(1.00f, 0.75f, 0.25f)),
            };
        }

        private static void Configure(CardDefinition card, string id, string name, string description,
            int cost, int attack, int health, CardRarity rarity, Color accent)
        {
            card.id = id;
            card.cardName = name;
            card.description = description;
            card.Cost = cost;
            card.Attack = attack;
            card.Health = health;
            card.Rarity = rarity;
            card.AccentColor = accent;
        }
    }
}
