using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DuelPlayback = NeonHarbor.Duel.DuelPlayback;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Sacred
{
    /// <summary>
    /// Playable Sacred Cards duel screen: modern rules engine on one side, a greedy AI on the other.
    /// The screen owns the engine, renders zones/hand/log, and routes human input back into the engine.
    /// </summary>
    public sealed class SacredDuelScreen : IGameScreen
    {
        const int Human = 0;
        const int Ai = 1;

        readonly GameBootstrapper game;
        readonly Transform root;
        readonly CardCodex codex;
        readonly DuelEngine engine;
        readonly DuelAi ai;

        readonly int[] playerMain, playerExtra, aiMain, aiExtra;
        readonly string opponentName, playerName;
        readonly Action cancel;
        readonly string menuLabel;
        readonly bool isRpg;
        Action<bool> onEnd;
        bool endFired;

        readonly Text phaseText;
        readonly Text turnText;
        readonly Text logText;
        readonly Text playerLpText;
        readonly Text oppLpText;
        readonly Text playerDeckText;
        readonly Text oppDeckText;
        readonly Text resultText;
        readonly Button releaseButton;
        readonly Button nextPhaseButton;
        readonly Button menuButton;
        readonly Button extraDeckButton;
        readonly Button resultButton;
        readonly RawImage oppPortrait;
        readonly RawImage playerPortrait;

        readonly GameObject handPanel;
        readonly GameObject contextPanel;
        readonly GameObject promptPanel;
        readonly GameObject logPanel;

        readonly List<Button> playerMonsterButtons = new List<Button>();
        readonly List<Button> playerSpellButtons = new List<Button>();
        readonly List<Button> oppMonsterButtons = new List<Button>();
        readonly List<Button> oppSpellButtons = new List<Button>();
        readonly List<Button> handButtons = new List<Button>();
        readonly List<RawImage> handArt = new List<RawImage>();
        readonly List<Text> contextLabels = new List<Text>();
        readonly List<Button> contextButtons = new List<Button>();
        readonly List<Text> promptLabels = new List<Text>();
        readonly List<Button> promptButtons = new List<Button>();

        readonly List<string> logLines = new List<string>();

        int selectedHand = -1;
        int attackFromZone = -1;
        bool aiPlanned;
        bool loopStarted;
        bool shutdown;
        Coroutine loop;
        DuelPrompt shownPrompt;
        int extraIndex = -1;
        readonly HashSet<int> pickedMaterials = new HashSet<int>();

        public SacredDuelScreen(GameBootstrapper game, Transform root)
            : this(game, root, SacredDecks.PlayerMain, SacredDecks.PlayerExtra,
                   SacredDecks.AiMain, SacredDecks.AiExtra, "Opponent", "Main Menu", null)
        {
        }

        /// <summary>
        /// Creates a duel. The RPG mode passes its own deck lists, an opponent name, a menu label and an
        /// end callback; the standalone mode uses the default decks.
        /// </summary>
        public SacredDuelScreen(GameBootstrapper game, Transform root, int[] playerMain, int[] playerExtra,
            int[] aiMain, int[] aiExtra, string opponentName, string menuLabel, Action<bool> onEnd, string actor = null, bool concordance = false, string avatar = null, Action cancel = null, string playerName = null)
        {
            this.game = game;
            this.root = root;
            this.playerMain = playerMain != null ? playerMain : SacredDecks.PlayerMain;
            this.playerExtra = playerExtra != null ? playerExtra : SacredDecks.PlayerExtra;
            this.aiMain = aiMain != null ? aiMain : SacredDecks.AiMain;
            this.aiExtra = aiExtra != null ? aiExtra : SacredDecks.AiExtra;
            this.opponentName = string.IsNullOrEmpty(opponentName) ? "Opponent" : opponentName;
            this.menuLabel = string.IsNullOrEmpty(menuLabel) ? "Main Menu" : menuLabel;
            this.onEnd = onEnd;
            this.cancel = cancel;
            this.playerName = playerName ?? "You";
            isRpg = onEnd != null;

            CreateFieldArt();
            Plaque("PlayerPlate",-730,-444,432,142);
            Plaque("OpponentPlate",730,444,432,142);
            Plaque("TurnPlate",0,0,172,102);
            oppPortrait = CreateRaw(root, "OppPortrait", actor == null ? SpriteLibrary.Portrait(PortraitKey(this.opponentName)) :
                actor is "Kaiba" or "Joey" or "Tea" or "Grandpa" ? NeonHarbor.Series.RpgArt.Character(actor) : Resources.Load<Texture2D>("Crown/Actors/"+actor),
                new Vector2(110f, 110f), new Vector2(582f, 444f));
            playerPortrait = CreateRaw(root, "PlayerPortrait", actor == null ? SpriteLibrary.Portrait("player") : (avatar is "Yugi" or "Jaden" or "Tea" or "Joey" or "Kaiba" or "Grandpa" || (avatar != null && avatar.StartsWith("@"))
                    ? NeonHarbor.Series.RpgArt.Character(avatar)
                    : Resources.Load<Texture2D>("Crown/Actors/"+(avatar ?? "nico"))),
                new Vector2(110f, 110f), new Vector2(-876f, -444f));

            if (actor == "no_portrait") oppPortrait.enabled = false;
            if (avatar == "no_portrait") playerPortrait.enabled = false;
            codex = CardCodex.Load();
            engine = new DuelEngine(codex);
            ai = new DuelAi(Ai, seed: Guid.NewGuid().GetHashCode());

            engine.LoadDeck(Human, this.playerMain, this.playerExtra);
            engine.LoadDeck(Ai, this.aiMain, this.aiExtra);
            engine.Log += OnLog;
            engine.CardPlayed += QueuePlay;
            engine.CardDrawn += (side,card)=>QueueFlight(side,card,-1,side==Ai,Travel.Draw);
            engine.Piled += (side,card,pile)=>QueueFlight(side,card,-1,false,
                pile==engine.Sides[side].Grave ? Travel.Grave :
                pile==engine.Sides[side].Extra ? Travel.Extra : Travel.Banished);
            engine.Changed += Refresh;
            engine.Prompt += _ => Refresh();

            var ice = new Color(.52f,.94f,1f);
            var amber = new Color(1f,.81f,.51f);
            phaseText = Caption("Phase",0,17,164,40,25,amber);
            turnText = Caption("Turn",0,-19,164,32,17,ice);
            playerLpText = Caption("PlayerLp",-670,-423,294,57,29,ice);
            oppLpText = Caption("OppLp",790,465,294,57,29,amber);
            playerDeckText = Caption("PlayerDeck",-670,-473,294,38,17,Color.white);
            oppDeckText = Caption("OppDeck",790,415,294,38,17,Color.white);

            nextPhaseButton = MakeButton("NextPhase", "Next Phase", new Vector2(220f, 60f), new Vector2(775f, 100f), () => OnNextPhase());
            menuButton = MakeButton("Menu", menuLabel, new Vector2(180f, 50f), new Vector2(-810f, 445f),
                () => { if (isRpg) Finish(); else game.ShowMainMenu(); });
            extraDeckButton = MakeButton("ExtraDeck", "Extra Deck", new Vector2(190f, 50f), new Vector2(-810f, -40f), () => ShowExtraList());

            logPanel = UIFactory.CreatePanel(root, "LogPanel", new Color(0.02f, 0.04f, 0.08f, 0.9f),
                new Vector2(0.81f, 0.08f), new Vector2(0.988f, 0.55f), Vector2.zero, Vector2.zero);
            logText = UIFactory.CreateLabel(logPanel.transform, "LogText", "", 18, new Color(0.85f, 0.9f, 1f),
                TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -12f));

            handPanel = UIFactory.CreatePanel(root, "HandPanel", Color.clear,
                new Vector2(0.02f, 0.02f), new Vector2(0.75f, 0.16f), Vector2.zero, Vector2.zero);

            handPanel.GetComponent<Image>().raycastTarget = false;
            BuildField();
            BuildPiles();

            contextPanel = UIFactory.CreatePanel(root, "ContextPanel", new Color(0.06f, 0.1f, 0.18f, 0.98f),
                new Vector2(0.22f, 0.2f), new Vector2(0.78f, 0.8f), Vector2.zero, Vector2.zero);
            contextPanel.SetActive(false);

            promptPanel = UIFactory.CreatePanel(root, "PromptPanel", new Color(0.1f, 0.06f, 0.14f, 0.98f),
                new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.7f), Vector2.zero, Vector2.zero);
            promptPanel.SetActive(false);

            resultText = UIFactory.CreateLabel(root, "Result", "", 40, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.25f, 0.4f), new Vector2(0.75f, 0.6f),
                Vector2.zero, Vector2.zero);
            resultText.gameObject.SetActive(false);
            resultButton = MakeButton("Continue", "Continue", new Vector2(280f, 64f), new Vector2(0f, -130f),
                () => { if (isRpg) Finish(); else game.ShowMainMenu(); });
            resultButton.gameObject.SetActive(false);

            if (concordance)
            {
                engine.BeginConcordance();
                releaseButton = MakeButton("Return", "Return memory", new Vector2(290f,64f),
                    new Vector2(-745f,80f), engine.ReleaseMemory);
            }
            openingShield=UIFactory.CreatePanel(root,"TurnOrder",new Color(0,0,0,.58f));
            contextPanel.transform.SetAsLastSibling();
            ShowOpening();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(DebugTools.DeckDebugAccess.Enabled) DebugTools.DeckDebugMode.ActiveDuel=this;
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void WinForPlaytest()
        {
            if(!DebugTools.DeckDebugAccess.Enabled || shutdown || endFired) return;
            engine.Winner=Human;
            engine.GameOver=true;
            if(isRpg) Finish();
            else
            {
                DebugTools.DeckDebugMode.ActiveDuel=null;
                openingShield.SetActive(false);
                contextPanel.SetActive(false);
                promptPanel.SetActive(false);
                Refresh();
            }
        }
#endif

        readonly GameObject openingShield;
        readonly NeonHarbor.Duel.OpeningThrow opening=new NeonHarbor.Duel.OpeningThrow();
        void ShowOpening()
        {
            var labels=new List<string>{"Rock / Paper / Scissors     "+opening.Result};
            var actions=new List<Action>{null};
            if (opening.Winner<0)
            {
                for (int i=0;i<3;i++)
                {
                    int choice=i;
                    labels.Add(NeonHarbor.Duel.OpeningThrow.Hands[i]);
                    actions.Add(()=> { opening.Play(choice); ShowOpening(); });
                }
            }
            else if (opening.Winner==Human)
            {
                labels.Add("Go first"); actions.Add(()=>Deal(Human));
                labels.Add("Go second"); actions.Add(()=>Deal(Ai));
            }
            else
            {
                labels.Add("Start duel"); actions.Add(()=>Deal(opening.BotFirst ? Ai : Human));
            }
            ShowContext(labels,actions);
        }

        void Deal(int first)
        {
            openingShield.SetActive(false);
            contextPanel.transform.SetSiblingIndex(promptPanel.transform.GetSiblingIndex());
            RenderPiles();
            engine.Start(first);
            StartLoop();
            Refresh();
        }

        // ------------------------------------------------------------ construction

        void BuildField()
        {
            const float slotW = 136f, slotH = 136f, gap = 44f;
            float rowWidth = 5f * slotW + 4f * gap;
            float x0 = (slotW - rowWidth) * 0.5f;

            for (int i = 0; i < DuelEngine.MonsterSlots; i++)
            {
                int z = i;
                float x = x0 + (i == 5 ? 1 : i) * (slotW + gap);
                oppMonsterButtons.Add(MakeSlot("OppMonster" + i, new Vector2(slotW, slotH), new Vector2(-x, i == 5 ? 0f : 145f), () => OnOppMonsterClicked(z)));
                playerMonsterButtons.Add(MakeSlot("PlayerMonster" + i, new Vector2(slotW, slotH), new Vector2(x, i == 5 ? 0f : -145f), () => OnPlayerMonsterClicked(z)));
            }
            for (int i = 0; i < DuelEngine.SpellSlots; i++)
            {
                int z = i;
                float x = x0 + (i == 5 ? 1 : i) * (slotW + gap);
                oppSpellButtons.Add(MakeSlot("OppSpell" + i, new Vector2(slotW, slotH), new Vector2(-x, 290f), () => InspectOpponent(engine.Sides[Ai].Spells[z])));
                playerSpellButtons.Add(MakeSlot("PlayerSpell" + i, new Vector2(slotW, slotH), new Vector2(x, -290f), () => OnPlayerSpellClicked(z)));
            }

            MakeButton("Swing", "Pendulum", new Vector2(190f,50f), new Vector2(-830f,-105f),
                () => ShowSwing(new List<DuelCard>()));
        }

        void ShowSwing(List<DuelCard> selected)
        {
            var field = engine.Sides[Human];
            var pool = new List<DuelCard>(field.Extra);
            pool.AddRange(field.Hand);
            var labels = new List<string> { "Pendulum  /  Select monsters between your scales" };
            var actions = new List<Action> { null };
            foreach (var c in pool)
            {
                if (!engine.CanSwing(Human,c)) continue;
                labels.Add((selected.Contains(c) ? "[+] " : "") + c.Def.name + (field.Extra.Contains(c) ? " (Extra)" : ""));
                actions.Add(() => {
                    if (!selected.Remove(c)) selected.Add(c);
                    ShowSwing(selected);
                });
            }
            if (selected.Count > 0)
            {
                labels.Add("Summon " + selected.Count);
                actions.Add(() => engine.Swing(Human,selected));
            }
            labels.Add(labels.Count == 1 ? "No eligible monsters / Close" : "Cancel");
            actions.Add(null);
            ShowContext(labels,actions);
        }

        void Plaque(string name,float x,float y,float w,float h)
        {
            var center = new Vector2(.5f,.5f);
            var pos = new Vector2(x,y);
            var half = new Vector2(w,h)*.5f;
            UIFactory.CreatePanel(root,name,new Color(.03f,.075f,.11f,.94f),center,center,pos-half,pos+half);
            UIFactory.CreatePanel(root,name+"Trim",new Color(.95f,.78f,.46f),center,center,
                pos+new Vector2(-half.x,half.y-3),pos+half);
        }

        Text Caption(string name,float x,float y,float w,float h,int size,Color color)
        {
            var center = new Vector2(.5f,.5f);
            var pos = new Vector2(x,y);
            var half = new Vector2(w,h)*.5f;
            var label = UIFactory.CreateLabel(root,name,"",size,color,TextAnchor.MiddleCenter,center,center,pos-half,pos+half);
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 12;
            label.fontStyle = FontStyle.Bold;
            return label;
        }

        readonly Dictionary<Button,RawImage> faces = new Dictionary<Button,RawImage>();

        Button MakeSlot(string name, Vector2 size, Vector2 pos, Action onClick)
        {
            var button = UIFactory.CreateButton(root, name, "", size, pos, onClick);
            var label = button.GetComponentInChildren<Text>();
            button.GetComponent<Image>().color = Color.clear;
            CreateRaw(button.transform,"Socket",SunCourt.Stone,size,Vector2.zero);
            faces[button] = CreateRaw(button.transform,"Face",null,new Vector2(80,112),new Vector2(0,9));
            label.transform.SetAsLastSibling();
            label.fontSize = 16;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 11;
            label.resizeTextMaxSize = 16;
            label.gameObject.AddComponent<Outline>().effectColor = Color.black;
            return button;
        }

        Button MakeButton(string name, string label, Vector2 size, Vector2 pos, Action onClick)
        {
            Transform parent = root;
            if (name.StartsWith("Prompt")) parent = promptPanel.transform;
            if (name.StartsWith("Context") || name.StartsWith("Mat") || name == "SummonExtra" || name == "CancelExtra")
                parent = contextPanel.transform;
            return UIFactory.CreateButton(parent, name, label, size, pos, onClick);
        }

        /// <summary>Paints the generated harbor backdrop behind every widget on the duel screen.</summary>
        void CreateFieldArt()
        {
            var go = new GameObject("FieldArt", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(root, false);
            go.transform.SetAsFirstSibling();

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            RawImage raw = go.GetComponent<RawImage>();
            raw.texture = SunCourt.Court ? SunCourt.Court : SpriteLibrary.Field();
            raw.color = Color.white;
            raw.raycastTarget = false;
        }

        /// <summary>Centred <see cref="RawImage"/> used for the portraits and the card art.</summary>
        RawImage CreateRaw(Transform parent, string name, Texture2D texture, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;

            RawImage raw = go.GetComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            return raw;
        }

        /// <summary>Maps a display name onto a generated portrait key.</summary>
        internal static string PortraitKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return "player";
            if (name.IndexOf("Ines", StringComparison.OrdinalIgnoreCase) >= 0) return "ines";
            if (name.IndexOf("Ferryman", StringComparison.OrdinalIgnoreCase) >= 0) return "ferryman";
            if (name.IndexOf("Sable", StringComparison.OrdinalIgnoreCase) >= 0) return "sable";
            if (name.IndexOf("Voss", StringComparison.OrdinalIgnoreCase) >= 0) return "voss";
            if (name.IndexOf("Ro", StringComparison.OrdinalIgnoreCase) >= 0) return "ro";
            return "player";
        }

        Text MakeText(Transform parent, string name, string text, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            return UIFactory.CreateLabel(parent, name, text, size, color, TextAnchor.MiddleCenter, anchorMin, anchorMax, offsetMin, offsetMax);
        }

        void StartLoop()
        {
            if (loopStarted) return;
            loopStarted = true;
            loop = game.StartCoroutine(RunLoop());
        }

        readonly List<DuelCard> shownHand = new List<DuelCard>();
        readonly List<DuelCard> shownRival = new List<DuelCard>();
        readonly List<RawImage> rivalBacks = new List<RawImage>();
        enum Travel { Play, Draw, Grave, Banished, Extra }
        readonly Queue<(int side,DuelCard card,int zone,bool hidden,bool defense,bool monster,Travel kind)> plays = new();
        readonly Dictionary<(int,Travel),(RawImage face,Text label,string title)> piles=new();
        readonly Dictionary<DuelCard,Vector2> origins=new();
        readonly Dictionary<DuelCard,Button> fieldSources=new();

        static Vector2 PilePoint(int side,Travel kind)
        {
            int dir=side==Human ? 1 : -1;
            bool left=kind==Travel.Extra || kind==Travel.Banished;
            return new Vector2(dir*(left ? -520 : 520),dir*(kind==Travel.Extra || kind==Travel.Draw ? -290 : -145));
        }

        void BuildPiles()
        {
            for (int side=0;side<2;side++)
            foreach (var kind in new[]{Travel.Draw,Travel.Extra,Travel.Grave,Travel.Banished})
            {
                var center=PilePoint(side,kind);
                string title=kind==Travel.Draw ? "DECK" : kind==Travel.Grave ? "GY" : kind.ToString().ToUpperInvariant();
                CreateRaw(root,title+" Base",SunCourt.Stone,new Vector2(109,124),center);
                var face=CreateRaw(root,title,null,new Vector2(72,102),center);
                var label=Caption(title+" Count",center.x,center.y-60,136,24,18,
                    side==Human ? new Color(.72f,1,1) : new Color(1,.87f,.62f));
                label.gameObject.AddComponent<Outline>().effectColor=Color.black;
                piles[(side,kind)]=(face,label,title);
            }
            RenderPiles();
        }

        static Texture2D Artwork(DuelCard card) => LocalLibrary.Available(card.Def.id)
            ? LocalLibrary.Picture(card.Def.id-1000000000) : SpriteLibrary.Card(card.Def.id);

        void RenderPiles()
        {
            origins.Clear();
            foreach (var pair in piles)
            {
                var (side,kind)=pair.Key;
                var f=engine.Sides[side];
                var list=kind==Travel.Draw ? f.Deck : kind==Travel.Grave ? f.Grave :
                    kind==Travel.Extra ? f.Extra : f.Banished;
                var (face,label,title)=pair.Value;
                label.text=title+"  "+list.Count;
                face.enabled=list.Count>0;
                if (list.Count==0) continue;
                var card=list[list.Count-1];
                face.texture=kind==Travel.Draw || (kind==Travel.Extra && !card.FaceUp) ? SunCourt.Back : Artwork(card);
                if (kind!=Travel.Draw)
                    foreach (var item in list) origins[item]=PilePoint(side,kind);
            }
        }

        static Vector2 HandPoint(bool own,int i,int count) =>
            new Vector2((i-(count-1)*.5f)*Mathf.Min(own ? 130 : 102,810f/Mathf.Max(1,count-1)),own ? -450 : 450);

        bool animating;
        int revision;
        float nextDecision;
        GameObject inputShield;
        RawImage flight;

        void RenderRivalHand(List<DuelCard> hand)
        {
            while (rivalBacks.Count<hand.Count)
            {
                var back=CreateRaw(root,"RivalBack",SunCourt.Back,new Vector2(94,132),Vector2.zero);
                back.transform.SetSiblingIndex(contextPanel.transform.GetSiblingIndex());
                rivalBacks.Add(back);
            }
            for (int i=0;i<rivalBacks.Count;i++)
            {
                rivalBacks[i].gameObject.SetActive(i<hand.Count);
                if (i<hand.Count) rivalBacks[i].rectTransform.anchoredPosition=
                    HandPoint(false,i,hand.Count);
            }
        }

        void QueuePlay(int side,DuelCard card,int zone,bool hidden) =>
            QueueFlight(side,card,zone,hidden,Travel.Play);

        void QueueFlight(int side,DuelCard card,int zone,bool hidden,Travel kind)
        {
            bool monster=zone>=0 && engine.Sides[side].Monsters[zone]==card;
            plays.Enqueue((side,card,zone,hidden,card.DefensePosition,monster,kind));
            if (!inputShield)
            {
                inputShield=UIFactory.CreatePanel(root,"CardFlight",Color.clear);
                flight=CreateRaw(inputShield.transform,"Card",null,new Vector2(80,112),Vector2.zero);
            }
            if (!animating) flight.enabled=false;
            inputShield.transform.SetAsLastSibling();
            inputShield.SetActive(true);
            promptPanel.SetActive(false);
            shownPrompt=null;
        }

        IEnumerator AnimatePlay()
        {
            animating=true;
            flight.enabled=true;
            var play=plays.Dequeue();
            var card=play.card;
            bool own=play.side==Human;
            int index=(own ? shownHand : shownRival).IndexOf(card);
            bool draw=play.kind==Travel.Draw;
            var shown=own ? shownHand : shownRival;
            Vector2 origin=PilePoint(play.side,Travel.Draw);
            if (!draw && fieldSources.TryGetValue(card,out var fieldButton))
            {
                origin=((RectTransform)fieldButton.transform).anchoredPosition+Vector2.up*9;
                faces[fieldButton].enabled=false;
                fieldButton.GetComponentInChildren<Text>().text="";
            }
            else if (!draw && origins.TryGetValue(card,out var point)) origin=point;
            else if (!draw && index>=0)
            {
                var source=own ? handButtons[index].transform : rivalBacks[index].transform;
                origin=((RectTransform)source).anchoredPosition;
                source.gameObject.SetActive(false);
            }
            bool monster=play.monster;
            var slots=monster ? (own ? playerMonsterButtons : oppMonsterButtons)
                              : (own ? playerSpellButtons : oppSpellButtons);
            Vector2 destination=play.zone<0 ? new Vector2(own ? -520 : 520,own ? -145 : 145)
                : ((RectTransform)slots[play.zone].transform).anchoredPosition+Vector2.up*9;
            if (draw) destination=HandPoint(own,shown.Count,shown.Count+1)+(own ? Vector2.up*20 : Vector2.zero);
            else if (play.kind!=Travel.Play) destination=PilePoint(play.side,play.kind);
            Texture2D art=play.hidden ? SunCourt.Back : Artwork(card);
            float duration=own ? DuelPlayback.PlayerFlight : DuelPlayback.RivalFlight;
            bool dealing=draw && engine.TurnNumber==1 && engine.Phase==Phase.Standby;
            if (draw) duration=dealing ? .24f : .52f;
            float start=Time.unscaledTime;
            while (true)
            {
                float t=Mathf.Clamp01((Time.unscaledTime-start)/duration);
                float ease=DuelPlayback.Ease(t), lift=DuelPlayback.Lift(t);
                if (draw)
                    for (int i=0;i<shown.Count;i++)
                    {
                        var item=own ? (RectTransform)handButtons[i].transform : rivalBacks[i].rectTransform;
                        item.anchoredPosition=Vector2.Lerp(HandPoint(own,i,shown.Count),HandPoint(own,i,shown.Count+1),ease);
                    }
                bool reveal=!play.hidden && (draw || (!own && index>=0) || origin==PilePoint(play.side,Travel.Extra));
                float flip=reveal ? Mathf.SmoothStep(0,1,(t-.19f)/.34f) : 1;
                flight.texture=flip<.5f || !art ? SunCourt.Back : art;
                var rect=flight.rectTransform;
                rect.anchoredPosition=Vector2.Lerp(origin,destination,ease)+Vector2.up*(42*lift);
                rect.localRotation=Quaternion.Euler(0,0,(play.defense && monster ? 90*ease : 0)+8*lift);
                float size=draw ? Mathf.Lerp(.91f,own ? 1f : 1.18f,ease)+.5f*lift :
                    Mathf.Lerp(1,play.kind==Travel.Play ? 1 : .91f,ease)+.5f*lift;
                rect.localScale=new Vector3(size*Mathf.Max(.035f,Mathf.Abs(Mathf.Cos(flip*Mathf.PI))),size,1);
                if (t>=1) break;
                yield return null;
            }
            fieldSources.Remove(card);
            if (!draw) origins[card]=destination;
            if (draw)
            {
                shown.Add(card);
                int remaining=0;
                foreach (var pending in plays)
                    if (pending.kind==Travel.Draw && pending.side==play.side) remaining++;
                var stack=piles[(play.side,Travel.Draw)];
                int left=engine.Sides[play.side].Deck.Count+remaining;
                stack.label.text="DECK  "+left;
                stack.face.enabled=left>0;
                if (own) RenderPlayerHand(shownHand);
                else RenderRivalHand(shownRival);
            }
            else if (play.kind!=Travel.Play)
            {
                var stack=piles[(play.side,play.kind)];
                stack.face.texture=art;
                stack.face.enabled=true;
            }
            yield return new WaitForSecondsRealtime(draw ? .055f : own ? .16f : .52f);
            flight.enabled=false;
            if (plays.Count==0) inputShield.SetActive(false);
            animating=false;
            Refresh();
            nextDecision=Time.unscaledTime+.25f;
        }

        IEnumerator RunLoop()
        {
            nextDecision=Time.unscaledTime+.55f;
            while (!shutdown)
            {
                if (plays.Count>0)
                {
                    yield return AnimatePlay();
                    continue;
                }
                if (Time.unscaledTime>=nextDecision && !engine.GameOver)
                {
                    // Skip empty AI probes without making the player wait for empty slots.
                    for (int n=0;n<64;n++)
                    {
                        bool planning=engine.TurnPlayer==Ai && engine.Pending==null;
                        int before=revision;
                        Drive();
                        if (!planning || revision!=before || plays.Count>0 || engine.Pending!=null ||
                            engine.GameOver || !ai.HasActions || engine.TurnPlayer!=Ai) break;
                    }
                    Refresh();
                    nextDecision=Time.unscaledTime+.85f;
                }
                yield return null;
            }
        }

        void Drive()
        {
            if (shutdown || engine.GameOver) return;

            if (engine.Pending != null)
            {
                if (engine.Pending.Player == Ai)
                {
                    engine.ResolvePrompt(ChooseAiResponse());
                }
                return;
            }

            if (engine.TurnPlayer == Ai)
            {
                if (!aiPlanned) { ai.Plan(engine); aiPlanned = true; }
                if (!ai.Step(engine)) { ai.Plan(engine); ai.Step(engine); }
            }
            else
            {
                aiPlanned = false;
            }
        }

        int ChooseAiResponse()
        {
            var p = engine.Pending;
            if (p == null || p.Options.Count == 0) return -1;
            // Use a trap or quick-play if it is available, otherwise pass.
            for (int i = 0; i < p.Options.Count; i++)
            {
                var c = p.Options[i].Card;
                if (c != null && c.Def.IsTrap) return i;
            }
            return 0;
        }

        // ------------------------------------------------------------ input

        void OnNextPhase()
        {
            if (engine.GameOver) return;
            if (engine.Pending != null) { engine.ResolvePrompt(-1); return; }
            engine.AdvancePhase();
            Refresh();
        }

        void OnPlayerMonsterClicked(int zone)
        {
            if (engine.GameOver || engine.Pending != null || engine.TurnPlayer != Human) return;
            var card = engine.Sides[Human].Monsters[zone];
            if (card == null) return;



            ShowMonsterActions(zone, card);
        }

        void OnPlayerSpellClicked(int zone)
        {
            if (engine.GameOver || engine.Pending != null || engine.TurnPlayer != Human) return;
            var card = engine.Sides[Human].Spells[zone];
            if (card == null) return;
            ShowSpellActions(zone, card);
        }

        void OnOppMonsterClicked(int zone)
        {
            if (attackFromZone<0) { InspectOpponent(engine.Sides[Ai].Monsters[zone]); return; }
            if (attackFromZone >= 0 && engine.Phase == Phase.Battle)
            {
                int from = attackFromZone;
                attackFromZone = -1;
                HideContext();
                engine.DeclareAttack(Human, from, zone);
                Refresh();
            }
        }

        void ShowAttackTargets(int fromZone)
        {
            var opp = engine.Sides[Ai];
            var labels = new List<string> { "Choose an attack target" };
            var actions = new List<Action> { null };
            if (opp.MonsterCount == 0) { labels.Add("Direct attack"); actions.Add(() => { engine.DeclareAttack(Human, fromZone, -1); }); }
            for (int i = 0; i < DuelEngine.MonsterSlots; i++)
            {
                var m = opp.Monsters[i];
                if (m == null) continue;
                int z = i;
                labels.Add(m.Set ? "Set monster / zone " + (z+1) : m.Def.name + " (" + engine.EffectiveAtk(Ai, m) + "/" + engine.EffectiveDef(Ai, m) + ")");
                actions.Add(() => { engine.DeclareAttack(Human, fromZone, z); });
            }
            labels.Add("Cancel");
            actions.Add(null);
            ShowContext(labels, actions);
        }

        void CheckCard(DuelCard card)
        {
            if (card==null) return;
            ShowContext(new List<string>{card.Def.name,"Close"},new List<Action>{null,null});
            var text=MakeText(contextPanel.transform,"Rules",card.Def.text ?? "",22,Color.white,
                new Vector2(.09f,.12f),new Vector2(.91f,.64f),Vector2.zero,Vector2.zero);
            text.alignment=TextAnchor.MiddleCenter;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.resizeTextForBestFit=true;
            contextLabels.Add(text);
        }

        void InspectOpponent(DuelCard card)
        {
            if (card!=null && card.FaceUp && !card.Set && engine.Pending==null && !engine.GameOver)
                CheckCard(card);
        }

        void ShowMonsterActions(int zone, DuelCard card)
        {
            var labels = new List<string> { card.Def.name, "Check card" };
            var actions = new List<Action> { null, ()=>CheckCard(card) };

            if (engine.CanAttack(Human,zone))
            {
                labels.Add("Attack");
                actions.Add(()=> { attackFromZone=zone; ShowAttackTargets(zone); });
            }
            if (engine.CanActivateMonster(Human,zone))
            {
                labels.Add("Activate effect");
                actions.Add(() => engine.ActivateMonster(Human,zone));
            }
            if (card.Set && !card.SummonedThisTurn && !card.PositionChangedThisTurn &&
                (engine.Phase==Phase.Main1 || engine.Phase==Phase.Main2))
            {
                labels.Add("Flip summon");
                actions.Add(() => engine.FlipSummon(Human, zone));
            }
            else if (engine.ChangePositionWouldWork(Human, zone))
            {
                labels.Add(card.DefensePosition ? "To attack position" : "To defense position");
                actions.Add(() => engine.ChangePosition(Human, zone));
            }
            labels.Add("Cancel");
            actions.Add(null);
            ShowContext(labels, actions);
        }

        void ShowSpellActions(int zone, DuelCard card)
        {
            var labels = new List<string> { card.Def.name, "Check card" };
            var actions = new List<Action> { null, ()=>CheckCard(card) };

            if (engine.CanActivateSet(Human,zone))
            {
                labels.Add("Activate");
                actions.Add(() => engine.ActivateSetCard(Human, zone));
            }
            labels.Add("Cancel");
            actions.Add(null);
            ShowContext(labels, actions);
        }

        void ShowHandActions(int handIndex)
        {
            var card = engine.Sides[Human].Hand[handIndex];
            var labels = new List<string> { card.Def.name, "Check card" };
            var actions = new List<Action> { null, ()=>CheckCard(card) };

            bool main=engine.Phase==Phase.Main1 || engine.Phase==Phase.Main2;
            bool room=engine.FirstFreeSpellZone(Human)>=0;
            if (card.Def.IsMonster)
            {
                if (engine.CanNormalSummon(Human, card))
                {
                    labels.Add("Summon (ATK)");
                    actions.Add(() => engine.NormalSummon(Human, handIndex, false));

                    labels.Add("Set");
                    actions.Add(() => engine.SetMonster(Human, handIndex));
                }
                if (main && card.Def.IsPendulum && card.Def.pendulumEffect != null && (engine.Sides[Human].Spells[0]==null || engine.Sides[Human].Spells[4]==null))
                {
                    labels.Add("Set scale " + card.Def.pendulumScale);
                    actions.Add(() => engine.ActivatePendulum(Human, handIndex));
                }
            }
            else if (card.Def.IsSpell)
            {
                if (engine.CanActivateFromHand(Human, card))
                {
                    labels.Add("Activate");
                    actions.Add(() => engine.ActivateSpell(Human, handIndex));
                }
                if (main && room && card.Def.RawKind != "Field")
                {
                    labels.Add("Set");
                    actions.Add(() => engine.SetSpellTrap(Human, handIndex));
                }
            }
            else if (main && room && card.Def.IsTrap)
            {
                labels.Add("Set trap");
                actions.Add(() => engine.SetSpellTrap(Human, handIndex));
            }

            labels.Add("Cancel");
            actions.Add(null);
            ShowContext(labels, actions);
        }

        void ShowExtraList()
        {
            if (engine.GameOver || engine.Pending != null || engine.TurnPlayer != Human) return;
            if (engine.Phase != Phase.Main1 && engine.Phase != Phase.Main2) return;

            var extra = engine.Sides[Human].Extra;
            var labels = new List<string> { "Extra Deck (" + extra.Count + ")" };
            var actions = new List<Action> { null };
            for (int i = 0; i < extra.Count; i++)
            {
                int idx = i;
                var d = extra[i].Def;
                if (d.IsPendulum) continue;
                labels.Add(d.name + "  ·  " + DescribeExtraRequirement(d));
                actions.Add(() => { extraIndex = idx; pickedMaterials.Clear(); ShowMaterialPicker(); });
            }
            labels.Add("Cancel");
            actions.Add(null);
            ShowContext(labels, actions);
        }

        string DescribeExtraRequirement(CardDef d)
        {
            if (d.IsLink) return "LINK-2 / 2 face-up";
            if (d.IsFusion) return "Fusion: " + string.Join(" + ", d.materials != null ? d.materials : new List<string>());
            if (d.IsSynchro) return "Synchro: 1 Tuner + levels totalling " + d.level;
            if (d.IsXyz) return "Xyz: 2 level " + d.level + " monsters";
            return d.RawKind;
        }

        void ShowMaterialPicker()
        {
            ClearChildren(contextPanel.transform, contextLabels, contextButtons);
            var card = engine.Sides[Human].Extra[extraIndex];
            var title = MakeText(contextPanel.transform, "MaterialTitle",
                card.Def.name + " — " + DescribeExtraRequirement(card.Def), 20, new Color(0.95f, 0.95f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -60f), new Vector2(-16f, -16f));
            contextLabels.Add(title);

            var zones = new List<int>(engine.OwnMonsterZones(Human));
            for (int i = 0; i < zones.Count; i++)
            {
                int z = zones[i];
                var m = engine.Sides[Human].Monsters[z];
                string label = m.Def.name + "  Lv" + m.LevelOrRank + "  " + engine.EffectiveAtk(Human, m) + "/" + engine.EffectiveDef(Human, m);
                var btn = MakeButton("Mat" + z, label, new Vector2(320f, 44f), new Vector2(0f, 104f - i * 50f), () =>
                {
                    if (pickedMaterials.Contains(z)) pickedMaterials.Remove(z); else pickedMaterials.Add(z);
                    ShowMaterialPicker();
                });
                btn.GetComponent<Image>().color = pickedMaterials.Contains(z)
                    ? new Color(0.2f, 0.55f, 0.35f, 1f)
                    : new Color(0.08f, 0.13f, 0.22f, 0.96f);
                contextButtons.Add(btn);
            }

            var summon = MakeButton("SummonExtra", "Summon (" + pickedMaterials.Count + " chosen)", new Vector2(320f, 50f),
                new Vector2(0f, -250f), () =>
            {
                var materialArray = new int[pickedMaterials.Count];
                pickedMaterials.CopyTo(materialArray);
                if (!engine.SummonFromExtra(Human, extraIndex, materialArray)) OnLog("Check materials and free zones.");
                HideContext();
                Refresh();
            });
            contextButtons.Add(summon);
            var cancel = MakeButton("CancelExtra", "Cancel", new Vector2(320f, 44f), new Vector2(0f, -306f), () => HideContext());
            contextButtons.Add(cancel);
            contextPanel.SetActive(true);
        }

        void ShowContext(List<string> labels, List<Action> actions)
        {
            ClearChildren(contextPanel.transform, contextLabels, contextButtons);
            for (int i = 0; i < labels.Count; i++)
            {
                if (i == 0)
                {
                    var t = MakeText(contextPanel.transform, "ContextTitle", labels[i], 22, new Color(0.95f, 0.95f, 1f),
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -60f), new Vector2(-16f, -16f));
                    contextLabels.Add(t);
                    continue;
                }
                int index = i;
                var btn = MakeButton("Context" + i, labels[i], new Vector2(280f, 48f), new Vector2(labels.Count > 9 ? ((index-1)/8 - 0.5f)*340f : 0f, 175f - ((index - 1)%8) * 52f), () =>
                {
                    var a = actions[index];
                    HideContext();
                    if (a != null) a();
                    Refresh();
                });
                contextButtons.Add(btn);
            }
            contextPanel.SetActive(true);
        }

        void HideContext()
        {
            attackFromZone = -1;
            contextPanel.SetActive(false);
            ClearChildren(contextPanel.transform, contextLabels, contextButtons);
        }

        void RebuildPrompt(DuelPrompt prompt, int page = 0)
        {
            ClearChildren(promptPanel.transform, promptLabels, promptButtons);
            if (prompt == null)
            {
                promptPanel.SetActive(false);
                return;
            }

            var title = MakeText(promptPanel.transform, "PromptTitle",
                prompt.Player == Human ? prompt.Text : "Opponent is responding...", 24, new Color(1f, 0.9f, 0.6f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -60f), new Vector2(-16f, -16f));
            promptLabels.Add(title);

            const int pageSize = 10;
            int start = page * pageSize;
            for (int i = start; i < prompt.Options.Count && i < start + pageSize; i++)
            {
                int index = i;
                int slot = i - start;
                var btn = MakeButton("PromptOption" + i, prompt.Options[i].Label, new Vector2(320f, 46f),
                    new Vector2((slot / 5 - 0.5f)*335f, 100f - (slot % 5)*50f),
                    () => { if (engine.Pending == prompt) engine.ResolvePrompt(index); Refresh(); });
                promptButtons.Add(btn);
            }
            if (page > 0)
                promptButtons.Add(MakeButton("PromptPrev", "Previous", new Vector2(190f,44f),
                    new Vector2(-220f,-160f), () => RebuildPrompt(prompt,page-1)));
            if (start + pageSize < prompt.Options.Count)
                promptButtons.Add(MakeButton("PromptNext", "Next", new Vector2(190f,44f),
                    new Vector2(220f,-160f), () => RebuildPrompt(prompt,page+1)));
            if (prompt.Kind == PromptKind.Chain)
                promptButtons.Add(MakeButton("PromptPass", "Pass", new Vector2(190f,44f),
                    new Vector2(0f,-160f), () => { if (engine.Pending == prompt) engine.ResolvePrompt(-1); Refresh(); }));
            promptPanel.SetActive(prompt.Player == Human);
        }

        static void ClearChildren(Transform parent, List<Text> labels, List<Button> buttons)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            labels.Clear();
            buttons.Clear();
        }

        // ------------------------------------------------------------ rendering

        void OnLog(string message)
        {
            logLines.Add(message);
            if (logLines.Count > 40) logLines.RemoveAt(0);
        }

        void Refresh()
        {
            if (shutdown || engine == null || plays.Count>0 || animating) return;
            revision++;

            if (releaseButton != null)
            {
                releaseButton.interactable = engine.CanRelease;
                releaseButton.GetComponentInChildren<Text>().text = engine.CaptiveMemories == 0 ?
                    "All memories free" : "Return memory  /  " + engine.CaptiveMemories + " left";
            }
            phaseText.text = engine.Phase.ToString().ToUpperInvariant();
            turnText.text = engine.GameOver
                ? (engine.Winner == Human ? "You win!" : "You lose")
                : $"Turn {engine.TurnNumber} · {(engine.TurnPlayer == Human ? "YOU" : "RIVAL")}";
            playerLpText.text = playerName + ": " + engine.Sides[Human].LP + " LP";
            oppLpText.text = opponentName + ": " + engine.Sides[Ai].LP + " LP";
            playerDeckText.text = "Deck " + engine.Sides[Human].Deck.Count + " · Grave " + engine.Sides[Human].Grave.Count + " · Extra " + engine.Sides[Human].Extra.Count;
            oppDeckText.text = "Deck " + engine.Sides[Ai].Deck.Count + " · Grave " + engine.Sides[Ai].Grave.Count + " · Extra " + engine.Sides[Ai].Extra.Count;

            RenderPiles();
            fieldSources.Clear();
            RenderField(Human, playerMonsterButtons, playerSpellButtons, showBacks: true);
            RenderField(Ai, oppMonsterButtons, oppSpellButtons, showBacks: true);
            RenderHand();

            logText.text = logLines.Count == 0 ? "Duel start." : string.Join("\n", logLines.GetRange(Math.Max(0,logLines.Count-14), Math.Min(14,logLines.Count)));

            if (engine.Pending != shownPrompt)
            {
                shownPrompt = engine.Pending;
                RebuildPrompt(engine.Pending);
            }

            if (engine.GameOver)
            {
                resultText.text = engine.Winner == Human ? "VICTORY" : "DEFEAT";
                resultText.gameObject.SetActive(true);
                resultButton.gameObject.SetActive(true);
                nextPhaseButton.interactable = false;
            }
            else
            {
                resultText.gameObject.SetActive(false);
                resultButton.gameObject.SetActive(false);
                nextPhaseButton.interactable = engine.TurnPlayer == Human && engine.Pending == null;
            }

            bool mainPhase = engine.Phase == Phase.Main1 || engine.Phase == Phase.Main2;
            extraDeckButton.interactable = engine.TurnPlayer == Human && !engine.GameOver && engine.Pending == null && mainPhase;
            extraDeckButton.GetComponentInChildren<Text>().text = "Extra Deck (" + engine.Sides[Human].Extra.Count + ")";
        }

        void RenderField(int side, List<Button> monsterButtons, List<Button> spellButtons, bool showBacks)
        {
            var f = engine.Sides[side];
            for (int i = 0; i < DuelEngine.MonsterSlots; i++)
            {
                RenderSlot(monsterButtons[i],f.Monsters[i],side,true);
            }
            for (int i=0;i<DuelEngine.SpellSlots;i++)
                RenderSlot(spellButtons[i],f.Spells[i],side,false);
        }

        void RenderSlot(Button button,DuelCard c,int side,bool monster)
        {
            var face = faces[button];
            var label = button.GetComponentInChildren<Text>();
            if (c!=null) fieldSources[c]=button;
            bool hidden = c != null && (c.Set || (!c.FaceUp && (monster || side==Ai)));
            face.texture = c == null ? null : hidden ? SunCourt.Back :
                LocalLibrary.Available(c.Def.id) ? LocalLibrary.Picture(c.Def.id-1000000000) : SpriteLibrary.Card(c.Def.id);
            face.enabled = face.texture != null;
            face.rectTransform.localRotation = Quaternion.Euler(0,0,monster && c != null && c.DefensePosition ? 90 : 0);
            label.text = hidden ? "SET" : DescribeCard(c,side,monster);
            if (monster && c!=null && !hidden)
            {
                label.resizeTextMaxSize=21;
                label.fontSize=21;
                label.text=engine.EffectiveAtk(side,c)+"/"+(c.Def.IsLink ? "—" : engine.EffectiveDef(side,c).ToString())
                    +(c.Materials>0 ? "  +"+c.Materials : "");
            }
            label.alignment = face.enabled ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter;
            label.color = side==Human ? new Color(.72f,1f,1f) : new Color(1f,.87f,.62f);
        }

        string DescribeCard(DuelCard c, int side, bool isMonster)
        {
            if (c == null) return "";
            if (c.Set || (!c.FaceUp && side == Ai)) return "?";
            if (isMonster)
            {
                if (c.Def.IsLink) return c.Def.name + "\nLINK-2  " + engine.EffectiveAtk(side,c);
                if (c.Def.IsXyz) return c.Def.name + "\n" + (c.DefensePosition ? "DEF " + engine.EffectiveDef(side,c) : "ATK " + engine.EffectiveAtk(side,c)) + "  [" + c.Materials + "]";
                string pos = c.DefensePosition ? "DEF" : "ATK";
                return c.Def.name + "\n" + pos + " " + engine.EffectiveAtk(side, c) + "/" + engine.EffectiveDef(side, c);
            }
            if (c.Def.IsPendulum) return c.Def.name + "\nScale " + c.Def.pendulumScale;
            string kind = c.Def.IsTrap ? "Trap" : c.Def.RawKind;
            return c.Def.name + "\n" + kind;
        }

        void RenderHand()
        {
            shownRival.Clear();
            shownRival.AddRange(engine.Sides[Ai].Hand);
            RenderRivalHand(shownRival);
            var hand = engine.Sides[Human].Hand;
            shownHand.Clear();
            shownHand.AddRange(hand);
            RenderPlayerHand(shownHand);
        }

        void RenderPlayerHand(List<DuelCard> hand)
        {
            while (handButtons.Count < hand.Count)
            {
                int index = handButtons.Count;
                int count = hand.Count;
                var btn = MakeButton("Hand" + index, "", new Vector2(126f, 158f),
                    new Vector2(-(count - 1) * 71f + index * 142f, -450f), () => OnHandClicked(index));

                // Card art fills the top of the button; the name and stats sit below it.
                Text label = btn.GetComponentInChildren<Text>();
                if (label != null)
                {
                    RectTransform lr = label.rectTransform;
                    lr.anchorMin = new Vector2(0f, 0f);
                    lr.anchorMax = new Vector2(1f, 0.27f);
                    lr.offsetMin = new Vector2(4f, 2f);
                    lr.offsetMax = new Vector2(-4f, 0f);
                }
                handArt.Add(CreateRaw(btn.transform, "Art", null, new Vector2(82f, 112f), new Vector2(0f, 20f)));
                handButtons.Add(btn);
            }
            for (int i = 0; i < handButtons.Count; i++)
            {
                var btn = handButtons[i];
                btn.gameObject.SetActive(i < hand.Count);
                if (i >= hand.Count) continue;
                btn.GetComponent<RectTransform>().anchoredPosition =
                    HandPoint(true,i,hand.Count);
                if (btn.transform.GetSiblingIndex() > contextPanel.transform.GetSiblingIndex())
                    btn.transform.SetSiblingIndex(contextPanel.transform.GetSiblingIndex());
                var c = hand[i];
                string stats = c.Def.IsMonster
                    ? c.Def.level + "★ " + c.Def.atk + "/" + c.Def.def
                    : (c.Def.IsTrap ? "Trap" : c.Def.RawKind);
                btn.GetComponentInChildren<Text>().text = c.Def.name + "\n" + stats;
                btn.GetComponentInChildren<Text>().fontSize = 13;
                btn.interactable = engine.TurnPlayer == Human && !engine.GameOver && engine.Pending == null;

                if (i < handArt.Count)
                {
                    Texture2D art = LocalLibrary.Available(c.Def.id)
                        ? LocalLibrary.Picture(c.Def.id-1000000000) : SpriteLibrary.Card(c.Def.id);
                    handArt[i].texture = art;
                    handArt[i].enabled = art != null;
                }
            }
        }

        void OnHandClicked(int index)
        {
            if (engine.GameOver || engine.Pending != null || engine.TurnPlayer != Human) return;
            if (index < 0 || index >= engine.Sides[Human].Hand.Count) return;
            selectedHand = index;
            ShowHandActions(index);
        }

        /// <summary>Returns the duel result to the caller exactly once.</summary>
        public void Finish()
        {
            if (endFired) return;
            endFired = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(DebugTools.DeckDebugMode.ActiveDuel==this) DebugTools.DeckDebugMode.ActiveDuel=null;
#endif
            var cb = onEnd;
            onEnd = null;
            if (!engine.GameOver && cancel != null) cancel();
            else cb?.Invoke(engine.GameOver && engine.Winner == Human);
        }

        public void Shutdown()
        {
            shutdown = true;
            if (loop != null) game.StopCoroutine(loop);
            Finish();
            engine.Log -= OnLog;
            engine.CardPlayed -= QueuePlay;
            engine.Changed -= Refresh;
        }
    }
}
