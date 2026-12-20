using System;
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

        public void ShowCrown()
        {
            SacredRpg.Boot();
            ShowScreen("CrownOfMemory", Color.clear, root =>
            {
                var screen = root.gameObject.AddComponent<NeonHarbor.Crown.CrownCampaign>();
                screen.Init(this);
                return screen;
            });
        }

        public void ShowMainMenu()
        {
            ShowScreen("MainMenu", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new MainMenuUI(this, root));
            Log("main menu shown.");
        }

        /// <summary>Start menu: resume the Crown campaign from the last saved checkpoint.</summary>
        public void ContinueGame() => ShowCrown();

        /// <summary>Start menu: erase progress and begin the Crown campaign from the first room.</summary>
        public void NewGame()
        {
            SaveData.Current.ResetForNewGame();
            OverworldState.MapId = OverworldState.DefaultMap;
            OverworldState.X = 20;
            OverworldState.Y = 13;
            OverworldState.HasPosition = false;
            SacredRpg.Boot();
            SacredRpg.EnsureSave(); // reseed the starter collection/deck after the wipe
            NeonHarbor.Crown.CrownCampaign.ClearArrival();
            ShowCrown();
            Log("new game started.");
        }

        /// <summary>Start menu: play a real-rules ocgcore duel with the Starter Deck: Pegasus preset.</summary>
        public void StartPegasusDuel()
        {
            var duel = FindObjectOfType<DuelDebugView>();
            if (duel == null) { Log("duel view is not available."); return; }
            if (!DeckListFile.TryLoadStarterDeckPegasus(out var main, out var extra)) { Log("Starter Deck: Pegasus not found."); return; }

            var events = EventSystem.current;
            if (events != null) events.enabled = false; // keep the menu behind the duel inert
            try
            {
                duel.Begin(main, extra, "Harbor Bot", "BE2025", winner =>
                {
                    if (events != null) events.enabled = true;
                    ShowMainMenu();
                });
            }
            catch (Exception e)
            {
                if (events != null) events.enabled = true;
                Log("duel failed to start: " + e.Message);
            }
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

        public void StartCampaignDuel(SacredOpponent opp, Action<bool> after, string actor = null, bool concordance = false, SacredOpponent loan = null, string avatar = null)
        {
            if (opp == null) return;
            SacredRpg.Boot();

            int[] main = loan?.mainDeck ?? SacredRpg.BuildMainDeck();
            int[] extra = loan?.extraDeck ?? SacredRpg.BuildExtraDeck();

            ShowScreen("SacredDuel", new Color(0.02f, 0.03f, 0.07f, 0.96f),
                root => new SacredDuelScreen(this, root, main, extra,
                    opp.mainDeck != null ? opp.mainDeck : new int[0],
                    opp.extraDeck != null ? opp.extraDeck : new int[0],
                    opp.displayName, actor == null ? "Back to Hub" : "Withdraw", win =>
                    {
                        var save = SaveData.Current;
                        if (win && avatar == null)
                        {
                            save.money += opp.rewardMoney;
                            if (opp.rewardCards != null)
                                foreach (int c in opp.rewardCards) save.AddCard((uint)c, 1);
                            save.SetFlag(SacredRpg.WinFlag(opp));
                            save.Save();
                        }
                        after(win);
                    }, actor, concordance, avatar));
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

        private void ShowScreen(string name, Color background, Func<Transform, IGameScreen> build)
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

