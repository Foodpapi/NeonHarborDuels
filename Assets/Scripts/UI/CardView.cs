using UnityEngine;
using UnityEngine.UI;
using NeonHarborDuels.Core;

namespace NeonHarborDuels.UI
{
    /// <summary>
    /// Visual representation of one card. Used both for the hand and the collection grid.
    /// </summary>
    public sealed class CardView
    {
        public CardDefinition Card { get; }
        public GameObject Root { get; }

        private readonly Button button;
        private readonly Image frame;

        public CardView(CardDefinition card, Transform parent, Vector2 size, Vector2 anchoredPosition, bool interactive)
        {
            Card = card;

            Root = UIFactory.CreatePanel(parent, card.CardName,
                new Color(0.07f, 0.09f, 0.15f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform rect = Root.GetComponent<RectTransform>();
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            frame = Root.GetComponent<Image>();

            // Accent strip along the top edge.
            UIFactory.CreatePanel(Root.transform, "Accent", card.AccentColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(0f, 0f));

            UIFactory.CreateLabel(Root.transform, "Name", card.CardName, 20, Color.white,
                TextAnchor.UpperCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(6f, -44f), new Vector2(-6f, -10f));

            // Cost badge (bottom-left).
            UIFactory.CreatePanel(Root.transform, "CostBadge", new Color(0.05f, 0.12f, 0.20f, 0.95f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, 8f), new Vector2(52f, 52f));
            UIFactory.CreateLabel(Root.transform, "Cost", card.Cost.ToString(), 26, card.AccentColor,
                TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(8f, 8f), new Vector2(52f, 52f));

            // Stats badge (bottom-right).
            UIFactory.CreatePanel(Root.transform, "StatsBadge", new Color(0.05f, 0.12f, 0.20f, 0.95f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-58f, 8f), new Vector2(-8f, 52f));
            UIFactory.CreateLabel(Root.transform, "Stats",
                $"{card.Attack}/{card.Health}", 24, Color.white,
                TextAnchor.MiddleCenter, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-58f, 8f), new Vector2(-8f, 52f));

            UIFactory.CreateLabel(Root.transform, "Description",
                card.Description, 15, new Color(0.75f, 0.82f, 0.92f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(10f, 62f), new Vector2(-10f, -62f));

            button = interactive ? Root.AddComponent<Button>() : null;
            if (button != null)
            {
                button.transition = Selectable.Transition.ColorTint;
                button.targetGraphic = frame;
                button.colors = new ColorBlock
                {
                    normalColor = new Color(0.07f, 0.09f, 0.15f, 0.98f),
                    highlightedColor = new Color(0.14f, 0.20f, 0.30f, 1f),
                    pressedColor = new Color(0.05f, 0.14f, 0.22f, 1f),
                    selectedColor = new Color(0.14f, 0.20f, 0.30f, 1f),
                    disabledColor = new Color(0.07f, 0.09f, 0.15f, 0.6f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f,
                };
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }

        public void SetSelected(bool selected)
        {
            if (frame == null) return;
            frame.color = selected
                ? new Color(0.16f, 0.24f, 0.34f, 1f)
                : new Color(0.07f, 0.09f, 0.15f, 0.98f);
        }

        public void AddListener(UnityEngine.Events.UnityAction onClick)
        {
            if (button != null)
            {
                button.onClick.AddListener(onClick);
            }
        }
    }
}
