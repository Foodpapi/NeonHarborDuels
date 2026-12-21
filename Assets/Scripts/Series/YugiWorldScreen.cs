using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NeonHarbor.Crown;
using NeonHarbor.Overworld;
using NeonHarbor.Sacred;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Series
{
    /// <summary>
    /// Duel World machine 1. Interacting with the machine does not open a menu - it puts you
    /// inside Yugi Muto's life. You walk around Domino City as Yugi and episode one happens
    /// through the characters you meet: Joey's challenge, Kaiba overhearing about the shop,
    /// then the walk to Grandpa's card shop after school.
    /// </summary>
    public sealed class YugiWorldScreen : IGameScreen
    {
        int TilePx => map == null ? 48 : map.tileSize;
        const float MoveSpeed = 5.5f;
        const float CharacterSize = 64f;

        sealed class Line
        {
            public string speaker;
            public string text;
            public string[] options = new string[0];
            public Action<int> choose;
            public Action show;
        }

        sealed class CharView
        {
            public string id;
            public string name;
            public int x, y;
            public RawImage image;
        }

        readonly GameBootstrapper game;
        readonly Transform root;

        RpgMap map;
        Texture2D mapTexture;
        RectTransform viewport, worldRoot;
        RawImage mapImage, playerImage;
        readonly List<CharView> chars = new List<CharView>();
        Texture2D yugiTexture;

        Vector2 playerCenter;
        Vector2 facing = Vector2.down;
        bool dialogueOpen, paused, fading, promptVisible;
        Coroutine tick;

        Text objectiveText, moneyText, hintText, promptText;
        Image fadeImage;
        GameObject dialoguePanel;
        RawImage speakerImage;
        Text speakerText, bodyText;
        readonly List<Button> choiceButtons = new List<Button>();
        Button nextButton;
        GameObject pausePanel;

        readonly List<Line> script = new List<Line>();
        int lineIndex;

        public static string MapId { get => SaveData.Current.machineMap; set => SaveData.Current.machineMap = value; }
        public static int X { get => SaveData.Current.machineX; set => SaveData.Current.machineX = value; }
        public static int Y { get => SaveData.Current.machineY; set => SaveData.Current.machineY = value; }
        public static string ReturnLine;

        public static void ResetVisit()
        {
            ReturnLine = null;
        }

        static string Flag(string id) => "yugi." + id;

        public YugiWorldScreen(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;

            BuildViewport();
            BuildHud();
            BuildDialogue();
            BuildPause();
            if (MapId != "yugi_street" && MapId != "yugi_shop" && MapId != "yugi_classroom")
                LoadMap("yugi_classroom", 20, 19);
            else LoadMap(MapId, X, Y);

            if (!string.IsNullOrEmpty(ReturnLine))
            {
                string text = ReturnLine;
                ReturnLine = null;
                BeginDialogue(new[] { new Line { speaker = "Yugi Muto", text = text } });
            }
            tick = game.StartCoroutine(Tick());
        }

        // ---------------------------------------------------------------- build

        void BuildViewport()
        {
            viewport = UIFactory.CreatePanel(root, "Viewport", Color.clear).GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.GetComponent<Image>().raycastTarget = false;

            worldRoot = new GameObject("WorldRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            worldRoot.SetParent(viewport, false);
            worldRoot.anchorMin = Vector2.zero;
            worldRoot.anchorMax = Vector2.zero;
            worldRoot.pivot = Vector2.zero;
            worldRoot.offsetMin = Vector2.zero;
            worldRoot.offsetMax = Vector2.zero;
        }

        void BuildHud()
        {
            objectiveText = Label("Objective", "", 28, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleLeft, -690f, 500f, 48f, 500f);
            moneyText = Label("Money", "", 24, new Color(0.55f, 1f, 0.78f), TextAnchor.MiddleRight, 750f, 500f, 44f, 420f);
            hintText = Label("Hint", "You are Yugi Muto  /  WASD or arrows move   E talk   Esc menu", 19,
                new Color(0.9f, 0.94f, 1f), TextAnchor.MiddleLeft, -640f, -505f, 34f, 700f);
            promptText = Label("Prompt", "", 24, new Color(1f, 0.92f, 0.62f), TextAnchor.MiddleCenter, 0f, -400f, 44f, 760f);

            fadeImage = UIFactory.CreatePanel(root, "Fade", Color.clear).GetComponent<Image>();
            var fr = fadeImage.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = Vector2.zero;
            fadeImage.raycastTarget = false;
            fadeImage.gameObject.SetActive(false);
        }

        void BuildDialogue()
        {
            dialoguePanel = UIFactory.CreatePanel(root, "Dialogue", new Color(0.03f, 0.05f, 0.09f, 0.96f)).gameObject;
            var box = dialoguePanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.05f, 0.03f);
            box.anchorMax = new Vector2(0.95f, 0.38f);
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;

            speakerImage = Raw(dialoguePanel.transform, "SpeakerArt", null, new Vector2(150f, 150f), new Vector2(-740f, -20f));
            speakerText = Label("Speaker", "", 26, new Color(0.35f, 0.92f, 1f), TextAnchor.MiddleLeft, -20f, 160f, 34f, 1600f, dialoguePanel.transform);
            bodyText = Label("Body", "", 24, new Color(0.95f, 0.96f, 1f), TextAnchor.UpperLeft, 120f, 40f, 110f, 1360f, dialoguePanel.transform);

            for (int i = 0; i < 3; i++)
            {
                int index = i;
                choiceButtons.Add(MakeButton(dialoguePanel.transform, "Choice" + i, "", 1360f, 38f, 120f, -30f - i * 44f, () => Choose(index)));
            }
            nextButton = MakeButton(dialoguePanel.transform, "Next", "Next  (E)", 260f, 44f, 620f, -160f, Advance);
            dialoguePanel.SetActive(false);
        }

        void BuildPause()
        {
            pausePanel = UIFactory.CreatePanel(root, "Pause", new Color(0.01f, 0.02f, 0.05f, 0.94f)).gameObject;
            var box = pausePanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.28f, 0.16f);
            box.anchorMax = new Vector2(0.72f, 0.9f);
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;

            Label("PauseTitle", "YUGI MUTO", 42, new Color(1f, 0.84f, 0.4f), TextAnchor.MiddleCenter,
                0f, 280f, 76f, 800f, pausePanel.transform);
            MakeButton(pausePanel.transform, "Resume", "Resume", 460f, 58f, 0f, 180f, () => TogglePause(false));
            MakeButton(pausePanel.transform, "Deck", "Edit my deck   F8", 460f, 58f, 0f, 100f, () => { });
            MakeButton(pausePanel.transform, "Leave", "Leave machine", 460f, 58f, 0f, 20f, LeaveMachine);
            MakeButton(pausePanel.transform, "Quit", "Quit game", 460f, 58f, 0f, -60f, game.Quit);
            pausePanel.SetActive(false);
        }

        // ---------------------------------------------------------------- map


        void LoadMap(string id, int spawnX, int spawnY)
        {
            foreach (var c in chars) if (c.image != null) UnityEngine.Object.Destroy(c.image.gameObject);
            chars.Clear();
            if (mapImage != null) UnityEngine.Object.Destroy(mapImage.gameObject);
            if (playerImage != null) UnityEngine.Object.Destroy(playerImage.gameObject);

            map = RpgMap.Load(id) ?? RpgMap.Load("yugi_classroom");
            if (mapTexture != null) UnityEngine.Object.Destroy(mapTexture);
            mapTexture = RpgArt.Render(map);
            mapImage = CreateRaw(worldRoot, "Map", mapTexture,
                new Vector2(map.width * TilePx, map.height * TilePx), Vector2.zero);

            foreach (var spawn in map.npcs)
            {
                Texture2D tex = RpgArt.Character(spawn.sprite);
                var image = CreateRaw(worldRoot, "Npc_" + spawn.id, tex,
                    new Vector2(CharacterSize, CharacterSize),
                    new Vector2(spawn.x * TilePx + TilePx * 0.5f, spawn.y * TilePx + TilePx * 0.5f)
                        - new Vector2(CharacterSize * 0.5f, TilePx * 0.5f));
                Label("NpcName", spawn.name, 17, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter,
                    0f, 44f, 24f, 170f, image.rectTransform);
                chars.Add(new CharView { id = spawn.id, name = spawn.name, x = spawn.x, y = spawn.y, image = image });
            }

            facing = Vector2.down;
            yugiTexture = RpgArt.Character("Yugi");
            playerImage = CreateRaw(worldRoot, "Yugi", yugiTexture, new Vector2(CharacterSize, CharacterSize), Vector2.zero);

            int px = Mathf.Clamp(spawnX, 0, map.width - 1);
            int py = Mathf.Clamp(spawnY, 0, map.height - 1);
            if (!map.Walkable(px, py)) { px = map.startX; py = map.startY; }
            playerCenter = new Vector2(px * TilePx + TilePx * 0.5f, py * TilePx + TilePx * 0.5f);
            MapId = map.id; X = px; Y = py;
            RefreshObjective();
            moneyText.text = SaveData.Current.simPoints + " DP";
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

        void GoToMap(string id, int x, int y)
        {
            game.StartCoroutine(FadeThen(() => LoadMap(id, x, y)));
        }

        // ---------------------------------------------------------------- loop

        IEnumerator Tick()
        {
            while (true)
            {
                if (!root.gameObject.activeInHierarchy) { yield return null; continue; }
                HandleInput();
                if (!Busy) Move(Time.deltaTime);
                Draw();
                yield return null;
            }
        }

        bool Busy => dialogueOpen || paused || fading;

        void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (dialogueOpen) return;
                TogglePause(!paused);
                return;
            }
            if (paused || fading) return;
            if (dialogueOpen)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Alpha3))
                    Choose(Input.GetKeyDown(KeyCode.Alpha1) ? 0 : Input.GetKeyDown(KeyCode.Alpha2) ? 1 : 2);
                else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) Advance();
                return;
            }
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
            if (Mathf.Abs(x) > Mathf.Abs(y)) x = Mathf.Sign(x);
            else y = Mathf.Sign(y);
            var heading = new Vector2(x, y);
            if (heading != facing)
            {
                facing = heading;
                playerImage.texture = RpgArt.Character("Yugi", x > 0 ? 1 : x < 0 ? 2 : y > 0 ? 3 : 0);
            }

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
                int tx = Mathf.FloorToInt(cx / TilePx);
                int ty = Mathf.FloorToInt(cy / TilePx);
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
            playerImage.rectTransform.anchoredPosition = playerCenter - new Vector2(CharacterSize * 0.5f, TilePx * 0.5f);

            var c = Nearby();
            bool show = c != null && !Busy;
            if (show != promptVisible) { promptVisible = show; promptText.gameObject.SetActive(show); }
            if (show) promptText.text = "E   Talk to " + c.name;

            if (!Busy)
            {
                var exit = map.ExitAt(Mathf.FloorToInt(playerCenter.x / TilePx), Mathf.FloorToInt(playerCenter.y / TilePx));
                if (exit != null)
                {
                    X = exit.spawnX; Y = exit.spawnY;
                    GoToMap(exit.target, exit.spawnX, exit.spawnY);
                }
            }
        }

        CharView Nearby()
        {
            int px = Mathf.FloorToInt(playerCenter.x / TilePx);
            int py = Mathf.FloorToInt(playerCenter.y / TilePx);
            foreach (var c in chars)
                if (Mathf.Abs(c.x - px) + Mathf.Abs(c.y - py) == 1) return c;
            return null;
        }

        // ---------------------------------------------------------------- episode one

        void Interact()
        {
            var c = Nearby();
            if (c == null) return;
            switch (c.id)
            {
                case "joey": TalkJoey(); break;
                case "kaiba": TalkKaiba(); break;
                case "tea": TalkTea(); break;
                case "grandpa": TalkGrandpa(); break;
            }
        }

        void RefreshObjective()
        {
            var s = SaveData.Current;
            string goal;
            if (!s.HasFlag(Flag("joey"))) goal = "Episode 1  /  Talk to Joey in class";
            else if (!s.HasFlag(Flag("kaiba"))) goal = "Episode 1  /  Speak to Kaiba";
            else if (map.id != "yugi_shop") goal = "After school  /  Walk east to Grandpa's card shop";
            else if (!s.HasFlag(Flag("grandpa"))) goal = "Episode 1  /  Meet Kaiba at the shop";
            else goal = "Episode 1 complete  /  Talk to Grandpa to continue";
            objectiveText.text = goal;
        }

        void TalkJoey()
        {
            bool won = SaveData.Current.HasFlag(Flag("joey"));
            var line = new Line {
                speaker = "Joey Wheeler",
                text = won ? "My calculator says I won. Hang on. That's the time."
                           : "I brought forty cards, two pencils and a calculator. If I lose again, I'm challenging you to long division.",
                options = won ? new[] { "Rematch", "Walk away" }
                              : new[] { "Duel with Yugi's deck", "Duel with my own deck", "Not now" }
            };
            line.choose = i => {
                if (i == 2 || (won && i == 1)) { CloseDialogue(); return; }
                StartDuel("joey", i == 0);
            };
            BeginDialogue(new[] { line });
        }

        void TalkKaiba()
        {
            bool heard = SaveData.Current.HasFlag(Flag("joey"));
            var line = new Line {
                speaker = "Seto Kaiba",
                text = heard
                    ? "Your grandfather has a shop? Finally. A small business I can acquire between algebra and dinner."
                    : "I'm trying to read. Could you two settle this quietly? Perhaps with a game that requires no shouting.",
                options = heard ? new[] { "Head to the shop after school", "Stay in class" } : new[] { "Leave" }
            };
            line.show = () => {
                if (!SaveData.Current.HasFlag(Flag("joey"))) return;
                SaveData.Current.SetFlag(Flag("kaiba"));
                SaveData.Current.Save();
                RefreshObjective();
            };
            line.choose = i => CloseDialogue();
            BeginDialogue(new[] { line });
        }

        void TalkTea()
        {
            BeginDialogue(new[] { new Line {
                speaker = "Tea Gardner",
                text = "The school banned gambling. Joey explained that gambling implies some chance of winning. They let him keep the cards.",
                options = new[] { "I will", "Maybe later" },
                choose = i => CloseDialogue()
            } });
        }

        void TalkGrandpa()
        {
            bool kaiba = SaveData.Current.HasFlag(Flag("kaiba"));
            if (!kaiba)
            {
                BeginDialogue(new[] { new Line {
                    speaker = "Solomon Moto",
                    text = "Home already, Yugi? Tell me about your day. There's always a duel waiting in this shop.",
                    options = new[] { "Leave" }, choose = i => CloseDialogue()
                } });
                return;
            }
            bool played = SaveData.Current.HasFlag(Flag("shopChallenge"));
            if (SaveData.Current.HasFlag(Flag("grandpa")))
            {
                game.ShowSeriesWorld(1);
                return;
            }
            BeginDialogue(new[] {
                new Line { speaker = "Solomon Moto", text = played
                    ? "He tore the card, Yugi. I kept the envelope it came in. My friend wrote my name on it. That's the part I can't replace."
                    : "He offered me a briefcase full of cards. I offered him a receipt for the briefcase. We're still negotiating." },
                new Line { speaker = "Seto Kaiba", text = played
                    ? "If you want to file a complaint, my legal department is on the thirty-second floor. I'm right here."
                    : "There's only room for three copies in a deck. That fourth one was keeping me awake." },
                new Line { speaker = played ? "Yugi Muto" : "Solomon Moto",
                    text = played ? "Keep the pieces, Grandpa. I'll make him pick them up." : "Watch closely. I haven't had a rude customer this interesting in years.",
                    options = new[] { played ? "Yugi's deck" : "Grandpa's deck", "My deck", "Later" },
                    choose = i => { if (i == 2) CloseDialogue(); else StartDuel(played ? "grandpa" : "shopChallenge", i == 0); }
                }
            });
        }

        void StartDuel(string who, bool story)
        {
            CloseDialogue();
            X = Mathf.FloorToInt(playerCenter.x / TilePx);
            Y = Mathf.FloorToInt(playerCenter.y / TilePx);

            var text = Resources.Load<TextAsset>("Crown/Rivals").text;
            var rivals = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, SacredOpponent>>(text);
            var template = rivals[who == "joey" ? "academy" : "king"];
            var opponent = new SacredOpponent {
                id = "yugi_" + who,
                displayName = who == "joey" ? "Joey Wheeler" : "Seto Kaiba",
                mainDeck = template.mainDeck,
                extraDeck = template.extraDeck
            };
            SacredOpponent loan = story ? rivals[who == "joey" ? "king" : "menkheru"] : null;

            game.StartCampaignDuel(opponent, won => {
                if (won || who == "shopChallenge")
                {
                    var save = SaveData.Current;
                    int earned = !won ? 0 : save.HasFlag(Flag(who)) ? 25 : 100;
                    save.simPoints += earned;
                    save.SetFlag(Flag(who));
                    if (who == "grandpa") save.SetFlag(NeonHarbor.Crown.Simulation.Key(0, 0));
                    SaveData.Current.Save();
                    ReturnLine = who == "shopChallenge" ? "Kaiba tears the fourth card in half. Grandpa doesn't look at the card. He's looking at the envelope. Talk to him." :
                        "+" + earned + " DP   " + (who == "grandpa"
                        ? "Kaiba picks up both pieces. He leaves without asking for a receipt. Talk to Grandpa to continue."
                        : "You won. Kaiba is still in the classroom - go back and speak to him.");
                }
                else ReturnLine = "Your cards are safe. Try the duel again.";
                game.ShowYugiWorld();
            }, "puzzle", false, loan, "puzzle");
        }

        // ---------------------------------------------------------------- dialogue ui

        void BeginDialogue(IEnumerable<Line> lines)
        {
            script.Clear();
            script.AddRange(lines);
            lineIndex = 0;
            dialogueOpen = true;
            dialoguePanel.SetActive(true);
            promptVisible = false;
            promptText.gameObject.SetActive(false);
            ShowLine();
        }

        void ShowLine()
        {
            if (lineIndex >= script.Count) { CloseDialogue(); return; }
            var line = script[lineIndex];
            if (line.show != null) line.show();
            speakerText.text = line.speaker ?? "";
            bodyText.text = line.text ?? "";
            speakerImage.texture = RpgArt.Character(SpeakerKey(line.speaker));
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                bool on = i < line.options.Length;
                choiceButtons[i].gameObject.SetActive(on);
                if (on) SetText(choiceButtons[i], (i + 1) + ". " + line.options[i]);
            }
            nextButton.gameObject.SetActive(line.options.Length == 0);
        }

        static string SpeakerKey(string speaker)
        {
            if (speaker == null) return "Yugi";
            if (speaker.IndexOf("Joey", StringComparison.OrdinalIgnoreCase) >= 0) return "Joey";
            if (speaker.IndexOf("Kaiba", StringComparison.OrdinalIgnoreCase) >= 0) return "Kaiba";
            if (speaker.IndexOf("Tea", StringComparison.OrdinalIgnoreCase) >= 0) return "Tea";
            if (speaker.IndexOf("Solomon Moto", StringComparison.OrdinalIgnoreCase) >= 0) return "Grandpa";
            return "Yugi";
        }

        void Advance()
        {
            if (!dialogueOpen) return;
            lineIndex++;
            ShowLine();
        }

        void Choose(int i)
        {
            if (!dialogueOpen || i >= script[lineIndex].options.Length) return;
            var pick = script[lineIndex].choose;
            lineIndex++;
            if (pick != null) pick(i);
            else ShowLine();
        }

        void CloseDialogue()
        {
            dialogueOpen = false;
            script.Clear();
            dialoguePanel.SetActive(false);
            RefreshObjective();
        }

        // ---------------------------------------------------------------- pause

        void TogglePause(bool on)
        {
            paused = on;
            pausePanel.SetActive(on);
        }

        void LeaveMachine()
        {
            TogglePause(false);
            X = Mathf.FloorToInt(playerCenter.x / TilePx);
            Y = Mathf.FloorToInt(playerCenter.y / TilePx);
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
        {
            return UIFactory.CreateButton(parent, name, label, new Vector2(w, h), new Vector2(x, y), click);
        }

        static void SetText(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        static RawImage Raw(Transform parent, string name, Texture2D texture, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
            var raw = go.GetComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            return raw;
        }

        static RawImage CreateRaw(Transform parent, string name, Texture2D texture, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var raw = go.GetComponent<RawImage>();
            raw.texture = texture;
            raw.color = Color.white;
            raw.raycastTarget = false;
            return raw;
        }

        public void Shutdown()
        {
            if (tick != null) game.StopCoroutine(tick);
            if (mapTexture != null) UnityEngine.Object.Destroy(mapTexture);
            X = Mathf.FloorToInt(playerCenter.x / TilePx);
            Y = Mathf.FloorToInt(playerCenter.y / TilePx);
        }
    }
}
