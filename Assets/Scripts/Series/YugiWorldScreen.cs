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
            public string beat, type, deck, opponent, rivalPreset, cue;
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
        readonly Line[] episode = Newtonsoft.Json.Linq.JObject.Parse(
            Resources.Load<TextAsset>("Series/Scripts/1_1").text)["scenes"].ToObject<Line[]>();
        Action onFinish;
        RawImage dragon, visitor, leftHalf, rightHalf;
        bool Has(string key) => SaveData.Current.HasFlag(Flag(key));
        void Mark(string key)
        {
            SaveData.Current.SetFlag(Flag(key));
            SaveData.Current.Save();
        }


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
            SaveData.Current.seriesMachine=1;
            this.root = root;

            BuildViewport();
            BuildHud();
            BuildDialogue();
            BuildPause();
            if (Has("duelWon")) Judgment();
            else if (Has("called"))
            {
                LoadMap("yugi_kaibacorp",X,Y);
                if (ReturnLine != null) Say("Yugi Muto",ReturnLine);
                else if (!Has("deckReceived")) Play("arrival");
            }
            else if (Has("shopVisit")) Night();
            else
            {
                if (MapId != "yugi_street" && MapId != "yugi_shop" && MapId != "yugi_classroom")
                    LoadMap("yugi_classroom",10,11);
                else LoadMap(MapId,X,Y);
                if (Has("joey") && !Has("kaiba")) Overheard();
                else if (ReturnLine != null) Say("Yugi Muto",ReturnLine);
            }
            ReturnLine = null;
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

            dragon = Raw(dialoguePanel.transform,"BlueEyes",Resources.Load<Texture2D>("Series/Art/ShopDragon"),
                new Vector2(330,481),new Vector2(0,493));
            dragon.gameObject.SetActive(false);
            leftHalf = CardHalf(-1);
            rightHalf = CardHalf(1);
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

        RawImage CardHalf(int side)
        {
            var half = Raw(dialoguePanel.transform,side < 0 ? "LeftHalf" : "RightHalf",dragon.texture,
                new Vector2(165,481),new Vector2(side*127,493+side*18));
            half.uvRect = new Rect(side < 0 ? 0 : .5f,0,.5f,1);
            half.rectTransform.localRotation = Quaternion.Euler(0,0,side*9);
            half.gameObject.SetActive(false);
            return half;
        }

        MemoryDuelMenu memories;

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
            memories = new MemoryDuelMenu(game,root,1);
            MakeButton(pausePanel.transform, "Memories", "Memory Duels", 460f, 58f, 0f, 100f, memories.Open);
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

            if (map.id == "yugi_shop" || map.id == "yugi_street")
            {
                var group = new List<RpgNpc>(map.npcs);
                group.Add(new RpgNpc { id="joey", name="Joey Wheeler", sprite="Joey", x=7, y=7 });
                group.Add(new RpgNpc { id="tea", name="Tea Gardner", sprite="Tea", x=13, y=7 });
                map.npcs = group.ToArray();
            }
            foreach (var spawn in map.npcs)
            {
                Texture2D tex = RpgArt.Character(spawn.sprite);
                var image = CreateRaw(worldRoot, "Npc_" + spawn.id, tex,
                    new Vector2(CharacterSize, CharacterSize),
                    new Vector2(spawn.x * TilePx + TilePx * 0.5f, spawn.y * TilePx + TilePx * 0.5f)
                        - new Vector2(CharacterSize * 0.5f, TilePx * 0.5f));
                if (id == "yugi_kaibacorp" && spawn.id == "grandpa")
                    image.rectTransform.localRotation = Quaternion.Euler(0,0,90);
                else Label("NpcName", spawn.name, 17, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter,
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

        Coroutine transition;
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
            transition=game.StartCoroutine(FadeThen(() => LoadMap(id, x, y)));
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
            if (fading) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (dialogueOpen) return;
                if (memories.Close()) return;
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
                    if (map.id == "yugi_classroom" && !Has("kaiba"))
                    {
                        playerCenter.x = (exit.x - .5f)*TilePx;
                        Say("Joey Wheeler","Hey! You promised me a duel before we leave.");
                        return;
                    }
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
            if (Has("called"))
            {
                if (c.id == "kaiba" && !Has("deckReceived"))
                {
                    Say("Seto Kaiba","Your grandfather is over there.");
                    return;
                }
                if (c.id == "grandpa" || c.id == "kaiba")
                {
                    if (Has("deckReceived")) Offer("rescue");
                    else Play("rescue", () => { Mark("deckReceived"); Offer("rescue"); });
                }
                else Say(c.name,"Over here, Yugi! Your grandpa needs you!");
                return;
            }

            if (c.id == "joey" && !Has("joey")) Play("class", () => Offer("class"));
            else if (c.id == "grandpa" && Has("kaiba")) Play("shop", () => {
                Mark("shopVisit");
                Transition(Night);
            });
            else if (c.id == "kaiba") Say(c.name,Has("kaiba") ? "I heard you the first time." : "Some of us are trying to study.");
            else if (c.id == "tea") Say(c.name,Has("joey") ? "Tristan's right behind us." : "Joey's been practicing since breakfast.");
            else Say(c.name,"Come on, let's see that rare card!");
        }

        void RefreshObjective()
        {
            objectiveText.text = Has("duelWon") ? "Episode 1  /  After the duel" :
                Has("called") ? (Has("deckReceived") ? "Challenge Kaiba" : "Get to Grandpa") :
                Has("shopVisit") ? "Later that night" :
                !Has("joey") ? "Episode 1  /  Duel Joey" :
                map.id == "yugi_shop" ? "Talk to Grandpa" : "Walk east to the card shop";
        }

        void Say(string speaker,string text) =>
            BeginDialogue(new[] { new Line {speaker=speaker,text=text} });

        void Play(string beat,Action done=null)
        {
            BeginDialogue(Array.FindAll(episode,l=>l.type=="talk" && l.beat==beat),done);
        }

        void Transition(Action change)
        {
            transition=game.StartCoroutine(FadeThen(change));
        }

        void Overheard()
        {
            Play("overheard", () => { Mark("kaiba"); RefreshObjective(); });
        }

        void Night()
        {
            LoadMap("yugi_shop",10,7);
            mapImage.color = new Color(.38f,.46f,.72f);
            foreach (var c in chars) c.image.gameObject.SetActive(false);
            Play("night", () => Transition(() => {
                LoadMap("yugi_kaibacorp",10,2);
                Mark("called");
                Play("arrival");
            }));
        }

        void Judgment()
        {
            LoadMap("yugi_kaibacorp",X,Y);
            Play("judgment", () => Transition(() => {
                LoadMap("yugi_hospital",10,5);
                Play("hospital", () => {
                    var save = SaveData.Current;
                    save.SetFlag(Flag("grandpa"));
                    save.SetFlag(Simulation.Key(0,0));
                    save.Save();
                    game.ShowSeriesWorld(1);
                });
            }));
        }

        void Offer(string beat)
        {
            var match = Array.Find(episode,l=>l.type=="duel" && l.beat==beat);
            bool final = beat=="rescue";
            BeginDialogue(new[] { new Line {
                speaker="Yugi Muto",
                text=final ? "I'll take you on, Kaiba. This one's for Grandpa." : "Okay, Joey. Shuffle up!",
                options = new[] { final ? "Solomon's deck" : "Yugi's deck", "My deck", "Prepare first" },
                choose = i => { CloseDialogue(); if (i<2) StartDuel(match,i==0); }
            } });
        }

        void StartDuel(Line match,bool story)
        {
            X = Mathf.FloorToInt(playerCenter.x / TilePx);
            Y = Mathf.FloorToInt(playerCenter.y / TilePx);
            SaveData.Current.Save();
            var rivals = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string,SacredOpponent>>(
                Resources.Load<TextAsset>("Crown/Rivals").text);
            var template = rivals[match.rivalPreset];
            bool final = match.beat=="rescue";
            var opponent = new SacredOpponent {
                id = final ? "yugi_kaiba" : "yugi_joey", displayName=match.opponent,
                mainDeck=template.mainDeck, extraDeck=template.extraDeck
            };
            game.StartCampaignDuel(opponent,won => {
                if (won)
                {
                    string key = final ? "duelWon" : "joey";
                    if (!Has(key)) SaveData.Current.simPoints += 100;
                    Mark(key);
                }
                else ReturnLine = final ? "Grandpa's counting on me. I have to try again." : "One more round, Joey?";
                game.ShowYugiWorld();
            },final ? "Kaiba" : "Joey",false,story ? rivals[match.deck] : null,"Yugi");
        }

        // ---------------------------------------------------------------- dialogue ui

        void BeginDialogue(IEnumerable<Line> lines, Action done=null)
        {
            onFinish = done;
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
            dragon.gameObject.SetActive(line.cue=="card");
            leftHalf.gameObject.SetActive(line.cue=="tear");
            rightHalf.gameObject.SetActive(line.cue=="tear");
            if (line.cue=="enter" || line.cue=="exit")
            {
                bool entering = line.cue=="enter";
                if (entering)
                    visitor = CreateRaw(worldRoot,"Kaiba",RpgArt.Character("Kaiba"),new Vector2(64,64),
                        new Vector2(15*TilePx,6*TilePx));
                else if (visitor != null) visitor.gameObject.SetActive(false);
            }
            if (line.cue=="puzzle") mapImage.color = new Color(1,.68f,.25f);
            if (line.cue=="release") mapImage.color = Color.white;
            speakerText.text = line.speaker ?? "";
            bodyText.text = line.text ?? "";
            string portrait = SpeakerKey(line.speaker);
            speakerImage.gameObject.SetActive(portrait != null);
            if (portrait != null) speakerImage.texture = RpgArt.Character(portrait);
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
            return speaker == "Yugi Muto" ? "Yugi" : null;
        }

        void Advance()
        {
            if (!dialogueOpen || script[lineIndex].options.Length != 0) return;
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
            var done = onFinish;
            onFinish = null;
            done?.Invoke();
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

        static RawImage Raw(Transform parent, string name, Texture texture, Vector2 size, Vector2 pos)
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
            if(transition!=null) game.StopCoroutine(transition);
            memories.Shutdown();
            if (tick != null) game.StopCoroutine(tick);
            if (mapTexture != null) UnityEngine.Object.Destroy(mapTexture);
            X = Mathf.FloorToInt(playerCenter.x / TilePx);
            Y = Mathf.FloorToInt(playerCenter.y / TilePx);
        }
    }
}
