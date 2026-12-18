using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using NeonHarbor.Dialogue;
using NeonHarbor.Shop;
using NeonHarbor.Sacred;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Overworld
{
    /// <summary>A character standing on the map: sprite plus a floating name label.</summary>
    sealed class NpcView
    {
        public string id;
        public string name;
        public int x;
        public int y;
        public RawImage image;
    }

    /// <summary>
    /// The harbor overworld: a code-drawn top-down district the player walks around.
    ///
    /// The district is painted into a single texture (see <see cref="MapArt"/>) and shown through a
    /// masked viewport that follows the player. Characters, dialogue, the shop and the pause menu are
    /// plain uGUI, so the whole screen needs no scene or prefab authoring.
    /// </summary>
    public sealed class OverworldScreen : IGameScreen
    {
        const int TilePx = MapArt.DefaultTilePixels;
        const float MoveSpeed = 5.5f;         // tiles per second
        const float CharacterSize = 64f;
        const int MaxChoices = 4;
        const int ShopRows = 14;

        static readonly KeyCode[] NumberKeys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };

        readonly GameBootstrapper game;
        readonly Transform root;
        readonly CardCodex codex;

        HarborMap map;
        Texture2D mapTexture;
        RectTransform viewport;
        RectTransform worldRoot;
        RawImage mapImage;
        RawImage playerImage;
        readonly List<NpcView> npcs = new List<NpcView>();
        readonly Dictionary<Color, Texture2D> characterCache = new Dictionary<Color, Texture2D>();

        Vector2 playerCenter;
        Vector2 facing = Vector2.down;
        bool dialogueOpen;
        bool paused;
        bool fading;
        bool promptVisible;

        Text districtText;
        Text moneyText;
        Text hintText;
        Text promptText;
        Image fadeImage;

        GameObject dialoguePanel;
        RawImage speakerImage;
        Text speakerText;
        Text bodyText;
        readonly List<Button> choiceButtons = new List<Button>();
        Button nextButton;

        GameObject shopPanel;
        Text shopMoneyText;
        Text shopMessageText;
        readonly List<Button> shopBuyButtons = new List<Button>();
        readonly List<Button> shopSellButtons = new List<Button>();
        ShopInventory shop;
        string shopMessage = "";

        GameObject pausePanel;

        DialogueGraph graph;
        DialogueGraph.Node node;
        Action pendingResume;
        readonly LocalLibrary library;
        static string returnSpeaker;

        Coroutine tick;

        public OverworldScreen(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;
            codex = SacredRpg.Codex ?? CardCodex.Load();

            BuildViewport();
            BuildHud();
            BuildDialogueBox();
            BuildShopBox();
            BuildPauseMenu();

            OverworldState.EnsureLoaded();
            LoadMap(OverworldState.MapId, OverworldState.X, OverworldState.Y);

            library = root.gameObject.AddComponent<LocalLibrary>();
            if (!string.IsNullOrEmpty(returnSpeaker))
            {
                string id = returnSpeaker;
                returnSpeaker = null;
                OpenConversation(id);
            }
            tick = game.StartCoroutine(Tick());
        }

        // ---------------------------------------------------------------- construction

        void BuildViewport()
        {
            viewport = UIFactory.CreatePanel(root, "Viewport", new Color(0f, 0f, 0f, 0f)).GetComponent<RectTransform>();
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
            worldRoot.sizeDelta = Vector2.zero;
        }

        void BuildHud()
        {
            districtText = MakeLabel("District", "", 30, new Color(0.98f, 0.94f, 0.86f), TextAnchor.MiddleLeft, -700f, 500f, 54f, 520f);
            moneyText = MakeLabel("Money", "", 26, new Color(0.55f, 1f, 0.78f), TextAnchor.MiddleRight, 750f, 500f, 48f, 420f);
            hintText = MakeLabel("Hint", "WASD / Arrows  move      E  talk / next      1-4  choose      Esc  menu", 20,
                new Color(0.92f, 0.94f, 0.98f), TextAnchor.MiddleLeft, -640f, -505f, 36f, 640f);
            promptText = MakeLabel("Prompt", "", 24, new Color(1f, 0.92f, 0.62f), TextAnchor.MiddleCenter, 0f, -400f, 44f, 700f);

            fadeImage = UIFactory.CreatePanel(root, "Fade", new Color(0f, 0f, 0f, 0f)).GetComponent<Image>();
            var fr = fadeImage.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = Vector2.zero;
            fadeImage.raycastTarget = false;
            fadeImage.gameObject.SetActive(false);
        }

        void BuildDialogueBox()
        {
            dialoguePanel = UIFactory.CreatePanel(root, "Dialogue", new Color(0.03f, 0.05f, 0.09f, 0.96f)).gameObject;
            var box = dialoguePanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.05f, 0.03f);
            box.anchorMax = new Vector2(0.95f, 0.38f);
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;

            // Children are positioned in the panel's own space (about +/-864 x, +/-189 y):
            // portrait far left, speaker above the text, choices along the bottom.
            speakerImage = MakeRaw("SpeakerArt", null, new Vector2(150f, 150f), new Vector2(-740f, -20f), dialoguePanel.transform);
            speakerText = MakeLabel("Speaker", "", 26, new Color(0.35f, 0.92f, 1f), TextAnchor.MiddleLeft, -20f, 160f, 34f, 1600f, dialoguePanel.transform);
            bodyText = MakeLabel("Body", "", 24, new Color(0.95f, 0.96f, 1f), TextAnchor.UpperLeft, 120f, 40f, 110f, 1360f, dialoguePanel.transform);

            for (int i = 0; i < MaxChoices; i++)
            {
                int index = i;
                var b = MakeButton("Choice" + i, "", 1360f, 38f, 120f, -30f - i * 44f, () => Choose(index), dialoguePanel.transform);
                choiceButtons.Add(b);
            }

            nextButton = MakeButton("Next", "Next  (E)", 260f, 44f, 620f, -160f, () => Advance(), dialoguePanel.transform);
            dialoguePanel.SetActive(false);
        }

        void BuildShopBox()
        {
            shopPanel = UIFactory.CreatePanel(root, "Shop", new Color(0.02f, 0.03f, 0.07f, 0.97f)).gameObject;
            var box = shopPanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.04f, 0.04f);
            box.anchorMax = new Vector2(0.96f, 0.96f);
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;

            // children are positioned in the panel's own space (about +/-883 x, +/-497 y)
            MakeLabel("ShopTitle", "Harbor Stall", 44, new Color(0.3f, 0.92f, 1f), TextAnchor.MiddleCenter, 0f, 420f, 60f, 900f, shopPanel.transform);
            shopMoneyText = MakeLabel("ShopMoney", "", 26, new Color(0.55f, 1f, 0.78f), TextAnchor.MiddleLeft, -673f, 420f, 40f, 420f, shopPanel.transform);
            shopMessageText = MakeLabel("ShopMessage", "", 22, new Color(1f, 0.9f, 0.6f), TextAnchor.MiddleCenter, 0f, 360f, 34f, 900f, shopPanel.transform);

            MakeLabel("BuyHeader", "Buy", 24, new Color(0.8f, 0.86f, 0.95f), TextAnchor.MiddleLeft, -440f, 300f, 34f, 400f, shopPanel.transform);
            MakeLabel("SellHeader", "Sell", 24, new Color(0.8f, 0.86f, 0.95f), TextAnchor.MiddleLeft, 440f, 300f, 34f, 400f, shopPanel.transform);

            for (int i = 0; i < ShopRows; i++)
            {
                int index = i;
                shopBuyButtons.Add(MakeButton("Buy" + i, "", 800f, 32f, -440f, 250f - i * 36f, () => Buy(index), shopPanel.transform));
                shopSellButtons.Add(MakeButton("Sell" + i, "", 800f, 32f, 440f, 250f - i * 36f, () => Sell(index), shopPanel.transform));
            }

            MakeButton("Leave", "Leave", 260f, 58f, 0f, -430f, () => CloseShop(), shopPanel.transform);
            shopPanel.SetActive(false);
        }

        void BuildPauseMenu()
        {
            pausePanel = UIFactory.CreatePanel(root, "Pause", new Color(0.01f, 0.02f, 0.05f, 0.92f)).gameObject;
            var box = pausePanel.GetComponent<RectTransform>();
            box.anchorMin = new Vector2(0.28f, 0.14f);
            box.anchorMax = new Vector2(0.72f, 0.86f);
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;

            MakeLabel("PauseTitle", "Neon Harbor", 52, new Color(0.3f, 0.92f, 1f), TextAnchor.MiddleCenter, 0f, 300f, 80f, 800f, pausePanel.transform);
            MakeButton("Resume", "Resume", 420f, 62f, 0f, 200f, () => TogglePause(false), pausePanel.transform);
            MakeButton("Save", "Save Game", 420f, 62f, 0f, 120f, () => { SaveGame(); }, pausePanel.transform);
            MakeButton("Collection", "Collection", 420f, 62f, 0f, 40f, () => { TogglePause(false); game.ShowCollection(); }, pausePanel.transform);
            MakeButton("Menu", "Crown of Memory", 420f, 62f, 0f, -40f, () => { TogglePause(false); game.ShowCrown(); }, pausePanel.transform);
            MakeButton("Quit", "Quit", 420f, 62f, 0f, -120f, () => game.Quit(), pausePanel.transform);
            pausePanel.SetActive(false);
        }

        // ---------------------------------------------------------------- map lifecycle

        void LoadMap(string mapId, int spawnX, int spawnY)
        {
            mapTexture = null;
            foreach (var n in npcs) if (n.image != null) UnityEngine.Object.Destroy(n.image.gameObject);
            npcs.Clear();
            if (mapImage != null) UnityEngine.Object.Destroy(mapImage.gameObject);
            if (playerImage != null) UnityEngine.Object.Destroy(playerImage.gameObject);
            foreach (var kv in characterCache) if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            characterCache.Clear();

            map = HarborMap.Get(mapId);
            mapTexture = MapArt.Render(map, TilePx);

            mapImage = CreateRaw(worldRoot, "Map", mapTexture, new Vector2(map.width * TilePx, map.height * TilePx), Vector2.zero);

            foreach (var spawn in map.npcs)
            {
                var texture = Resources.Load<Texture2D>("Sprites/Actors/" + spawn.id) ?? CharacterTexture(spawn.color);
                var image = CreateRaw(worldRoot, "Npc_" + spawn.id, texture,
                    new Vector2(CharacterSize, CharacterSize),
                    new Vector2(spawn.x * TilePx + TilePx * 0.5f, spawn.y * TilePx + TilePx * 0.5f) - new Vector2(CharacterSize * 0.5f, CharacterSize * 0.5f));
                MakeLabel("NpcName", spawn.name, 18, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleCenter,
                    0f, 30f, 26f, 160f, image.rectTransform);
                npcs.Add(new NpcView { id = spawn.id, name = spawn.name, x = spawn.x, y = spawn.y, image = image });
            }

            playerImage = CreateRaw(worldRoot, "Player", Resources.Load<Texture2D>("Sprites/Actors/player") ?? CharacterTexture(new Color(0.35f, 0.75f, 1f)),
                new Vector2(CharacterSize, CharacterSize), Vector2.zero);

            int px = Mathf.Clamp(spawnX, 0, map.width - 1);
            int py = Mathf.Clamp(spawnY, 0, map.height - 1);
            if (!map.Walkable(px, py))
            {
                px = map.startX;
                py = map.startY;
            }
            playerCenter = new Vector2(px * TilePx + TilePx * 0.5f, py * TilePx + TilePx * 0.5f);

            OverworldState.MapId = map.id;
            OverworldState.X = px;
            OverworldState.Y = py;
            OverworldState.HasPosition = true;

            districtText.text = map.displayName;
            RefreshQuest();
            RefreshMoney();
        }

        Texture2D CharacterTexture(Color body)
        {
            Texture2D tex;
            if (characterCache.TryGetValue(body, out tex)) return tex;
            tex = MapArt.Character(body, new Color(0.22f, 0.16f, 0.12f));
            characterCache[body] = tex;
            return tex;
        }

        IEnumerator FadeThen(Action mid)
        {
            fading = true;
            fadeImage.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime * 3.5f;
                fadeImage.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t));
                yield return null;
            }
            mid();
            t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime * 3.5f;
                fadeImage.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t));
                yield return null;
            }
            fadeImage.gameObject.SetActive(false);
            fading = false;
        }

        void GoToMap(string mapId, int spawnX, int spawnY)
        {
            game.StartCoroutine(FadeThen(() =>
            {
                LoadMap(mapId, spawnX, spawnY);
                OverworldState.Save();
            }));
        }

        // ---------------------------------------------------------------- per-frame

        IEnumerator Tick()
        {
            while (true)
            {
                if (!UiBusy && Input.GetKeyDown(KeyCode.F8)) library.Toggle();
                if (LocalLibrary.Open) { yield return null; continue; }
                HandleInput();
                if (!UiBusy) UpdateMovement(Time.deltaTime);
                UpdateVisuals();
                yield return null;
            }
        }

        bool UiBusy => dialogueOpen || shop != null || paused || fading;

        Vector2 ReadMove()
        {
            float x = 0f, y = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            return new Vector2(x, y);
        }

        void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (shop != null) { CloseShop(); return; }
                if (dialogueOpen) return;
                TogglePause(!paused);
                return;
            }
            if (paused || fading) return;

            if (dialogueOpen)
            {
                for (int i = 0; i < NumberKeys.Length; i++)
                {
                    if (Input.GetKeyDown(NumberKeys[i])) { Choose(i); return; }
                }
                // E / Space only: Return is the uGUI "submit" key and would re-click a focused choice.
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
                {
                    if (node != null && (node.choices == null || node.choices.Count == 0)) Advance();
                }
                return;
            }

            if (shop != null) return;

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
                Interact();
        }

        void UpdateMovement(float dt)
        {
            Vector2 dir = ReadMove();
            if (dir.sqrMagnitude < 0.01f) return;

            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y)) dir = new Vector2(Mathf.Sign(dir.x), 0f);
            else dir = new Vector2(0f, Mathf.Sign(dir.y));
            facing = dir;

            Vector2 next = playerCenter + dir * MoveSpeed * TilePx * dt;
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
                if (NpcAt(tx, ty) != null) return true;     // characters are solid
            }
            return false;
        }

        NpcView NpcAt(int x, int y)
        {
            foreach (var n in npcs) if (n.x == x && n.y == y) return n;
            return null;
        }

        void UpdateVisuals()
        {
            // camera follow
            float mapW = map.width * TilePx;
            float mapH = map.height * TilePx;
            float viewW = viewport.rect.width;
            float viewH = viewport.rect.height;

            float camX = mapW <= viewW ? (mapW - viewW) * 0.5f : Mathf.Clamp(playerCenter.x - viewW * 0.5f, 0f, mapW - viewW);
            float camY = mapH <= viewH ? (mapH - viewH) * 0.5f : Mathf.Clamp(playerCenter.y - viewH * 0.5f, 0f, mapH - viewH);
            worldRoot.anchoredPosition = new Vector2(-camX, -camY);

            playerImage.rectTransform.anchoredPosition = playerCenter - new Vector2(CharacterSize * 0.5f, CharacterSize * 0.5f);

            // interaction prompt + map exits
            var npc = FindInteraction();
            bool show = npc != null && !UiBusy;
            if (show != promptVisible)
            {
                promptVisible = show;
                promptText.gameObject.SetActive(show);
            }
            if (show) promptText.text = "E   Talk to " + npc.name;

            if (!UiBusy)
            {
                var exit = map.ExitAt(Mathf.FloorToInt(playerCenter.x / TilePx), Mathf.FloorToInt(playerCenter.y / TilePx));
                if (exit != null) GoToMap(exit.targetMap, exit.spawnX, exit.spawnY);
            }
        }

        NpcView FindInteraction()
        {
            int px = Mathf.FloorToInt(playerCenter.x / TilePx);
            int py = Mathf.FloorToInt(playerCenter.y / TilePx);
            NpcView best = null;
            int bestDist = int.MaxValue;
            foreach (var n in npcs)
            {
                int dist = Mathf.Abs(n.x - px) + Mathf.Abs(n.y - py);
                if (dist == 1 && dist < bestDist) { best = n; bestDist = dist; }
            }
            return best;
        }

        // ---------------------------------------------------------------- interaction

        void Interact()
        {
            var npc = FindInteraction();
            if (npc == null) return;

            OpenConversation(npc.id);
        }

        void OpenConversation(string id)
        {
            string json = ReadText("Dialogue", npcNameToDialogue(id));
            if (json == null)
            {
                Debug.LogWarning("[Overworld] no dialogue for " + id);
                return;
            }
            graph = DialogueGraph.Parse(json);
            dialogueOpen = true;
            dialoguePanel.SetActive(true);
            promptVisible = false;
            promptText.gameObject.SetActive(false);
            ShowNode("start");
        }

        string npcNameToDialogue(string id)
        {
            if (map == null) return id;
            foreach (var n in map.npcs) if (n.id == id) return n.dialogue;
            return id;
        }

        // ---------------------------------------------------------------- dialogue

        void ShowNode(string id)
        {
            if (graph == null || string.IsNullOrEmpty(id) || !graph.nodes.TryGetValue(id, out node))
            {
                CloseDialogue();
                return;
            }

            if (!string.IsNullOrEmpty(node.requiresFlag) && !SaveData.Current.HasFlag(node.requiresFlag))
            {
                ShowNode(node.elseNext);
                return;
            }

            if (!string.IsNullOrEmpty(node.action))
            {
                var parts = node.action.Split(':');
                if (parts.Length == 2 && parts[0] == "flag") { SaveData.Current.SetFlag(parts[1]); SaveData.Current.Save(); RefreshQuest(); }
                else if (parts.Length == 2 && parts[0] == "give")
                {
                    SaveData.Current.AddCard(uint.Parse(parts[1]), 1);
                    SaveData.Current.Save();
                }
                else
                {
                    OpenAction(parts[0], parts.Length > 1 ? parts[1] : "");
                    pendingResume = EmitLine;
                    return;
                }
            }

            EmitLine();
        }

        void EmitLine()
        {
            speakerText.text = node.speaker ?? "";
            bodyText.text = node.text ?? "";

            if (speakerImage != null)
            {
                Texture2D portrait = SpriteLibrary.Portrait(SpeakerKey(node.speaker));
                if (portrait != null) speakerImage.texture = portrait;
            }

            bool hasChoices = node.choices != null && node.choices.Count > 0;
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                bool on = hasChoices && i < node.choices.Count;
                choiceButtons[i].gameObject.SetActive(on);
                if (on) SetButtonText(choiceButtons[i], (i + 1) + ". " + node.choices[i].text);
            }
            nextButton.gameObject.SetActive(!hasChoices);
        }

        public void Advance()
        {
            if (dialogueOpen && pendingResume == null && (node.choices == null || node.choices.Count == 0))
                ShowNode(node.next);
        }

        public void Choose(int index)
        {
            if (!dialogueOpen || pendingResume != null) return;
            if (node.choices == null || index < 0 || index >= node.choices.Count) return;

            var choice = node.choices[index];
            if (!string.IsNullOrEmpty(choice.action))
            {
                var parts = choice.action.Split(':');
                if (parts.Length == 2 && parts[0] == "flag") { SaveData.Current.SetFlag(parts[1]); SaveData.Current.Save(); RefreshQuest(); }
                else if (parts.Length == 2 && parts[0] == "give")
                {
                    SaveData.Current.AddCard(uint.Parse(parts[1]), 1);
                    SaveData.Current.Save();
                }
                else
                {
                    OpenAction(parts[0], parts.Length > 1 ? parts[1] : "");
                    pendingResume = () => ShowNode(choice.next);
                    return;
                }
            }
            ShowNode(choice.next);
        }

        void OpenAction(string kind, string arg)
        {
            if (kind == "shop") OpenShop(arg);
            else if (kind == "duel") StartDuel(arg);
            else
            {
                Debug.LogWarning("[Overworld] unknown dialogue action " + kind);
                Resume();
            }
        }

        void Resume()
        {
            var r = pendingResume;
            pendingResume = null;
            if (r != null) r();
            else CloseDialogue();
        }

        void CloseDialogue()
        {
            dialogueOpen = false;
            pendingResume = null;
            graph = null;
            node = null;
            dialoguePanel.SetActive(false);
        }

        // ---------------------------------------------------------------- shop

        void OpenShop(string shopId)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Sacred", "shop.json");
            if (!File.Exists(path))
                path = Path.Combine(Application.streamingAssetsPath, "Data", "shops", shopId + ".json");

            shop = File.Exists(path)
                ? ShopInventory.FromJson(ReadText(path))
                : ScriptableObject.CreateInstance<ShopInventory>();
            shopMessage = "";
            shopPanel.SetActive(true);
            RefreshShop();
        }

        void CloseShop()
        {
            shop = null;
            shopPanel.SetActive(false);
            Resume();
        }

        void Buy(int index)
        {
            if (shop == null || index < 0 || index >= shop.entries.Count) return;
            var e = shop.entries[index];
            switch (ShopService.Buy(shop, index))
            {
                case PurchaseResult.Ok: shopMessage = "Bought " + CardName(e.cardCode) + "."; break;
                case PurchaseResult.NotEnoughMoney: shopMessage = "Not enough money."; break;
                case PurchaseResult.OutOfStock: shopMessage = "Sold out."; break;
                default: shopMessage = "Not available yet."; break;
            }
            RefreshShop();
        }

        void Sell(int index)
        {
            if (shop == null) return;
            var entries = SellEntries();
            if (index < 0 || index >= entries.Count) return;
            var kv = entries[index];
            int price = SellPrice(kv.Key);
            int n = ShopService.Sell(kv.Key, price);
            shopMessage = n > 0 ? "Sold " + CardName(kv.Key) + " x" + n + "." : "Nothing to sell.";
            RefreshShop();
        }

        List<KeyValuePair<uint, int>> SellEntries()
        {
            var list = new List<KeyValuePair<uint, int>>();
            var collection = SaveData.Current.collection;
            if (collection == null) return list;
            foreach (var kv in collection)
                if (kv.Value > 0 && codex.Get((int)kv.Key) != null)
                    list.Add(kv);
            return list;
        }

        int SellPrice(uint code)
        {
            if (shop != null)
                foreach (var e in shop.entries)
                    if (e.cardCode == code) return Mathf.Max(1, e.price / 2);
            return 50;
        }

        string CardName(uint code)
        {
            var def = codex.Get((int)code);
            return def != null ? def.name : ("Card " + code);
        }

        void RefreshShop()
        {
            if (shop == null) return;
            var save = SaveData.Current;
            shopMoneyText.text = "Money " + save.money;
            shopMessageText.text = shopMessage;

            for (int i = 0; i < shopBuyButtons.Count; i++)
            {
                bool on = i < shop.entries.Count;
                shopBuyButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                var e = shop.entries[i];
                bool locked = !string.IsNullOrEmpty(e.requiresFlag) && !save.HasFlag(e.requiresFlag);
                string stock = e.stock < 0 ? "∞" : e.stock.ToString();
                SetButtonText(shopBuyButtons[i],
                    CardName(e.cardCode) + "   " + e.price + "g   stock " + stock + (locked ? "   locked" : ""));
                shopBuyButtons[i].interactable = !locked;
            }

            var entries = SellEntries();
            for (int i = 0; i < shopSellButtons.Count; i++)
            {
                bool on = i < entries.Count;
                shopSellButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                var kv = entries[i];
                SetButtonText(shopSellButtons[i], CardName(kv.Key) + " x" + kv.Value + "   sell " + SellPrice(kv.Key) + "g");
            }
        }

        // ---------------------------------------------------------------- duel hook

        void StartDuel(string opponentId)
        {
            SacredOpponent opp;
            if (!SacredRpg.Opponents.TryGetValue(opponentId, out opp) || opp == null)
            {
                Debug.LogWarning("[Overworld] unknown opponent " + opponentId);
                Resume();
                return;
            }
            CloseDialogue();
            game.StartCampaignDuel(opp, won =>
            {
                returnSpeaker = won ? opponentId : null;
                game.ShowOverworld();
            });
        }

        // ---------------------------------------------------------------- pause / save

        void TogglePause(bool on)
        {
            paused = on;
            pausePanel.SetActive(on);
        }

        void SaveGame()
        {
            OverworldState.X = Mathf.FloorToInt(playerCenter.x / TilePx);
            OverworldState.Y = Mathf.FloorToInt(playerCenter.y / TilePx);
            OverworldState.Save();
            SaveData.Current.Save();
        }

        void RefreshQuest()
        {
            var s = SaveData.Current;
            hintText.text = "F8 Deck   E Talk   |   " + (
                !s.HasFlag("beat_ines") ? "Meet Ines at Ferry Landing" :
                !s.HasFlag("beat_ro") ? "Find Ro on Cranes Row" :
                !s.HasFlag("beat_sable") ? "Find Sable in Market Arcade" :
                !s.HasFlag("beat_voss") ? "Face Voss at Old Lighthouse" :
                !s.HasFlag("signal_sent") ? "Speak to Voss at the lighthouse" :
                !s.HasFlag("homecoming") ? "Return to the ferryman at the landing" :
                "Last Crossing complete");
        }

        void RefreshMoney()
        {
            moneyText.text = "Money  " + SaveData.Current.money;
        }

        // ---------------------------------------------------------------- helpers

        string ReadText(string folder, string name)
        {
            string file = name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? name : name + ".json";
            string path = Path.Combine(Application.streamingAssetsPath, folder, file);
            if (File.Exists(path)) return File.ReadAllText(path);

            string editor = Path.Combine(Application.dataPath, "StreamingAssets", folder, file);
            if (File.Exists(editor)) return File.ReadAllText(editor);
            return null;
        }

        string ReadText(string path)
        {
            if (File.Exists(path)) return File.ReadAllText(path);
            return null;
        }

        Text MakeLabel(string name, string text, int size, Color color, TextAnchor align,
            float x, float y, float h, float w, Transform parent = null)
        {
            return UIFactory.CreateLabel(parent ?? root, name, text, size, color, align,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x - w * 0.5f, y - h * 0.5f), new Vector2(x + w * 0.5f, y + h * 0.5f));
        }

        Button MakeButton(string name, string label, float w, float h, float x, float y, Action onClick, Transform parent = null)
        {
            return UIFactory.CreateButton(parent ?? root, name, label, new Vector2(w, h), new Vector2(x, y), onClick);
        }

        static void SetButtonText(Button button, string text)
        {
            var t = button.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        /// <summary>Centred <see cref="RawImage"/>, used for the dialogue portrait.</summary>
        RawImage MakeRaw(string name, Texture2D texture, Vector2 size, Vector2 pos, Transform parent)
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

        /// <summary>Maps a dialogue speaker onto a generated portrait key.</summary>
        static string SpeakerKey(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return "player";
            if (speaker.IndexOf("Ines", StringComparison.OrdinalIgnoreCase) >= 0) return "ines";
            if (speaker.IndexOf("Ferryman", StringComparison.OrdinalIgnoreCase) >= 0) return "ferryman";
            if (speaker.IndexOf("Sable", StringComparison.OrdinalIgnoreCase) >= 0) return "sable";
            if (speaker.IndexOf("Voss", StringComparison.OrdinalIgnoreCase) >= 0) return "voss";
            if (speaker.IndexOf("Ro", StringComparison.OrdinalIgnoreCase) >= 0) return "ro";
            return "player";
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
            OverworldState.X = Mathf.FloorToInt(playerCenter.x / TilePx);
            OverworldState.Y = Mathf.FloorToInt(playerCenter.y / TilePx);
            OverworldState.Save();
        }
    }
}
