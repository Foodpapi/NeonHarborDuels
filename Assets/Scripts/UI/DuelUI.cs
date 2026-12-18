using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NeonHarborDuels.Core;
using NeonHarborDuels.Bootstrap;

namespace NeonHarborDuels.UI
{
    /// <summary>
    /// Minimal playable duel screen: opponent/player bars, a card hand, and End Turn.
    /// </summary>
    public sealed class DuelUI : IGameScreen
    {
        private const float CardWidth = 190f;
        private const float CardHeight = 250f;
        private const float CardGap = 18f;

        private readonly GameBootstrapper game;
        private readonly Transform root;
        private readonly List<CardView> hand = new List<CardView>();

        private Text opponentLabel;
        private Text playerLabel;
        private Text bannerLabel;
        private Text turnLabel;

        public DuelUI(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;
            game.StateChanged += Refresh;
            Build();
            Refresh();
        }

        private void Build()
        {
            // Opponent bar.
            UIFactory.CreatePanel(root, "OpponentBar", new Color(0.05f, 0.07f, 0.12f, 0.85f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -90f), new Vector2(0f, 0f));

            opponentLabel = UIFactory.CreateLabel(root, "OpponentLabel", string.Empty, 28, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -70f), new Vector2(-40f, -20f));

            // Player bar.
            UIFactory.CreatePanel(root, "PlayerBar", new Color(0.05f, 0.07f, 0.12f, 0.85f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 110f));

            playerLabel = UIFactory.CreateLabel(root, "PlayerLabel", string.Empty, 28, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.6f, 0f),
                new Vector2(40f, 20f), new Vector2(-40f, 90f));

            UIFactory.CreateButton(root, "EndTurnButton", "End Turn",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-260f, 20f), new Vector2(-20f, 90f),
                () => game.EndTurn());

            bannerLabel = CenteredLabel("Banner", string.Empty, 34, new Color(0.20f, 0.90f, 1.00f),
                TextAnchor.MiddleCenter, new Vector2(1200f, 60f), new Vector2(0f, 120f));

            turnLabel = CenteredLabel("TurnLabel", string.Empty, 22, new Color(0.70f, 0.80f, 0.95f),
                TextAnchor.MiddleCenter, new Vector2(900f, 40f), new Vector2(0f, 180f));
        }

        private void Refresh()
        {
            GameState state = game.State;
            if (state == null) return;

            opponentLabel.text = $"{state.OpponentName}\nHP {state.OpponentHealth}/{state.OpponentMaxHealth}   Mana {state.OpponentMana}/{state.OpponentMaxMana}";
            playerLabel.text = $"{state.PlayerName}\nHP {state.PlayerHealth}/{state.PlayerMaxHealth}   Mana {state.PlayerMana}/{state.PlayerMaxMana}";
            turnLabel.text = $"Turn {state.Turn}   ·   Deck {state.Deck.Count}   ·   Discard {state.Discard.Count}";

            if (state.IsOver)
            {
                bool won = string.Equals(state.Winner, state.PlayerName);
                bannerLabel.text = won ? "Victory — the harbor is yours." : "Defeat — the tide took you.";
                bannerLabel.color = won ? new Color(0.35f, 1.00f, 0.60f) : new Color(1.00f, 0.40f, 0.45f);
            }
            else
            {
                bannerLabel.text = "Your move, Captain.";
                bannerLabel.color = new Color(0.20f, 0.90f, 1.00f);
            }

            RebuildHand();
        }

        private void RebuildHand()
        {
            foreach (CardView view in hand)
            {
                if (view.Root != null)
                {
                    UnityEngine.Object.Destroy(view.Root);
                }
            }
            hand.Clear();

            GameState state = game.State;
            if (state == null) return;

            int count = state.Hand.Count;
            float total = count * CardWidth + (count - 1) * CardGap;
            float startX = -total * 0.5f + CardWidth * 0.5f;

            for (int i = 0; i < count; i++)
            {
                int index = i;
                CardDefinition card = state.Hand[i];

                CardView view = new CardView(card, root, new Vector2(CardWidth, CardHeight),
                    new Vector2(startX + i * (CardWidth + CardGap), -280f), true);

                bool playable = state.CanAfford(card);
                view.SetInteractable(playable);
                view.AddListener(() => game.PlayCard(index));

                hand.Add(view);
            }
        }

        private Text CenteredLabel(string name, string text, int fontSize, Color color, TextAnchor alignment,
            Vector2 rectSize, Vector2 position)
        {
            Vector2 half = rectSize * 0.5f;
            return UIFactory.CreateLabel(root, name, text, fontSize, color, alignment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(position.x - half.x, position.y - half.y),
                new Vector2(position.x + half.x, position.y + half.y));
        }

        public void Shutdown()
        {
            game.StateChanged -= Refresh;

            foreach (CardView view in hand)
            {
                if (view.Root != null)
                {
                    UnityEngine.Object.Destroy(view.Root);
                }
            }
            hand.Clear();
        }
    }
}
