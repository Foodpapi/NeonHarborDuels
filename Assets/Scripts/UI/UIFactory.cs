using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonHarborDuels.UI
{
    /// <summary>
    /// A screen built into the bootstrapper's UI root. <see cref="Shutdown"/> is called
    /// before the screen is replaced so listeners can detach.
    /// </summary>
    public interface IGameScreen
    {
        void Shutdown();
    }

    /// <summary>
    /// Code-only uGUI builders. The main scene ships without prefabs, so every widget is
    /// created here at runtime and kept consistent.
    /// </summary>
    internal static class UIFactory
    {
        private static Font defaultFont;

        private static Font DefaultFont
        {
            get
            {
                if (defaultFont == null)
                {
                    defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (defaultFont == null)
                    {
                        defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    }
                }

                return defaultFont;
            }
        }

        // ----------------------------------------------------------------- panel

        public static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            return CreatePanel(parent, name, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public static GameObject CreatePanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            go.GetComponent<Image>().color = color;
            return go;
        }

        // ---------------------------------------------------------------- label

        public static Text CreateLabel(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Text label = go.GetComponent<Text>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.font = DefaultFont;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        // ---------------------------------------------------------------- button

        /// <summary>Centered button defined by its size and its position relative to the screen center.</summary>
        public static Button CreateButton(Transform parent, string name, string label,
            Vector2 sizeDelta, Vector2 anchoredPosition, Action onClick)
        {
            return CreateButton(parent, name, label, rect =>
            {
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.sizeDelta = sizeDelta;
                rect.anchoredPosition = anchoredPosition;
            }, onClick);
        }

        /// <summary>Button defined by anchors and offsets inside its parent.</summary>
        public static Button CreateButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Action onClick)
        {
            return CreateButton(parent, name, label, rect =>
            {
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.offsetMin = offsetMin;
                rect.offsetMax = offsetMax;
            }, onClick);
        }

        private static Button CreateButton(Transform parent, string name, string label,
            Action<RectTransform> configureRect, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            configureRect(rect);

            Image image = go.GetComponent<Image>();
            image.color = new Color(0.08f, 0.13f, 0.22f, 0.96f);

            Button button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = new Color(0.08f, 0.13f, 0.22f, 0.96f),
                highlightedColor = new Color(0.16f, 0.30f, 0.46f, 1f),
                pressedColor = new Color(0.05f, 0.20f, 0.32f, 1f),
                selectedColor = new Color(0.16f, 0.30f, 0.46f, 1f),
                disabledColor = new Color(0.10f, 0.10f, 0.12f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f,
            };

            button.onClick.AddListener(() => onClick());

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);

            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text text = textGo.GetComponent<Text>();
            text.text = label;
            text.fontSize = 28;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = DefaultFont;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return button;
        }
    }
}
