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
            public string type, speaker, text, opponent, deck, label, to, rivalPreset, map, memoryId;
            public bool advanceOnLoss = false, shadow = false;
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
        SaveData.Visit visit;
        Texture2D background;
        bool advanceOnClose;
        string walkMap;

        int TilePx => map == null ? 48 : map.tileSize;

        public SeriesWorldScreen(GameBootstrapper game, Transform root, int machine)
        {
            this.game = game;
            this.root = root;
            this.machine = machine;

            string[] heroes = { "Yugi Muto", "Jaden Yuki", "Yusei Fudo", "Yuma Tsukumo",
                "Yuya Sakaki", "Yusaku Fujiki", "Yuga Ohdo", "Yudias Velgear" };
            string[] presets = { "king", "academy", "mechanic", "menkheru", "performer", "synthetic", "host", "gia" };
            string[] sprites = { "Yugi", "Jaden", "@mechanic", "@twins", "@performer", "@synthetic", "@host", "@king" };
            protagonist = heroes[machine - 1];
            deckPreset = presets[machine - 1];
            startMap = machine == 1 ? "yugi_classroom" : machine == 2 ? "gx_campus" : "world" + machine + "_0";
            spriteKey = sprites[machine - 1];

            BuildViewport();
            BuildHud();
            BuildDialogue();
            BuildDuelChoice();
            BuildPause();

            var save = SaveData.Current;
            if (!save.visits.TryGetValue(machine, out visit) || visit == null)
                save.visits[machine] = visit = new SaveData.Visit();
            int next = Simulation.Progress(save,machine-1)+1;
            LoadEpisode(Math.Min(next,Simulation.Length(machine-1)));
            if (visit.episode == episodeNumber && episode?.scenes != null)
            {
                visit.UpgradeSceneOrder(machine, Simulation.Length(machine-1));
                if (machine == 1 && episodeNumber == 2 && visit.sceneOrder < 2)
                    visit.scene = 0; // The old three-duel template has no equivalent checkpoints.
                // An old final checkpoint may already be past the last duel.
                if (visit.scene == episode.scenes.Length && episodeNumber == Simulation.Length(machine-1))
                {
                    var sequence = new List<Scene>(episode.scenes);
                    sequence.Add(new Scene {type="talk",speaker=protagonist,text=episode.title});
                    episode.scenes = sequence.ToArray();
                }
                sceneIndex = Mathf.Clamp(visit.scene,0,Math.Max(0,episode.scenes.Length-1));
            }
            LoadMap(visit.map ?? startMap,visit.x,visit.y);
            tick = game.StartCoroutine(Tick());
            RunScene();
        }

        void Remember()
        {
            visit.sceneOrder = 2;
            visit.map = map.id;
            visit.x = Mathf.FloorToInt(playerCenter.x / TilePx);
            visit.y = Mathf.FloorToInt(playerCenter.y / TilePx);
            visit.scene = sceneIndex;
            visit.episode = episodeNumber;
            SaveData.Current.Save();
        }

        void LoadEpisode(int number)
        {
            episodeNumber = number;
            var asset = Resources.Load<TextAsset>("Series/Scripts/" + machine + "_" + number);
            episode = asset == null ? null : JsonConvert(asset.text);
            sceneIndex = 0;
            walkMap = episode?.scenes != null && episode.scenes.Length > 0 ? episode.scenes[0].map : null;
            // Old exports repeated one generic conversation and often targeted an absent NPC.
            // Keep authored scenes intact. Give each placeholder a reachable contact before its match.
            if (episode?.scenes?.Length == 5 && episode.scenes[0].text?.Contains("machine drops you") == true)
            {
                int area = (number - 1) % 3;
                string contact;
                if (machine == 1)
                {
                    walkMap = area == 1 ? "yugi_shop" : "yugi_classroom";
                    contact = new[] {"Joey", "Solomon Moto", "Kaiba"}[area];
                    var sequence = new List<Scene> { new Scene { type="walk", to=contact } };
                    foreach (var raw in Resources.Load<TextAsset>("Series/Matches").text.Split('\n'))
                    {
                        string[] fields = raw.Trim().Split('|');
                        if (fields.Length < 5 || fields[0] != number.ToString()) continue;
                        sequence.Add(new Scene {type="talk",speaker=contact,
                            text=episode.title + "   /   " + fields[1] + " vs. " + fields[2]});
                        if (fields.Length == 6)
                        {
                            sequence.Add(new Scene {type="memory",memoryId=fields[5]});
                            continue;
                        }
                        sequence.Add(new Scene {type="duel",speaker=fields[1],opponent=fields[2],
                            rivalPreset=fields[3],deck=fields[4]});
                    }
                    string aside = Interlude(number);
                    if (aside != null)
                        sequence.Add(new Scene {type="talk",speaker=contact,text=episode.title + "   /   " + aside});
                    episode.scenes = sequence.ToArray();
                    return;
                }
                else if (machine == 2)
                {
                    walkMap = new[] {"gx_campus","gx_arena","gx_dorm"}[area];
                    contact = new[] {"Chazz","Zane","Syrus"}[area];
                }
                else
                {
                    walkMap = "world" + machine + "_" + area;
                    contact = RpgMap.Load(walkMap).npcs[0].name;
                }
                episode.scenes = new[] {
                    new Scene {type="walk",to=contact},
                    new Scene {type="talk",speaker=contact,text=episode.title + "   /   Challenger: " + episode.scenes[2].opponent},
                    episode.scenes[2]
                };
            }
        }

        static readonly Dictionary<int,string> interludes = new Dictionary<int,string>();
        static string Interlude(int n)
        {
            if (interludes.Count == 0)
                foreach (var row in Resources.Load<TextAsset>("Series/Interludes").text.Split('\n'))
                {
                    int split = row.IndexOf('|');
                    if (split > 0) interludes.Add(int.Parse(row.Substring(0,split)),row.Substring(split+1).Trim());
                }
            return interludes.TryGetValue(n,out var text) ? text : null;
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
            MakeButton(duelPanel.transform, "Cancel", "Not yet", 300f, 44f, 0f, -124f, () => { duelPanel.SetActive(false); choosingDuel = false; objectiveText.text = "E   Resume duel"; });
            duelPanel.SetActive(false);
        }

        MemoryDuelMenu memories;

        void BuildPause()
        {
            pausePanel = UIFactory.CreatePanel(root, "Pause", new Color(0.01f, 0.02f, 0.05f, 0.94f)).gameObject;
            var box = pausePanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.28f, 0.16f); box.anchorMax = new Vector2(0.72f, 0.9f);
            box.offsetMin = Vector2.zero; box.offsetMax = Vector2.zero;
            Label("PauseTitle", protagonist.ToUpperInvariant(), 36,
                new Color(1f, 0.84f, 0.4f), TextAnchor.MiddleCenter, 0f, 260f, 70f, 800f, pausePanel.transform);
            MakeButton(pausePanel.transform, "Resume", "Resume", 460f, 58f, 0f, 170f, () => TogglePause(false));
            memories = new MemoryDuelMenu(game,root,machine);
            MakeButton(pausePanel.transform, "Memories", "Memory Duels", 460f, 58f, 0f, 90f, memories.Open);
            MakeButton(pausePanel.transform, "Leave", "Leave machine", 460f, 58f, 0f, 10f, LeaveMachine);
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
            if (background != null) UnityEngine.Object.Destroy(background);
            background = RpgArt.Render(map);
            mapImage = CreateRaw(worldRoot, "Map", background,
                new Vector2(map.width * TilePx, map.height * TilePx), Vector2.zero);

            if (map.id == "yugi_room")
            {
                var tv = UIFactory.CreatePanel(mapImage.transform,"Television",new Color(.05f,.06f,.11f));
                var rect = tv.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.sizeDelta = new Vector2(3*TilePx,2*TilePx);
                rect.anchoredPosition = new Vector2(10.5f*TilePx,13.5f*TilePx);
                UIFactory.CreatePanel(tv.transform,"Screen",new Color(.12f,.28f,.46f),
                    Vector2.zero,Vector2.one,new Vector2(9,12),new Vector2(-9,-8));
                Label("Channel","TV",21,Color.white,TextAnchor.MiddleCenter,0,0,48,120,tv.transform);
            }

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
            moneyText.text = SaveData.Current.simPoints + " DP";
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
                if (!root.gameObject.activeInHierarchy) { yield return null; continue; }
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
                if (fading) return;
                if (memories.Close()) return;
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
            if (machine == 1)
                playerImage.texture = RpgArt.Character("Yugi",x > 0 ? 1 : x < 0 ? 2 : y > 0 ? 3 : 0);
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
                    return;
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
            if (CurrentScene()?.type == "duel") { RunScene(); return; }
            var c = Nearby();
            if (c == null) return;
            var scene = CurrentScene();
            if ((walkMap == null || map.id == walkMap) && scene != null && scene.type == "walk" && !string.IsNullOrEmpty(scene.to)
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
            if (episode?.scenes == null || episode.scenes.Length == 0)
            {
                objectiveText.text = "Missing episode data. Esc to leave.";
                return;
            }
            if (scene == null) { CompleteEpisode(); return; }
            if (scene.type == "talk" || scene.type == "memory")
            {
                objectiveText.text = "Ep. " + episodeNumber + "  /  " + episode.title;
                hintText.text = "E   Next     Esc   Pause";
            }
            mapImage.color = scene.shadow ? new Color(.48f,.42f,.8f) : Color.white;
            switch (scene.type)
            {
                case "travel":
                    LoadMap(scene.map,0,0);
                    NextScene();
                    break;
                case "memory":
                    var match = memories.Find(episodeNumber,scene.memoryId);
                    match.Reveal(SaveData.Current);
                    SaveData.Current.Save();
                    BeginDialogue("Memory Duel unlocked", scene.text ?? (match.player + " vs. " + match.rival));
                    objectiveText.text = "Esc  /  Memory Duels";
                    advanceOnClose = true;
                    break;
                case "talk":
                    BeginDialogue(scene.speaker, scene.text);
                    advanceOnClose = true;
                    break;
                case "duel":
                    if (!MemoryMatch.IsLead(machine,scene.speaker ?? protagonist))
                        throw new InvalidOperationException("Use a memory scene or put the lead first in " + episode.id);
                    choosingDuel = true;
                    duelPanel.SetActive(true);
                    objectiveText.text = "Duel " + (scene.opponent ?? "the duelist");
                    break;
                case "walk":
                    walkMap = scene.map ?? walkMap;
                    objectiveText.text = "Ep. " + episodeNumber + "  /  " + scene.to;
                    hintText.text = (walkMap == null ? map.displayName : RpgMap.Load(walkMap).displayName)
                        + "    /    Move with WASD    E to talk    Esc for menu";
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
            if ((walkMap != null && map.id != walkMap) || scene == null || scene.type != "walk" || string.IsNullOrEmpty(scene.to)) return;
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
            if ((walkMap != null && map.id != walkMap) || scene == null || scene.type != "walk" || string.IsNullOrEmpty(scene.to)) return;
            int px = Mathf.FloorToInt(playerCenter.x / TilePx), py = Mathf.FloorToInt(playerCenter.y / TilePx);
            foreach (var c in chars)
                if (c.name.IndexOf(scene.to, StringComparison.OrdinalIgnoreCase) >= 0
                    && Mathf.Abs(c.x - px) + Mathf.Abs(c.y - py) <= 1) { NextScene(); return; }
        }

        void NextScene()
        {
            if (walkMarker != null) UnityEngine.Object.Destroy(walkMarker);
            sceneIndex++;
            if (sceneIndex >= (episode == null ? 0 : episode.scenes.Length)) { CompleteEpisode(); return; }
            Remember();
            RunScene();
        }

        void CompleteEpisode()
        {
            var save = SaveData.Current;
            Simulation.Award(save,machine-1,episodeNumber-1);
            save.visits.Remove(machine);
            save.Save();
            if (episodeNumber >= Simulation.Length(machine-1))
            {
                game.ShowDuelWorld();
                return;
            }
            int previous = episodeNumber;
            LoadEpisode(previous+1);
            save.visits[machine] = visit = new SaveData.Visit();
            Remember();
            moneyText.text = save.simPoints + " DP";
            BeginDialogue("Episode " + previous + " complete. Next: " + episode.title);
        }

        void BeginDialogue(string text) => BeginDialogue(protagonist, text);

        void BeginDialogue(string speaker, string text)
        {
            advanceOnClose = false;
            dialogueOpen = true;
            dialoguePanel.SetActive(true);
            promptVisible = false;
            promptText.gameObject.SetActive(false);
            speakerText.text = speaker ?? "";
            bodyText.text = text ?? "";
            var character = chars.Find(c => !string.IsNullOrEmpty(speaker) && c.name.IndexOf(speaker,StringComparison.OrdinalIgnoreCase)>=0);
            speakerImage.gameObject.SetActive(character != null || speaker == protagonist || speaker == "Yami Yugi");
            speakerImage.texture = character == null ? RpgArt.Character(spriteKey) : character.image.texture;
            nextButton.gameObject.SetActive(true);
        }

        void AdvanceDialogue()
        {
            if (!dialogueOpen) return;
            dialogueOpen = false;
            dialoguePanel.SetActive(false);
            if (advanceOnClose) NextScene();
            else RunScene();
        }

        void StartDuel(bool story)
        {
            choosingDuel = false;
            duelPanel.SetActive(false);
            var scene = CurrentScene();
            var text = Resources.Load<TextAsset>("Crown/Rivals").text;
            var rivals = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, SacredOpponent>>(text);
            string[] decks = { "academy","king","mechanic","menkheru","performer","synthetic","host","gia" };
            string enemyKey = scene.rivalPreset ?? decks[(machine + episodeNumber + sceneIndex) % decks.Length];
            var template = rivals[enemyKey];
            var opponent = new SacredOpponent {
                id = "series_" + machine + "_" + episodeNumber + "_" + sceneIndex,
                displayName = scene != null && !string.IsNullOrEmpty(scene.opponent) ? scene.opponent : "Duelist",
                mainDeck = template.mainDeck, extraDeck = template.extraDeck
            };
            SacredOpponent loan = story ? rivals[scene.rivalPreset == null ? deckPreset : scene.deck] : null;
            Remember();
            void FinishStory(bool? won) {
                // The old UI has been destroyed by the duel. Only touch save state here.
                bool advance = Simulation.AdvancesStory(won,scene.advanceOnLoss);
                if (advance) visit.scene++;
                if (advance && visit.scene >= episode.scenes.Length)
                {
                    var save = SaveData.Current;
                    Simulation.Award(save,machine-1,episodeNumber-1);
                    visit.scene = 0;
                    visit.episode = episodeNumber + 1;
                    save.Save();
                    if (episodeNumber == Simulation.Length(machine-1))
                    {
                        game.ShowDuelWorld();
                        return;
                    }
                }
                SaveData.Current.Save();
                game.ShowSeriesWorld(machine);
            }
            string actor = machine == 1 ? MemoryDuelMenu.Portrait(opponent.displayName)
                : enemyKey == "boss" || enemyKey == "gia" ? "host" : enemyKey;
            game.StartCampaignDuel(opponent, won => FinishStory(won), actor, false, loan, spriteKey,
                () => FinishStory(null), scene.speaker ?? protagonist);
        }

        void TogglePause(bool on)
        {
            paused = on;
            dialoguePanel.SetActive(!on && dialogueOpen);
            duelPanel.SetActive(!on && choosingDuel);
            pausePanel.SetActive(on);
        }

        void LeaveMachine()
        {
            TogglePause(false);
            Remember();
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
            memories.Shutdown();
            if (tick != null) game.StopCoroutine(tick);
            if (background != null) UnityEngine.Object.Destroy(background);
            SaveData.Current.seriesX = Mathf.FloorToInt(playerCenter.x / TilePx);
            SaveData.Current.seriesY = Mathf.FloorToInt(playerCenter.y / TilePx);
        }
    }

    // Keep the world alive under the duel so even a mid-conversation replay returns
    // to the exact line, without invoking the campaign reward or progression code.
    sealed class MemoryDuelMenu
    {
        readonly GameBootstrapper game;
        readonly Transform world;
        readonly List<MemoryMatch> matches = new();
        GameObject panel, arena;
        SacredDuelScreen duel;
        const int PageSize = 6;

        public MemoryDuelMenu(GameBootstrapper game, Transform world, int machine)
        {
            this.game = game;
            this.world = world;
            var catalog = Resources.Load<TextAsset>("Series/Matches" + (machine == 1 ? "" : machine.ToString()));
            if (catalog == null) return;
            foreach (string line in catalog.text.Split('\n'))
            {
                var fields = line.Trim().Split('|');
                if (!line.StartsWith("#") && fields.Length == 6)
                    matches.Add(new MemoryMatch(machine,fields));
            }
        }

        public MemoryMatch Find(int episode, string id) =>
            matches.Find(m => m.episode == episode && m.id == id)
            ?? throw new InvalidOperationException($"Missing memory {episode}/{id}");

        public bool Close()
        {
            if (panel == null) return false;
            panel.SetActive(false);
            UnityEngine.Object.Destroy(panel);
            panel = null;
            return true;
        }

        public void Open() => Show(0);

        void Show(int page)
        {
            Close();
            panel = UIFactory.CreatePanel(world,"MemoryDuels",new Color(.025f,.045f,.09f,.99f)).gameObject;
            var center = new Vector2(.5f,.5f);
            void Label(string text, int size, float y) =>
                UIFactory.CreateLabel(panel.transform,"Title",text,size,new Color(1,.84f,.52f),
                    TextAnchor.MiddleCenter,center,center,new Vector2(-850,y-32),new Vector2(850,y+32));
            Button ButtonAt(string text, float x, float y, float width, Action click) =>
                UIFactory.CreateButton(panel.transform,"Memory",text,new Vector2(width,72),new Vector2(x,y),click);
            var save = SaveData.Current;
            var list = matches.FindAll(m => m.Available(save));
            list.Reverse();
            Label("MEMORY DUELS",44,432);
            Label(list.Count == 0 ? "Watch a duel in the story to unlock it here." :
                "Play the winning side first. Win to unlock the reverse duel.",25,360);
            for (int i=0; i<PageSize && page*PageSize+i<list.Count; i++)
            {
                var match = list[page*PageSize+i];
                float y = 254-i*102;
                ButtonAt($"Ep. {match.episode}    /    {match.player} vs. {match.rival}",-288,y,1000,
                    () => Play(match,false,page));
                bool reverse = match.Reverse(save);
                ButtonAt(reverse ? "Reverse  /  " + match.rival : "Reverse locked",508,y,540,
                    () => Play(match,true,page)).interactable = reverse;
            }
            if (page>0) ButtonAt("Newer",-450,-405,320,()=>Show(page-1));
            ButtonAt("Back",0,-405,320,()=>Close());
            if ((page+1)*PageSize<list.Count) ButtonAt("Older",450,-405,320,()=>Show(page+1));
        }

        internal static string Portrait(string name) => name switch {
            "Tea" => "Tea", "Joey" or "Joey Wheeler" => "Joey",
            "Kaiba" or "Seto Kaiba" => "Kaiba", "Solomon Moto" => "Grandpa", _ => "no_portrait"
        };

        void Play(MemoryMatch m, bool reverse, int page)
        {
            var save = SaveData.Current;
            if (arena != null || !m.Available(save) || (reverse && !m.Reverse(save))) return;
            var decks = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string,SacredOpponent>>(
                Resources.Load<TextAsset>("Crown/Rivals").text);
            var loan = decks[reverse ? m.rivalDeck : m.playerDeck];
            var enemy = decks[reverse ? m.playerDeck : m.rivalDeck];
            string player = reverse ? m.rival : m.player;
            string rival = reverse ? m.player : m.rival;
            arena = UIFactory.CreatePanel(world.parent,"MemoryArena",Color.black).gameObject;
            world.gameObject.SetActive(false);
            duel = new SacredDuelScreen(game,arena.transform,loan.mainDeck,loan.extraDeck,
                enemy.mainDeck,enemy.extraDeck,rival,"Withdraw",won => {
                    if (arena == null) return;
                    m.Record(save,reverse,won);
                    if (won && !reverse) save.Save();
                    Shutdown();
                    world.gameObject.SetActive(true);
                    Show(page);
                },Portrait(rival),false,Portrait(player),null,player);
        }

        public void Shutdown()
        {
            if (arena != null) UnityEngine.Object.Destroy(arena);
            arena = null;
            duel?.Shutdown();
            duel = null;
        }
    }
}
