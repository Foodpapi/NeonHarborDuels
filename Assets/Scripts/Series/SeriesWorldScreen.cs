using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NeonHarbor.Crown;
using NeonHarbor.Sacred;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Series
{
    /// <summary>
    /// A walkable series world driven by the exported RPG Maker maps and the per-episode
    /// event scripts. Machine 2 (Jaden / GX) is the first world built on this engine.
    /// Scene types: talk (dialogue), walk (reach a character), duel (story/my deck).
    /// </summary>
    public sealed class SeriesWorldScreen : IGameScreen
    {
        const float MoveSpeed = 5.5f;
        const float CharacterSize = 48f;

        [Serializable] sealed class Scene
        {
            public string type, speaker, text, opponent, deck, label, to;
        }

        [Serializable] sealed class Episode
        {
            public string id, series, protagonist, title, deckPreset;
            public int machine, episode;
            public Scene[] scenes;
        }

        sealed class CharView
        {
            public string id, name;
            public int x, y;
            public RawImage image;
        }

        readonly GameBootstrapper game;
        readonly Transform root;
        readonly int machine;
        readonly string protagonist, deckPreset, startMap, spriteKey;

        RpgMap map;
        RectTransform viewport, worldRoot;
        RawImage mapImage, playerImage;
        readonly List<CharView> chars = new List<CharView>();
        Vector2 playerCenter;
        bool dialogueOpen, paused, fading, promptVisible, choosingDuel;
        Coroutine tick;

        Text objectiveText, moneyText, hintText, promptText, speakerText, bodyText;
        Image fadeImage;
        GameObject dialoguePanel, duelPanel, pausePanel;
        RawImage speakerImage;
        Button nextButton;
        GameObject walkMarker;

        Episode episode;
        int sceneIndex, episodeNumber;
        static string returnLine;
        static int resumeMachine = -1, resumeEpisode = -1, resumeScene = -1;

        static string Flag(int m, int n) => "series." + m + "." + n;
        int TilePx => map == null ? 48 : map.tileSize;

        public static void ResetVisit(int m) { returnLine = null; }

        public SeriesWorldScreen(GameBootstrapper game, Transform root, int machine)
        {
            this.game = game;
            this.root = root;
            this.machine = machine;

            string[] names = { "Yu-Gi-Oh!", "Yu-Gi-Oh! GX", "Yu-Gi-Oh! 5D's", "Yu-Gi-Oh! ZEXAL",
                "Yu-Gi-Oh! ARC-V", "Yu-Gi-Oh! VRAINS", "Yu-Gi-Oh! SEVENS", "Yu-Gi-Oh! GO RUSH!!" };
            string[] heroes = { "Yugi Muto", "Jaden Yuki", "Yusei Fudo", "Yuma Tsukumo",
                "Yuya Sakaki", "Yusaku Fujiki", "Yuga Ohdo", "Yudias Velgear" };
            string[] presets = { "king", "academy", "mechanic", "menkheru", "performer", "synthetic", "host", "gia" };
            string[] starts = { "yugi_classroom", "gx_campus", "gx_campus", "gx_campus",
                "gx_campus", "gx_campus", "gx_campus", "gx_campus" };
            string[] sprites = { "Yugi", "Jaden", "Jaden", "Jaden", "Jaden", "Jaden", "Jaden", "Jaden" };

            protagonist = heroes[machine - 1];
            deckPreset = presets[machine - 1];
            startMap = starts[machine - 1];
            spriteKey = sprites[machine - 1];

            BuildViewport();
            BuildHud();
            BuildDialogue();
            BuildDuelChoice();
            BuildPause();

            string mapId = SaveData.Current.seriesMap;
            if (machine != SaveData.Current.seriesMachine || string.IsNullOrEmpty(mapId) || RpgMap.Load(mapId) == null)
                mapId = startMap;
            LoadMap(mapId, SaveData.Current.seriesX, SaveData.Current.seriesY);

            if (resumeMachine == machine && resumeEpisode > 0)
            {
                episodeNumber = resumeEpisode;
                LoadEpisode(episodeNumber);
                sceneIndex = Mathf.Clamp(resumeScene, 0, episode == null ? 0 : episode.scenes.Length - 1);
                resumeMachine = -1; resumeEpisode = -1; resumeScene = -1;
            }
            else
            {
                episodeNumber = CurrentEpisode();
                LoadEpisode(episodeNumber);
            }
            if (!string.IsNullOrEmpty(returnLine))
            {
                string text = returnLine;
                returnLine = null;
                BeginDialogue(text);
            }
            else RunScene();
            tick = game.StartCoroutine(Tick());
        }

        int CurrentEpisode()
        {
            int count = Simulation.Length(machine - 1);
            for (int n = 1; n <= count; n++) if (!SaveData.Current.HasFlag(Flag(machine, n))) return n;
            return count;
        }

        void LoadEpisode(int number)
        {
            episodeNumber = number;
            var asset = Resources.Load<TextAsset>("Series/Scripts/" + machine + "_" + number);
            episode = asset == null ? null : JsonConvert(asset.text);
            sceneIndex = 0;
        }

        static Episode JsonConvert(string text)
        {
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Episode>(text);
        }

        // ---------------------------------------------------------------- build

        void BuildViewport()
        {
            viewport = UIFactory.CreatePanel(root, "Viewport", Color.clear).GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero; viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.GetComponent<Image>().raycastTarget = false;
            worldRoot = new GameObject("WorldRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            worldRoot.SetParent(viewport, false);
            worldRoot.anchorMin = Vector2.zero; worldRoot.anchorMax = Vector2.zero;
            worldRoot.pivot = Vector2.zero;
            worldRoot.offsetMin = Vector2.zero; worldRoot.offsetMax = Vector2.zero;
        }

        void BuildHud()
        {
            objectiveText = Label("Objective", "", 26, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleLeft, -690f, 500f, 46f, 520f);
            moneyText = Label("Money", "", 23, new Color(0.55f, 1f, 0.78f), TextAnchor.MiddleRight, 750f, 500f, 42f, 420f);
            hintText = Label("Hint", protagonist + "  /  WASD or arrows move   E talk   Esc menu", 18,
                new Color(0.9f, 0.94f, 1f), TextAnchor.MiddleLeft, -640f, -505f, 32f, 700f);
            promptText = Label("Prompt", "", 23, new Color(1f, 0.92f, 0.62f), TextAnchor.MiddleCenter, 0f, -400f, 42f, 760f);
            fadeImage = UIFactory.CreatePanel(root, "Fade", Color.clear).GetComponent<Image>();
            var fr = fadeImage.rectTransform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
            fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero;
            fadeImage.raycastTarget = false;
            fadeImage.gameObject.SetActive(false);
        }

        void BuildDialogue()
        {
            dialoguePanel = UIFactory.CreatePanel(root, "Dialogue", new Color(0.03f, 0.05f, 0.09f, 0.96f)).gameObject;
            var box = dialoguePanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.05f, 0.03f); box.anchorMax = new Vector2(0.95f, 0.38f);
            box.offsetMin = Vector2.zero; box.offsetMax = Vector2.zero;
            speakerImage = Raw(dialoguePanel.transform, "SpeakerArt", null, new Vector2(150f, 150f), new Vector2(-740f, -20f));
            speakerText = Label("Speaker", "", 25, new Color(0.35f, 0.92f, 1f), TextAnchor.MiddleLeft, -20f, 160f, 34f, 1600f, dialoguePanel.transform);
            bodyText = Label("Body", "", 23, new Color(0.95f, 0.96f, 1f), TextAnchor.UpperLeft, 120f, 40f, 110f, 1360f, dialoguePanel.transform);
            nextButton = MakeButton(dialoguePanel.transform, "Next", "Next  (E)", 260f, 44f, 620f, -160f, AdvanceDialogue);
            dialoguePanel.SetActive(false);
        }

        void BuildDuelChoice()
        {
            duelPanel = UIFactory.CreatePanel(root, "DuelChoice", new Color(0.02f, 0.03f, 0.08f, 0.95f)).gameObject;
            var box = duelPanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.26f, 0.3f); box.anchorMax = new Vector2(0.74f, 0.72f);
            box.offsetMin = Vector2.zero; box.offsetMax = Vector2.zero;
            Label("DuelTitle", "Choose a deck", 34, new Color(1f, 0.84f, 0.4f), TextAnchor.MiddleCenter,
                0f, 120f, 60f, 700f, duelPanel.transform);
            MakeButton(duelPanel.transform, "StoryDeck", "Story deck", 460f, 56f, 0f, 30f, () => StartDuel(true));
            MakeButton(duelPanel.transform, "MyDeck", "My deck", 460f, 56f, 0f, -46f, () => StartDuel(false));
            MakeButton(duelPanel.transform, "Cancel", "Not yet", 300f, 44f, 0f, -124f, () => { duelPanel.SetActive(false); choosingDuel = false; });
            duelPanel.SetActive(false);
        }

        void BuildPause()
        {
            pausePanel = UIFactory.CreatePanel(root, "Pause", new Color(0.01f, 0.02f, 0.05f, 0.94f)).gameObject;
            var box = pausePanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.28f, 0.16f); box.anchorMax = new Vector2(0.72f, 0.9f);
            box.offsetMin = Vector2.zero; box.offsetMax = Vector2.zero;
            Label("PauseTitle", protagonist.ToUpperInvariant() + "  /  MACHINE " + machine, 36,
                new Color(1f, 0.84f, 0.4f), TextAnchor.MiddleCenter, 0f, 260f, 70f, 800f, pausePanel.transform);
            MakeButton(pausePanel.transform, "Resume", "Resume", 460f, 58f, 0f, 170f, () => TogglePause(false));
            MakeButton(pausePanel.transform, "Deck", "Edit my deck   F8", 460f, 58f, 0f, 90f, () => { });
            MakeButton(pausePanel.transform, "Leave", "Leave machine  -  back to Nico", 460f, 58f, 0f, 10f, LeaveMachine);
            MakeButton(pausePanel.transform, "Quit", "Quit game", 460f, 58f, 0f, -70f, game.Quit);
            pausePanel.SetActive(false);
        }

        // ---------------------------------------------------------------- map

        void LoadMap(string id, int spawnX, int spawnY)
        {
            foreach (var c in chars) if (c.image != null) UnityEngine.Object.Destroy(c.image.gameObject);
            chars.Clear();
            if (mapImage != null) UnityEngine.Object.Destroy(mapImage.gameObject);
            if (playerImage != null) UnityEngine.Object.Destroy(playerImage.gameObject);
            if (walkMarker != null) UnityEngine.Object.Destroy(walkMarker);

            map = RpgMap.Load(id) ?? RpgMap.Load(startMap);
            mapImage = CreateRaw(worldRoot, "Map", RpgArt.Render(map),
                new Vector2(map.width * TilePx, map.height * TilePx), Vector2.zero);

            foreach (var spawn in map.npcs)
            {
                var image = CreateRaw(worldRoot, "Npc_" + spawn.id, RpgArt.Character(spawn.sprite),
                    new Vector2(CharacterSize, CharacterSize),
                    new Vector2(spawn.x * TilePx + TilePx * 0.5f, spawn.y * TilePx + TilePx * 0.5f)
                        - new Vector2(CharacterSize * 0.5f, CharacterSize * 0.5f));
                Label("NpcName", spawn.name, 17, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter,
                    0f, 30f, 24f, 170f, image.rectTransform);
                chars.Add(new CharView { id = spawn.id, name = spawn.name, x = spawn.x, y = spawn.y, image = image });
            }

            playerImage = CreateRaw(worldRoot, "Player", RpgArt.Character(spriteKey),
                new Vector2(CharacterSize, CharacterSize), Vector2.zero);
            int px = Mathf.Clamp(spawnX, 0, map.width - 1);
            int py = Mathf.Clamp(spawnY, 0, map.height - 1);
            if (!map.Walkable(px, py)) { px = map.startX; py = map.startY; }
            playerCenter = new Vector2(px * TilePx + TilePx * 0.5f, py * TilePx + TilePx * 0.5f);
            SaveData.Current.seriesMachine = machine;
            SaveData.Current.seriesMap = map.id;
            SaveData.Current.seriesX = px; SaveData.Current.seriesY = py;
            moneyText.text = "Credits  " + SaveData.Current.money;
            PlaceWalkMarker();
        }

        IEnumerator FadeThen(Action mid)
        {
            fading = true;
            fadeImage.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1f) { t += Time.unscaledDeltaTime * 3.5f; fadeImage.color = new Color(0, 0, 0, Mathf.Clamp01(t)); yield return null; }
            mid();
            t = 0f;
            while (t < 1f) { t += Time.unscaledDeltaTime * 3.5f; fadeImage.color = new Color(0, 0, 0, 1f - Mathf.Clamp01(t)); yield return null; }
            fadeImage.gameObject.SetActive(false);
            fading = false;
        }

        void GoToMap(string id, int x, int y) => game.StartCoroutine(FadeThen(() => LoadMap(id, x, y)));

        // ---------------------------------------------------------------- loop

        IEnumerator Tick()
        {
            while (true)
            {
                HandleInput();
                if (!Busy) Move(Time.deltaTime);
                Draw();
                yield return null;
            }
        }

        bool Busy => dialogueOpen || paused || fading || choosingDuel;

        void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (dialogueOpen || choosingDuel) return;
                TogglePause(!paused);
                return;
            }
            if (paused || fading) return;
            if (dialogueOpen)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) AdvanceDialogue();
                return;
            }
            if (choosingDuel) return;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) Interact();
        }

        void Move(float dt)
        {
            float x = 0f, y = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (x == 0f && y == 0f) return;
            if (Mathf.Abs(x) > Mathf.Abs(y)) x = Mathf.Sign(x); else y = Mathf.Sign(y);
            Vector2 next = playerCenter + new Vector2(x, y) * MoveSpeed * TilePx * dt;
            if (!Blocked(next)) playerCenter = next;
        }

        bool Blocked(Vector2 center)
        {
            float half = TilePx * 0.3f;
            for (int i = 0; i < 4; i++)
            {
                float cx = center.x + ((i & 1) == 0 ? -half : half);
                float cy = center.y + ((i & 2) == 0 ? -half : half);
                int tx = Mathf.FloorToInt(cx / TilePx), ty = Mathf.FloorToInt(cy / TilePx);
                if (!map.Walkable(tx, ty)) return true;
                foreach (var c in chars) if (c.x == tx && c.y == ty) return true;
            }
            return false;
        }

        void Draw()
        {
            float mapW = map.width * TilePx, mapH = map.height * TilePx;
            float viewW = viewport.rect.width, viewH = viewport.rect.height;
            float camX = mapW <= viewW ? (mapW - viewW) * 0.5f : Mathf.Clamp(playerCenter.x - viewW * 0.5f, 0f, mapW - viewW);
            float camY = mapH <= viewH ? (mapH - viewH) * 0.5f : Mathf.Clamp(playerCenter.y - viewH * 0.5f, 0f, mapH - viewH);
            worldRoot.anchoredPosition = new Vector2(-camX, -camY);
            playerImage.rectTransform.anchoredPosition = playerCenter - new Vector2(CharacterSize * 0.5f, CharacterSize * 0.5f);

            var c = Nearby();
            bool show = c != null && !Busy;
            if (show != promptVisible) { promptVisible = show; promptText.gameObject.SetActive(show); }
            if (show) promptText.text = "E   Talk to " + c.name;

            if (!Busy)
            {
                var exit = map.ExitAt(Mathf.FloorToInt(playerCenter.x / TilePx), Mathf.FloorToInt(playerCenter.y / TilePx));
                if (exit != null)
                {
                    SaveData.Current.seriesX = exit.spawnX; SaveData.Current.seriesY = exit.spawnY;
                    GoToMap(exit.target, exit.spawnX, exit.spawnY);
                }
                CheckWalkTarget();
            }
        }

        CharView Nearby()
        {
            int px = Mathf.FloorToInt(playerCenter.x / TilePx), py = Mathf.FloorToInt(playerCenter.y / TilePx);
            foreach (var c in chars) if (Mathf.Abs(c.x - px) + Mathf.Abs(c.y - py) == 1) return c;
            return null;
        }

        void Interact()
        {
            var c = Nearby();
            if (c == null) return;
            var scene = CurrentScene();
            if (scene != null && scene.type == "walk" && !string.IsNullOrEmpty(scene.to)
                && c.name.IndexOf(scene.to, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                NextScene();
                return;
            }
            BeginDialogue(c.name + " talks with you about " + (episode == null ? "the duel" : episode.title) + ".");
        }

        // ---------------------------------------------------------------- scenes

        Scene CurrentScene()
        {
            return episode != null && episode.scenes != null && sceneIndex < episode.scenes.Length
                ? episode.scenes[sceneIndex] : null;
        }

        void RunScene()
        {
            var scene = CurrentScene();
            if (scene == null) { CompleteEpisode(); return; }
            switch (scene.type)
            {
                case "talk":
                    BeginDialogue(scene.speaker, scene.text);
                    break;
                case "duel":
                    choosingDuel = true;
                    duelPanel.SetActive(true);
                    objectiveText.text = "Duel " + (scene.opponent ?? "the duelist");
                    break;
                case "walk":
                    objectiveText.text = "Episode " + episodeNumber + "  /  Walk to " + (scene.to ?? "the next scene");
                    PlaceWalkMarker();
                    break;
                default:
                    NextScene();
                    break;
            }
        }

        void PlaceWalkMarker()
        {
            if (walkMarker != null) { UnityEngine.Object.Destroy(walkMarker); walkMarker = null; }
            var scene = CurrentScene();
            if (scene == null || scene.type != "walk" || string.IsNullOrEmpty(scene.to)) return;
            foreach (var c in chars)
            {
                if (c.name.IndexOf(scene.to, StringComparison.OrdinalIgnoreCase) < 0) continue;
                walkMarker = UIFactory.CreatePanel(worldRoot, "WalkMarker", new Color(1f, 0.82f, 0.3f, 0.85f));
                var r = walkMarker.GetComponent<RectTransform>();
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0f);
                r.sizeDelta = new Vector2(28f, 18f);
                r.anchoredPosition = new Vector2(c.x * TilePx + TilePx * 0.5f, c.y * TilePx + TilePx);
                break;
            }
        }

        void CheckWalkTarget()
        {
            var scene = CurrentScene();
            if (scene == null || scene.type != "walk" || string.IsNullOrEmpty(scene.to)) return;
            int px = Mathf.FloorToInt(playerCenter.x / TilePx), py = Mathf.FloorToInt(playerCenter.y / TilePx);
            foreach (var c in chars)
                if (c.name.IndexOf(scene.to, StringComparison.OrdinalIgnoreCase) >= 0
                    && Mathf.Abs(c.x - px) + Mathf.Abs(c.y - py) <= 1) { NextScene(); return; }
        }

        void NextScene()
        {
            sceneIndex++;
            if (sceneIndex >= (episode == null ? 0 : episode.scenes.Length)) { CompleteEpisode(); return; }
            RunScene();
        }

        void CompleteEpisode()
        {
            SaveData.Current.SetFlag(Flag(machine, episodeNumber));
            SaveData.Current.Save();
            returnLine = "Episode " + episodeNumber + " complete. " + (episode == null ? "" : episode.title)
                + ". The machine is loading the next memory.";
            BeginDialogue(protagonist, returnLine);
            returnLine = null;
            episodeNumber = CurrentEpisode();
            LoadEpisode(episodeNumber);
        }

        void BeginDialogue(string text) => BeginDialogue(protagonist, text);

        void BeginDialogue(string speaker, string text)
        {
            dialogueOpen = true;
            dialoguePanel.SetActive(true);
            promptVisible = false;
            promptText.gameObject.SetActive(false);
            speakerText.text = speaker ?? "";
            bodyText.text = text ?? "";
            speakerImage.texture = RpgArt.Character(SpeakerSprite(speaker));
            nextButton.gameObject.SetActive(true);
        }

        static string SpeakerSprite(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return "Yugi";
            if (speaker.IndexOf("Jaden", StringComparison.OrdinalIgnoreCase) >= 0) return "Jaden";
            if (speaker.IndexOf("Alexis", StringComparison.OrdinalIgnoreCase) >= 0) return "Alexis";
            if (speaker.IndexOf("Chazz", StringComparison.OrdinalIgnoreCase) >= 0) return "Chazz";
            if (speaker.IndexOf("Zane", StringComparison.OrdinalIgnoreCase) >= 0) return "Zane";
            if (speaker.IndexOf("Bastion", StringComparison.OrdinalIgnoreCase) >= 0) return "Bastion";
            if (speaker.IndexOf("Syrus", StringComparison.OrdinalIgnoreCase) >= 0) return "Syrus";
            return "Jaden";
        }

        void AdvanceDialogue()
        {
            if (!dialogueOpen) return;
            dialogueOpen = false;
            dialoguePanel.SetActive(false);
            RunScene();
        }

        void StartDuel(bool story)
        {
            choosingDuel = false;
            duelPanel.SetActive(false);
            var scene = CurrentScene();
            var text = Resources.Load<TextAsset>("Crown/Rivals").text;
            var rivals = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, SacredOpponent>>(text);
            SacredOpponent template;
            if (!rivals.TryGetValue(deckPreset, out template)) template = rivals["academy"];
            var opponent = new SacredOpponent {
                id = "series_" + machine + "_" + episodeNumber + "_" + sceneIndex,
                displayName = scene != null && !string.IsNullOrEmpty(scene.opponent) ? scene.opponent : "Duelist",
                mainDeck = template.mainDeck, extraDeck = template.extraDeck
            };
            SacredOpponent loan = story ? template : null;
            game.StartCampaignDuel(opponent, won => {
                if (won) NextScene();
                else
                {
                    returnLine = "The memory rewinds. Your cards are safe. Try the duel again.";
                    BeginDialogue(protagonist, returnLine);
                    returnLine = null;
                }
                resumeMachine = machine;
                resumeEpisode = CurrentEpisode();
                resumeScene = sceneIndex;
                game.ShowSeriesWorld(machine);
            }, spriteKey, false, loan, spriteKey);
        }

        void TogglePause(bool on) { paused = on; pausePanel.SetActive(on); }

        void LeaveMachine()
        {
            TogglePause(false);
            SaveData.Current.Save();
            game.ShowDuelWorld();
        }

        // ---------------------------------------------------------------- widgets

        Text Label(string name, string text, int size, Color color, TextAnchor align,
            float x, float y, float h, float w, Transform parent = null)
        {
            return UIFactory.CreateLabel(parent ?? root, name, text, size, color, align,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x - w * 0.5f, y - h * 0.5f), new Vector2(x + w * 0.5f, y + h * 0.5f));
        }

        Button MakeButton(Transform parent, string name, string label, float w, float h, float x, float y, Action click)
            => UIFactory.CreateButton(parent, name, label, new Vector2(w, h), new Vector2(x, y), click);

        static RawImage Raw(Transform parent, string name, Texture2D texture, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size; rect.anchoredPosition = pos;
            var raw = go.GetComponent<RawImage>();
            raw.texture = texture; raw.raycastTarget = false;
            return raw;
        }

        static RawImage CreateRaw(Transform parent, string name, Texture2D texture, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.zero; rect.pivot = Vector2.zero;
            rect.sizeDelta = size; rect.anchoredPosition = position;
            var raw = go.GetComponent<RawImage>();
            raw.texture = texture; raw.color = Color.white; raw.raycastTarget = false;
            return raw;
        }

        public void Shutdown()
        {
            if (tick != null) game.StopCoroutine(tick);
            SaveData.Current.seriesX = Mathf.FloorToInt(playerCenter.x / TilePx);
            SaveData.Current.seriesY = Mathf.FloorToInt(playerCenter.y / TilePx);
        }
    }
}
