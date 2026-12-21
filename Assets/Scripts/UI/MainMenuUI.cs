using System;
using UnityEngine;
using UnityEngine.UI;
using NeonHarbor;
using NeonHarborDuels.Bootstrap;

namespace NeonHarborDuels.UI
{
    public sealed class MainMenuUI : IGameScreen
    {
        const string VolumeKey = "Audio.MasterPercent";
        const string FullscreenKey = "Display.Fullscreen";
        readonly GameObject main, options, confirm;
        readonly Text volume, display;
        int percent;
        bool fullscreen;

        public MainMenuUI(GameBootstrapper game, Transform root)
        {
            main = UIFactory.CreatePanel(root, "TitleMenu", Color.clear);
            options = UIFactory.CreatePanel(root, "Options", Color.clear);
            confirm = UIFactory.CreatePanel(root, "ConfirmNewGame", Color.clear);

            Heading(main, game.Config.GameTitle, 80);
            Add(main, "NewGameButton", "New Game", 52, () =>
            {
                if (SaveData.Exists) Show(confirm);
                else game.NewGame();
            });
            var load = Add(main, "LoadGameButton", "Load Game", -36, game.ContinueGame);
            load.interactable = SaveData.Exists;
            if (!load.interactable) load.GetComponentInChildren<Text>().color = Color.gray;
            Add(main, "OptionsButton", "Options", -124, () => Show(options));

            Heading(confirm, "Replace your saved game?", 48);
            Add(confirm, "CancelButton", "Cancel", 52, () => Show(main));
            Add(confirm, "ReplaceButton", "Replace Save", -36, game.NewGame);

            percent = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 100), 0, 100);
            AudioListener.volume = percent / 100f;
            fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
            if (!Application.isEditor && Screen.fullScreen != fullscreen)
                Screen.fullScreen = fullscreen;

            Heading(options, "Options", 64);
            var center = new Vector2(.5f, .5f);
            volume = UIFactory.CreateLabel(options.transform, "Volume", "", 26, Color.white,
                TextAnchor.MiddleCenter, center, center, new Vector2(-155, 18), new Vector2(155, 86));
            Add(options, "Quieter", "-", 52, () => ChangeVolume(-10), -196, 68);
            Add(options, "Louder", "+", 52, () => ChangeVolume(10), 196, 68);
            display = Add(options, "Fullscreen", "", -36, ToggleFullscreen).GetComponentInChildren<Text>();
            Add(options, "BackButton", "Back", -124, () => Show(main));
            Refresh();
            Show(main);
        }

        void Show(GameObject page)
        {
            main.SetActive(page == main);
            options.SetActive(page == options);
            confirm.SetActive(page == confirm);
        }

        void ChangeVolume(int delta)
        {
            percent = Mathf.Clamp(percent + delta, 0, 100);
            AudioListener.volume = percent / 100f;
            PlayerPrefs.SetInt(VolumeKey, percent);
            Refresh();
        }

        void ToggleFullscreen()
        {
            fullscreen = !fullscreen;
            if (!Application.isEditor) Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            Refresh();
        }

        void Refresh()
        {
            volume.text = $"Master Volume  {percent}%";
            display.text = fullscreen ? "Fullscreen   On" : "Fullscreen   Off";
        }

        static void Heading(GameObject page, string title, int size)
        {
            var center = new Vector2(.5f, .5f);
            UIFactory.CreateLabel(page.transform, "Title", title, size, new Color(.2f, .9f, 1f),
                TextAnchor.MiddleCenter, center, center, new Vector2(-700, 130), new Vector2(700, 250));
        }

        static Button Add(GameObject page, string name, string label, float y, Action click,
            float x = 0, float width = 460)
        {
            return UIFactory.CreateButton(page.transform, name, label, new Vector2(width, 68),
                new Vector2(x, y), click);
        }

        public void Shutdown() { }
    }
}
