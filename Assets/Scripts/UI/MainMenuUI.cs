using System;
using UnityEngine;
using UnityEngine.UI;
using NeonHarbor;
using NeonHarbor.DebugTools;
using NeonHarborDuels.Bootstrap;

namespace NeonHarborDuels.UI
{
    /// <summary>
    /// Title screen shown when the game starts (Main and MainDebug alike): new game, continue,
    /// and the standalone modes.
    /// </summary>
    public sealed class MainMenuUI : IGameScreen
    {
        private readonly GameBootstrapper game;
        private readonly Transform root;
        private Button _newGameButton;
        private bool _newGameArmed;

        public MainMenuUI(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;
            Build();
        }

        private void Build()
        {
            Label("Title", game.Config.GameTitle, 84, new Color(0.20f, 0.90f, 1.00f),
                TextAnchor.MiddleCenter, 0f, 310f, 120f, 1400f);

            Label("Subtitle", $"A neon harbor card duel  ·  v{game.Config.Version}", 26,
                new Color(0.70f, 0.80f, 0.95f), TextAnchor.MiddleCenter, 0f, 238f, 50f, 1000f);

            Button("ContinueButton", "Continue  ·  Load Game", 0f, 180f, () => game.ContinueGame())
                .interactable = SaveData.Exists;

            _newGameButton = Button("NewGameButton", "New Game", 0f, 98f, OnNewGame);

            Button("DuelWorldButton", "Duel World  ·  Machine 1: Play as Yugi", 0f, 16f, () => game.ShowYugiWorld());
            Button("PlayButton", "Enter the Harbor", 0f, -66f, () => game.ShowOverworld());
            Button("SacredButton", "Sacred Duel (Modern Rules)", 0f, -148f, () => game.StartSacredDuel());
            Button("SacredRpgButton", "Sacred RPG", 0f, -230f, () => game.ShowSacredRpg());
            Button("CollectionButton", "Collection", 0f, -312f, () => game.ShowCollection());
            Button("QuitButton", "Quit", 0f, -394f, () => game.Quit());

            // In the debug scene this replaces the footer with the .ydk deck picker used by native duels.
            if (DeckDebugAccess.Enabled)
                Button("DebugDeckButton", "Debug deck: " + DeckDebugAccess.SelectedDeckName + "   (click to cycle)", 0f, -480f,
                    () => { DeckDebugAccess.CycleDeck(); game.ShowMainMenu(); });
            else
                Label("Footer", "Unity 2022.3.55f1 LTS  ·  built-in render pipeline", 18,
                    new Color(0.45f, 0.55f, 0.70f), TextAnchor.MiddleCenter, 0f, -480f, 40f, 1000f);
        }

        // A single click should never wipe a save, so the first click only arms the button.
        private void OnNewGame()
        {
            if (!_newGameArmed)
            {
                _newGameArmed = true;
                _newGameButton.GetComponentInChildren<Text>().text = "New Game  ·  click again to erase progress";
                return;
            }
            game.NewGame();
        }

        void Label(string name, string text, int size, Color color, TextAnchor align, float x, float y, float h, float w)
        {
            UIFactory.CreateLabel(root, name, text, size, color, align,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x - w * 0.5f, y - h * 0.5f), new Vector2(x + w * 0.5f, y + h * 0.5f));
        }

        Button Button(string name, string label, float x, float y, Action onClick)
        {
            return UIFactory.CreateButton(root, name, label, new Vector2(460f, 68f), new Vector2(x, y), onClick);
        }

        public void Shutdown()
        {
            // Nothing to unsubscribe from.
        }
    }
}
