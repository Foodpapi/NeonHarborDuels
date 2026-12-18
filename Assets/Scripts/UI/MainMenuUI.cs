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
            UIFactory.CreateLabel(root, "Title", game.Config.GameTitle, 84, new Color(0.20f, 0.90f, 1.00f),
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -240f), new Vector2(0f, -90f));

            UIFactory.CreateLabel(root, "Subtitle",
                $"A neon harbor card duel  ·  v{game.Config.Version}", 26, new Color(0.70f, 0.80f, 0.95f),
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -330f), new Vector2(0f, -250f));

            UIFactory.CreateButton(root, "PlayButton", "Enter the Harbor",
                new Vector2(460f, 84f), new Vector2(0f, -20f), () => game.StartDuel());

            UIFactory.CreateButton(root, "SacredButton", "Sacred Duel (Modern Rules)",
                new Vector2(460f, 84f), new Vector2(0f, -120f), () => game.StartSacredDuel());

            UIFactory.CreateButton(root, "CollectionButton", "Collection",
                new Vector2(460f, 84f), new Vector2(0f, -210f), () => game.ShowCollection());

            UIFactory.CreateButton(root, "QuitButton", "Quit",
                new Vector2(460f, 84f), new Vector2(0f, -305f), () => game.Quit());

            UIFactory.CreateLabel(root, "Footer",
                "Unity 2022.3.55f1 LTS  ·  built-in render pipeline", 18, new Color(0.45f, 0.55f, 0.70f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 20f), new Vector2(0f, 60f));
        }

        public void Shutdown()
        {
            // Nothing to unsubscribe from.
        }
    }
}
