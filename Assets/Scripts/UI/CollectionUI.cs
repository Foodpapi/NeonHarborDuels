using UnityEngine;
using UnityEngine.UI;
using NeonHarborDuels.Bootstrap;

namespace NeonHarborDuels.UI
{
    /// <summary>
    /// Read-only grid of every card in the database.
    /// </summary>
    public sealed class CollectionUI : IGameScreen
    {
        private readonly GameBootstrapper game;
        private readonly Transform root;

        public CollectionUI(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;
            Build();
        }

        private void Build()
        {
            UIFactory.CreateLabel(root, "Title", "Collection", 60, new Color(0.20f, 0.90f, 1.00f),
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -140f), new Vector2(0f, -40f));

            UIFactory.CreateLabel(root, "Subtitle",
                $"{game.Cards.Count} cards in the harbor", 24, new Color(0.70f, 0.80f, 0.95f),
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -190f), new Vector2(0f, -150f));

            const float cardWidth = 200f;
            const float cardHeight = 260f;
            const float stepX = 220f;
            const float rowY = 60f;
            const float rowStep = -290f;
            const int columns = 5;

            var cards = game.Cards.Cards;
            for (int i = 0; i < cards.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                float x = (column - (columns - 1) * 0.5f) * stepX;
                float y = rowY + row * rowStep;

                new CardView(cards[i], root, new Vector2(cardWidth, cardHeight), new Vector2(x, y), false);
            }

            UIFactory.CreateButton(root, "BackButton", "Back",
                new Vector2(320f, 72f), new Vector2(0f, -420f), () => game.ShowMainMenu());
        }

        public void Shutdown()
        {
            // Nothing to unsubscribe from.
        }
    }
}
