using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NeonHarbor;
using NeonHarbor.Duel;
using NeonHarbor.Overworld;
using NeonHarborDuels.Core;
using NeonHarborDuels.UI;
using NeonHarbor.Sacred;

namespace NeonHarborDuels.Bootstrap
{
    /// <summary>
    /// Main-scene entry point for Neon Harbor Duels.
    ///
    /// Responsibilities:
    ///  - guarantee a single, persistent instance across scene loads
    ///  - create any missing scene services (camera, light, canvas, event system)
    ///  - build the card database and runtime game state
    ///  - own the screen flow (main menu / collection / duel)
    ///
    /// Attach this component to a GameObject in Assets/Scenes/Main.unity and press Play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        public static GameBootstrapper Instance { get; private set; }

        [Header("Bootstrap")]
        [SerializeField] private bool dontDestroyOnLoad = true;
        [SerializeField] private bool createSceneServices = true;

        [Header("Logging")]
        [SerializeField] private bool verboseLogging = true;

        public GameConfig Config { get; private set; }
        public CardDatabase Cards { get; private set; }
        public GameState State { get; private set; }

        public event Action StateChanged;
        public event Action<GameState> DuelStarted;
        public event Action<GameState> DuelEnded;

        private Transform uiRoot;
        private GameObject currentScreenObject;
        private IGameScreen currentScreen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[NeonHarborDuels] Duplicate GameBootstrapper detected; destroying the extra instance.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
            }

            Config = ScriptableObject.CreateInstance<GameConfig>();
            Cards = CardDatabase.CreateStarterSet();
            State = null;

            if (createSceneServices)
            {
                EnsureCamera();
                EnsureLight();
            }

            Canvas canvas = EnsureCanvas();
            EnsureEventSystem();

            uiRoot = new GameObject("UIRoot", typeof(RectTransform)).transform;
            uiRoot.SetParent(canvas.transform, false);

            RectTransform uiRect = uiRoot.GetComponent<RectTransform>();
            uiRect.anchorMin = Vector2.zero;
            uiRect.anchorMax = Vector2.one;
            uiRect.offsetMin = Vector2.zero;
            uiRect.offsetMax = Vector2.zero;

            Log($"bootstrapped v{Config.Version} · {Cards.Count} cards loaded.");
            ShowMainMenu();
        }

        // ---------------------------------------------------------------- screens

        public void ShowDuelWorld()
        {
            SacredRpg.Boot();
            ShowScreen("DuelWorld", Color.clear, root =>
            {
                var screen = root.gameObject.AddComponent<NeonHarbor.Crown.CrownCampaign>();
                screen.Init(this);
                return screen;
            });
        }

        /// <summary>Enter Duel World machine 1: you become Yugi Muto and walk through episode one.</summary>
        public void ShowYugiWorld()
        {
            SacredRpg.Boot();
            ShowScreen("YugiWorld", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new NeonHarbor.Series.YugiWorldScreen(this, root));
            Log("entered Duel World machine 1 as Yugi Muto.");
        }

        /// <summary>Enter a script-driven series world: machine 2 is Jaden Yuki's Duel Academy RPG.</summary>
        public void ShowSeriesWorld(int machine)
        {
            SacredRpg.Boot();
            ShowScreen("SeriesWorld" + machine, new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new NeonHarbor.Series.SeriesWorldScreen(this, root, machine));
            Log("entered Duel World machine " + machine + ".");
        }

        public void ShowMainMenu()
        {
            ShowScreen("MainMenu", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new MainMenuUI(this, root));
            Log("main menu shown.");
        }

        /// <summary>Start menu: resume Duel World from the last saved checkpoint.</summary>
        public void ContinueGame() => ShowDuelWorld();

        /// <summary>Start menu: erase progress and begin Duel World from the invitation.</summary>
        public void NewGame()
        {
            SaveData.Current.ResetForNewGame();
            OverworldState.MapId = OverworldState.DefaultMap;
            OverworldState.X = 20;
            OverworldState.Y = 13;
            OverworldState.HasPosition = false;
            SacredRpg.Boot();
            SacredRpg.EnsureSave(); // reseed the starter collection/deck after the wipe
            NeonHarbor.Series.YugiWorldScreen.ResetVisit();
            ShowDuelWorld();
            Log("new game started.");
        }

        /// <summary>Resolves a native deck path from data files: absolute, project root, Assets or StreamingAssets.</summary>
        static string ResolveNativeDeck(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (File.Exists(path)) return Path.GetFullPath(path);
            string root = Path.GetDirectoryName(Application.dataPath) ?? Application.dataPath;
            foreach (var candidate in new[]
            {
                Path.Combine(root, path),
                Path.Combine(Application.dataPath, path),
                Path.Combine(Application.streamingAssetsPath, path),
            })
                if (File.Exists(candidate)) return Path.GetFullPath(candidate);
            Debug.LogWarning("[NeonHarborDuels] native deck not found: " + path);
            return null;
        }

        public void ShowCollection()
        {
            ShowScreen("Collection", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new CollectionUI(this, root));
            Log("collection shown.");
        }

        public void StartDuel()
        {
            State = GameState.CreateNew(Config, Cards);
            ShowScreen("Duel", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new DuelUI(this, root));
            DuelStarted?.Invoke(State);
            Log("duel started.");
        }

        /// <summary>
        /// Starts a Sacred Cards duel: the self-contained modern-rules engine against the built-in AI.
        /// </summary>
        public void StartSacredDuel()
        {
            ShowScreen("SacredDuel", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new SacredDuelScreen(this, root));
            Log("sacred duel started.");
        }

        /// <summary>The harbor overworld: the game opens here.</summary>
        public void ShowOverworld()
        {
            SacredRpg.Boot();
            ShowScreen("Overworld", new Color(0.03f, 0.06f, 0.09f, 1f),
                screenRoot => new OverworldScreen(this, screenRoot));
            Log("overworld shown.");
        }

        /// <summary>Sacred RPG hub: roster, shop, deck editor and save.</summary>
        public void ShowSacredRpg()
        {
            SacredRpg.Boot();
            ShowScreen("SacredRpg", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new SacredRpgScreen(this, root));
            Log("sacred rpg shown.");
        }

        /// <summary>Starts an RPG duel against one opponent, then applies the reward and returns to the hub.</summary>
        public void StartSacredRpgDuel(SacredOpponent opp)
        {
            StartSacredRpgDuel(opp, null);
        }

        /// <summary>Same as above, but returns to <paramref name="after"/> instead of the RPG hub.</summary>
        public void StartSacredRpgDuel(SacredOpponent opp, Action after)
        {
            StartCampaignDuel(opp, won => { if (after != null) after(); else ShowSacredRpg(); });
        }

        public void StartCampaignDuel(SacredOpponent opp, Action<bool> after, string actor = null, bool concordance = false, SacredOpponent loan = null, string avatar = null, Action cancel = null, string playerName = null)
        {
            if (opp == null) return;
            SacredRpg.Boot();

            void Complete(bool win)
            {
                var save = SaveData.Current;
                if (win && avatar == null)
                {
                    save.money += opp.rewardMoney;
                    if (opp.rewardCards != null)
                        foreach (int c in opp.rewardCards) save.AddCard((uint)c,1);
                    save.SetFlag(SacredRpg.WinFlag(opp));
                    save.Save();
                }
                after(win);
            }

            string nativeOpponent = ResolveNativeDeck(opp.nativeDeck);
            uint[] codes = Array.Empty<uint>();
            bool playerNative = loan == null && NicoStarter.TryNative(SaveData.Current.deck, out codes);
            bool nativeDuel = loan == null && (playerNative || nativeOpponent != null);
            if (nativeDuel && !playerNative)
            {
                // The opponent has a real-rules deck: duel natively, using the starter if the
                // player's own deck is not made of native-compatible cards.
                if (DeckListFile.TryLoadStarterDeckPegasus(out var starter, out _)) codes = starter;
                else nativeDuel = false;
            }
            if (nativeDuel)
            {
                var duel = FindObjectOfType<DuelDebugView>();
                if (duel == null) { Debug.LogError("Missing campaign duel view."); if (cancel != null) cancel(); else Complete(false); return; }
                var events = EventSystem.current;
                bool restore = events != null && events.enabled;
                if (restore) events.enabled = false;
                if (currentScreenObject != null) currentScreenObject.SetActive(false);
                void Return(int winner)
                {
                    if (restore && events != null) events.enabled = true;
                    if (currentScreenObject != null) currentScreenObject.SetActive(true);
                    if (winner < 0 && cancel != null) cancel();
                    else Complete(winner == 0);
                }
                // A generic executor ("Test" = DoEverythingExecutor) plays any deck list; the
                // archetype-specific ones only act on the cards they know.
                string botExecutor = nativeOpponent != null ? "Test" : "BE2025";
                try { duel.Begin(codes,Array.Empty<uint>(),opp.displayName,botExecutor,Return,concordance,nativeOpponent); }
                catch (Exception e) { Debug.LogException(e); Return(-1); }
                return;
            }

            int[] main = loan?.mainDeck ?? SacredRpg.BuildMainDeck();
            int[] extra = loan?.extraDeck ?? SacredRpg.BuildExtraDeck();
            ShowScreen("SacredDuel", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new SacredDuelScreen(this, root, main, extra,
                    opp.mainDeck ?? Array.Empty<int>(), opp.extraDeck ?? Array.Empty<int>(),
                    opp.displayName, actor == null ? "Back to Hub" : "Withdraw",
                    Complete, actor, concordance, avatar, cancel, playerName));
            Log("sacred rpg duel vs " + opp.displayName + ".");
        }

        public void ShowSacredShop()
        {
            SacredRpg.Boot();
            ShowScreen("SacredShop", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new SacredShopScreen(this, root, SacredRpg.Shop));
            Log("sacred shop shown.");
        }

        public void ShowSacredDeck()
        {
            SacredRpg.Boot();
            ShowScreen("SacredDeck", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new SacredDeckScreen(this, root));
            Log("sacred deck editor shown.");
        }

        public void PlayCard(int handIndex)
        {
            if (State == null) return;

            if (State.PlayCard(handIndex))
            {
                Log($"played card at index {handIndex}.");
                StateChanged?.Invoke();
            }
            else
            {
                Log("cannot play that card right now.");
            }
        }

        public void EndTurn()
        {
            if (State == null) return;

            State.EndTurn(Config);
            Log("turn ended.");
            StateChanged?.Invoke();

            if (State.IsOver)
            {
                DuelEnded?.Invoke(State);
            }
        }

        public void Quit()
        {
            Log("quit requested.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------- scene services

        private void EnsureCamera()
        {
            if (Camera.main != null) return;

            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 1f, -10f);

            Camera camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.03f, 0.07f, 1f);

            Log("created Main Camera.");
        }

        private void EnsureLight()
        {
            if (FindObjectOfType<Light>() != null) return;

            var go = new GameObject("Directional Light", typeof(Light));
            Light light = go.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.85f, 0.92f, 1f);
            light.intensity = 1f;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Log("created Directional Light.");
        }

        private Canvas EnsureCanvas()
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null) return canvas;

            var go = new GameObject("Main Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);

            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Log("created Main Canvas.");
            return canvas;
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            go.transform.SetParent(transform, false);

            Log("created EventSystem.");
        }

        // -------------------------------------------------------------- helpers

        private void CloseScreen()
        {
            if (currentScreen != null)
            {
                currentScreen.Shutdown();
                currentScreen = null;
            }

            if (currentScreenObject != null)
            {
                UnityEngine.Object.Destroy(currentScreenObject);
                currentScreenObject = null;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal bool JumpForPlaytest(int machine,int episode)
        {
            if(!NeonHarbor.DebugTools.DeckDebugAccess.Enabled || SaveData.Current.ReadOnly ||
                Resources.Load<TextAsset>($"Series/Scripts/{machine}_{episode}")==null) return false;
            CloseScreen();
            if(!NeonHarbor.Crown.Simulation.SeekEpisode(SaveData.Current,machine,episode)) return false;
            NeonHarbor.Series.YugiWorldScreen.ResetVisit();
            SacredRpg.Boot();
            SacredRpg.EnsureSave();
            SaveData.Current.Save();
            if(machine==1 && episode==1) ShowYugiWorld();
            else ShowSeriesWorld(machine);
            return true;
        }
#endif

        private void ShowScreen(string name, Color background, Func<Transform, IGameScreen> build)
        {
            CloseScreen();
            currentScreenObject = UIFactory.CreatePanel(uiRoot, name, background);
            currentScreen = build(currentScreenObject.transform);
        }

        private void Log(string message)
        {
            if (verboseLogging)
            {
                Debug.Log($"[NeonHarborDuels] {message}");
            }
        }
    }
}
