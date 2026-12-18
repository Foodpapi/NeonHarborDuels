using System;
using UnityEngine;
using UnityEngine.UI;
using NeonHarborDuels.Bootstrap;

namespace NeonHarborDuels.UI
{
    /// <summary>
    /// Title screen shown by the bootstrapper when the main scene loads.
    /// </summary>
    public sealed class MainMenuUI : IGameScreen
    {
        private readonly GameBootstrapper game;
        private readonly Transform root;

        public MainMenuUI(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;
            Build();
        }

        private void Build()
        {
            Label("Title", game.Config.GameTitle, 84, new Color(0.20f, 0.90f, 1.00f),
                TextAnchor.MiddleCenter, 0f, 300f, 120f, 1400f);

            Label("Subtitle", $"A neon harbor card duel  ·  v{game.Config.Version}", 26,
                new Color(0.70f, 0.80f, 0.95f), TextAnchor.MiddleCenter, 0f, 225f, 50f, 1000f);

            Button("PlayButton", "Enter the Harbor", 460f, 76f, 0f, 120f, () => game.ShowOverworld());
            Button("SacredButton", "Sacred Duel (Modern Rules)", 460f, 76f, 0f, 30f, () => game.StartSacredDuel());
            Button("SacredRpgButton", "Sacred RPG", 460f, 76f, 0f, -60f, () => game.ShowSacredRpg());
            Button("CollectionButton", "Collection", 460f, 76f, 0f, -150f, () => game.ShowCollection());
            Button("QuitButton", "Quit", 460f, 76f, 0f, -240f, () => game.Quit());

            Label("Footer", "Unity 2022.3.55f1 LTS  ·  built-in render pipeline", 18,
                new Color(0.45f, 0.55f, 0.70f), TextAnchor.MiddleCenter, 0f, -480f, 40f, 1000f);
        }

        void Label(string name, string text, int size, Color color, TextAnchor align, float x, float y, float h, float w)
        {
            UIFactory.CreateLabel(root, name, text, size, color, align,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x - w * 0.5f, y - h * 0.5f), new Vector2(x + w * 0.5f, y + h * 0.5f));
        }

        void Button(string name, string label, float w, float h, float x, float y, Action onClick)
        {
            UIFactory.CreateButton(root, name, label, new Vector2(w, h), new Vector2(x, y), onClick);
        }

        public void Shutdown()
        {
            // Nothing to unsubscribe from.
        }
    }
}
