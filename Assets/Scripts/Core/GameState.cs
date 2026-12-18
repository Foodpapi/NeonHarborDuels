using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonHarborDuels.Core
{
    /// <summary>
    /// Mutable runtime state for a single duel.
    /// </summary>
    [Serializable]
    public sealed class GameState
    {
        public string PlayerName = "Captain";
        public string OpponentName = "Harbor Warden";

        public int PlayerHealth;
        public int PlayerMaxHealth;
        public int PlayerMana;
        public int PlayerMaxMana;

        public int OpponentHealth;
        public int OpponentMaxHealth;
        public int OpponentMana;
        public int OpponentMaxMana;

        public int Turn = 1;
        public bool IsPlayerTurn = true;
        public bool IsOver;
        public string Winner;

        public List<CardDefinition> Hand = new List<CardDefinition>();
        public List<CardDefinition> Deck = new List<CardDefinition>();
        public List<CardDefinition> Discard = new List<CardDefinition>();

        public static GameState CreateNew(GameConfig config, CardDatabase cards)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (cards == null) throw new ArgumentNullException(nameof(cards));

            var state = new GameState
            {
                PlayerMaxHealth = Mathf.Max(1, config.StartingHealth),
                OpponentMaxHealth = Mathf.Max(1, config.StartingHealth),
                PlayerMaxMana = Mathf.Max(1, config.StartingMana),
                OpponentMaxMana = Mathf.Max(1, config.StartingMana),
            };

            state.PlayerHealth = state.PlayerMaxHealth;
            state.OpponentHealth = state.OpponentMaxHealth;
            state.PlayerMana = state.PlayerMaxMana;
            state.OpponentMana = state.OpponentMaxMana;

            var rng = new System.Random(20261217);
            int deckSize = Mathf.Max(config.StartingHandSize, config.DeckSize);
            for (int i = 0; i < deckSize; i++)
            {
                state.Deck.Add(cards.Get(rng.Next(cards.Count)));
            }

            for (int i = 0; i < config.StartingHandSize && state.Deck.Count > 0; i++)
            {
                state.Hand.Add(state.Deck[state.Deck.Count - 1]);
                state.Deck.RemoveAt(state.Deck.Count - 1);
            }

            return state;
        }

        /// <summary>
        /// Plays the card at <paramref name="handIndex"/>, spending mana and dealing damage.
        /// Returns true when the card was actually played.
        /// </summary>
        public bool PlayCard(int handIndex)
        {
            if (IsOver || !IsPlayerTurn) return false;
            if (handIndex < 0 || handIndex >= Hand.Count) return false;

            CardDefinition card = Hand[handIndex];
            if (card.Cost > PlayerMana) return false;

            PlayerMana -= card.Cost;
            OpponentHealth = Mathf.Max(0, OpponentHealth - card.Attack);
            Hand.RemoveAt(handIndex);
            Discard.Add(card);

            if (OpponentHealth <= 0)
            {
                EndDuel(PlayerName);
            }

            return true;
        }

        /// <summary>
        /// Ends the player's turn: the opponent retaliates, then a fresh turn begins.
        /// </summary>
        public void EndTurn(GameConfig config)
        {
            if (IsOver || !IsPlayerTurn) return;

            int damage = Mathf.Max(0, config.OpponentTurnDamage);
            PlayerHealth = Mathf.Max(0, PlayerHealth - damage);

            if (PlayerHealth <= 0)
            {
                EndDuel(OpponentName);
                return;
            }

            Turn++;
            IsPlayerTurn = true;
            PlayerMaxMana = Mathf.Min(config.MaxMana, PlayerMaxMana + 1);
            PlayerMana = PlayerMaxMana;
            DrawCards(1);
        }

        public bool CanAfford(CardDefinition card)
        {
            return card != null && !IsOver && IsPlayerTurn && card.Cost <= PlayerMana;
        }

        private void DrawCards(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (Deck.Count == 0)
                {
                    if (Discard.Count == 0) break;
                    Deck.AddRange(Discard);
                    Discard.Clear();
                    Shuffle(Deck, new System.Random());
                }

                Hand.Add(Deck[Deck.Count - 1]);
                Deck.RemoveAt(Deck.Count - 1);
            }
        }

        private static void Shuffle(List<CardDefinition> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void EndDuel(string winner)
        {
            IsOver = true;
            Winner = winner;
        }
    }
}
