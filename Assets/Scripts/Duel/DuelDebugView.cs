using System.Collections.Generic;
using NeonHarbor.DebugTools;
using UnityEngine;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// Sun Court immediate-mode duel UI: LP, phase, your hand, and buttons for the idle command plus the common
    /// prompts (yes/no, effect yes/no, option, position, select card, chain). Prompts it cannot decode yet
    /// (sum, counter, sort, announce card) are declined with -1; the core may re-ask.
    /// A proper uGUI/UI Toolkit view replaces this later.
    /// </summary>
    public class DuelDebugView : MonoBehaviour
    {
        [SerializeField] string scriptsFolder; // Optional override. Resolve the local installation at launch.
        [SerializeField] string botName = "Harbor Bot";
        [SerializeField] string botDeck = "Blue-Eyes";
        [SerializeField] uint[] playerMain;
        [SerializeField] uint[] playerExtra;
        [SerializeField] bool autoStart = true;   // false when the overworld launches duels through Begin()
        System.Action<int> _onFinished;
        int _finishedWinner = -2;

        DuelState _state = new();
        int _memories, _returnedOn;
        readonly object _lock = new();
        readonly Queue<byte[]> _incoming = new();
        DuelPlayback _playback = new();
        readonly Queue<byte[]> _prompts = new();

        DuelSession _session;
        // Keep UI lookups independent of the duel thread's mutable SQLite cache.
        CdbCardSource _cards, _coreCards;
        string _status = "Starting...";

        // Current prompt, set on the main thread only.
        List<IdleOption> _idle;
        List<BattleOption> _battle;
        Prompt _prompt;
        readonly HashSet<int> _picked = new();
        ulong _announceMask;
        byte[] _undecoded;

        void Start() { if (autoStart && !IsRunning) Begin(playerMain, playerExtra, botName, botDeck, null); }

        /// <summary>Starts a duel. onFinished(winner) runs on the main thread: 0 you, 1 bot, 2 draw.</summary>
        public void Begin(uint[] main, uint[] extra, string opponentName, string opponentDeck, System.Action<int> onFinished, bool concordance = false, string opponentDeckFile = null)
        {
            if (IsRunning) throw new System.InvalidOperationException("A duel is already running.");
            _state = new DuelState();
            _playback = new DuelPlayback();
            _autoPass=false;
            _idle = null; _battle = null; _prompt = null; _undecoded = null;
            _incoming.Clear(); _prompts.Clear(); _zones.Clear(); _picked.Clear();
            _scroll = Vector2.zero; _status = "Starting...";
            _memories = concordance ? 3 : 0; _returnedOn = -1;
            _rival = string.IsNullOrEmpty(opponentName) ? "Opponent" : opponentName;
            Sacred.LocalLibrary.Read();
            _onFinished = onFinished;
            _finishedWinner = -2; _failure = null;
            // Debug scene: an explicitly picked .ydk overrides the player's deck.
            DeckDebugAccess.ApplyOverride(ref main, ref extra);
            // Default to the Starter Deck: Pegasus preset when no deck is supplied.
            if ((main == null || main.Length == 0) && DeckListFile.TryLoadStarterDeckPegasus(out var starterMain, out var starterExtra))
            {
                main = starterMain;
                extra = starterExtra;
            }
            _selected=null;
            _opening=new OpeningThrow();
            _launch=first=>Launch(main,extra,opponentName,opponentDeck,first,opponentDeckFile);
            enabled=true;
        }

        void Launch(uint[] main,uint[] extra,string opponentName,string opponentDeck,bool first,string opponentDeckFile)
        {
            _human=first ? 0 : 1;
            _cards = new CdbCardSource(LocalDuelPaths.CardsCdb);
            var scripts = new FolderScriptSource(string.IsNullOrWhiteSpace(scriptsFolder) ? LocalDuelPaths.ScriptsDir : scriptsFolder);
            _coreCards = new CdbCardSource(LocalDuelPaths.CardsCdb);
            _session = new DuelSession(_coreCards, scripts, (main, extra),first);

            // Events arrive on the duel thread; queue them and apply on the main thread in Update().
            _session.Message += m => { lock (_lock) _incoming.Enqueue(m); };
            _session.Prompt += p => { lock (_lock) _prompts.Enqueue(p); };
            _session.Failed += e => { lock (_lock) { _failure = e; _finishedWinner = -1; } };
            _session.Finished += w => { lock (_lock) { _finishedWinner = w; } };
            try { _session.Start(opponentName, opponentDeck, opponentDeckFile); }
            catch
            {
                _session.Dispose(); _session = null;
                _coreCards.Dispose(); _coreCards=null;
                _cards.Dispose(); _cards = null;
                throw;
            }
            enabled = true;
        }

        /// <summary>Public so the world can show the duel's card names when it needs them.</summary>
        public bool IsRunning => _opening != null || _session != null;

        bool Busy => _idle != null || _battle != null || _prompt != null;

        void Update()
        {
            if (_session==null) return;
            int done;
            lock (_lock)
            {
                done=_finishedWinner;
                if (_selected.HasValue && _failure==null) return;
                if (_failure==null && !_playback.Advance(_state,_incoming,_human,Time.unscaledTime))
                {
                    _status=_playback.Caption ?? "Resolving";
                    return;
                }

                if (!Busy && _undecoded == null && _prompts.Count > 0)
                {
                    var msg = _prompts.Dequeue();
                    _picked.Clear();
                    if (msg[0] == Msg.SelectIdleCmd) { _idle = IdleCommand.Parse(msg, out _); _status = "Your move"; }
                    else if (msg[0] == Msg.SelectBattleCmd) { _battle = BattleCommand.Parse(msg, out _); _status = "Battle Phase"; }
                    else if ((_prompt = Prompt.Parse(msg)) != null)
                    {
                        // Nothing to chain: pass automatically instead of showing a lone "Don't chain".
                        if (_prompt.CanOnlyPass) { _prompt = null; _autoPass = true; }
                        else _status = "Choose";
                    }
                    else _undecoded = msg;
                }
            }


            if (done > -2 && _session != null)
            {
                if (done == -1 && _failure != null)
                {
                    if (_finishAt < 0)
                    {
                        Debug.LogError("Duel startup or runtime error: " + _failure);
                        _status = "Duel error";
                        _selected = null;
                        _finishAt = float.PositiveInfinity;
                    }
                    return;
                }
                _status=done==0 ? (_memories>0 ? "Memories still bound" : "You win") : done==1 ? "Bot wins" : "Draw";
                // Show the result for a moment, then hand control back to the world (-1 = error).
                _finishAt = _finishAt < 0 ? Time.unscaledTime + 2f : _finishAt;
                if (Time.unscaledTime >= _finishAt) EndDuel(done);
                return;
            }

            if (_undecoded != null)
            {
                _status = $"Declining undecoded prompt {_undecoded[0]}";
                _undecoded = null;
                _session.Respond(Prompt.Cancel);
            }

            if (_autoPass)
            {
                _autoPass = false;
                if (_session != null)
                {
                    _status = "Passed";
                    _session.Respond(Prompt.Cancel);
                }
            }
        }

        bool _autoPass;

        System.Exception _failure;
        float _finishAt = -1f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void WinForPlaytest()
        {
            if(!DeckDebugAccess.Enabled || !IsRunning) return;
            _opening=null;
            _launch=null;
            _memories=0;
            EndDuel(0);
        }
#endif

        void EndDuel(int winner)
        {
            _session?.Dispose(); _session = null;
            _coreCards?.Dispose(); _coreCards=null;
            _cards?.Dispose(); _cards = null;
            _finishAt = -1f; _finishedWinner = -2;
            var cb = _onFinished; _onFinished = null;
            enabled = false;
            cb?.Invoke(winner == 0 && _memories > 0 ? 1 : winner);
        }

        string Name(uint code) => _cards.Name(code);

        void Reply(byte[] response)
        {
            _idle = null; _battle = null; _prompt = null; _picked.Clear(); _zones.Clear(); _announceMask = 0;
            _scroll = Vector2.zero;
            _selected=null;
            _status="Resolving";
            _session.Respond(response);
        }

        Vector2 _scroll;
        string _rival;
        GUISkin _courtSkin;
        GUIStyle _type;
        uint _preview;

        static readonly Color Ink = new Color32(9,20,29,241);
        static readonly Color Gold = new Color32(247,206,134,255);
        static readonly Color Cyan = new Color32(120,233,255,255);

        static void Paint(Rect r, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void Caption(Rect r, string text, int size, Color color)
        {
            _type.fontSize = size;
            _type.normal.textColor = color;
            GUI.Label(r,text,_type);
        }

        int _human;
        OpeningThrow _opening;
        System.Action<bool> _launch;
        CardRef? _selected;
        bool _checking;
        Vector2 _detailsScroll;
        string _text;
        readonly List<(string label,byte[] reply)> _actions = new();

        void DrawOpening()
        {
            Paint(new Rect(455,335,1010,410),Ink);
            Paint(new Rect(455,335,1010,5),Gold);
            Caption(new Rect(460,389,1000,66),"ROCK   /   PAPER   /   SCISSORS",38,Gold);
            Caption(new Rect(460,465,1000,74),_opening.Result,26,Color.white);
            if (_opening.Winner<0)
            {
                for (int i=0;i<3;i++)
                    if (GUI.Button(new Rect(527+i*296,585,274,78),OpeningThrow.Hands[i]))
                        _opening.Play(i);
                return;
            }
            bool first;
            if (_opening.Winner==0)
            {
                if (GUI.Button(new Rect(620,585,320,78),"Go first")) first=true;
                else if (GUI.Button(new Rect(980,585,320,78),"Go second")) first=false;
                else return;
            }
            else
            {
                if (!GUI.Button(new Rect(800,585,320,78),"Start duel")) return;
                first=!_opening.BotFirst;
            }
            var launch=_launch;
            _opening=null; _launch=null;
            try { launch(first); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EndDuel(-1);
            }
        }

        public static bool SameSlot(CardRef a,CardRef b) =>
            a.Controller==b.Controller && a.Location==b.Location && a.Sequence==b.Sequence &&
            (a.Code==0 || b.Code==0 || a.Code==b.Code);

        void CardClick(Rect rect,CardRef card)
        {
            var ev=Event.current;
            if (_finishAt>=0 || _playback.Flying || _selected.HasValue || ev.type!=EventType.MouseDown || ev.button!=0 ||
                !rect.Contains(ev.mousePosition) || _prompt?.Kind==PromptKind.SelectPlace) return;
            ev.Use();
            _selected=card;
            _checking=false;
            _actions.Clear();
            _detailsScroll=Vector2.zero;
            if (_idle!=null)
                foreach (var o in _idle)
                {
                    if (!SameSlot(card,o.Card)) continue;
                    string label=o.Kind switch {
                        IdleKind.SetMonster => "Set monster", IdleKind.SetSpellTrap => "Set",
                        IdleKind.Reposition => "Change position / Flip summon",
                        IdleKind.SpecialSummon => "Special summon",
                        IdleKind.Activate => "Activate  "+_cards.Describe(o.EffectDescription),
                        _ => o.Kind.ToString()
                    };
                    _actions.Add((label,o.ToResponse()));
                }
            if (_battle!=null)
                foreach (var o in _battle)
                    if (SameSlot(card,o.Card))
                        _actions.Add((o.Kind==BattleKind.Attack ? "Attack" :
                            "Activate  "+_cards.Describe(o.EffectDescription),o.ToResponse()));
            if (_prompt?.Kind==PromptKind.SelectCard || _prompt?.Kind==PromptKind.SelectTribute)
            {
                int choice=_prompt.Cards.FindIndex(c=>SameSlot(card,c));
                if (choice>=0 && (_picked.Contains(choice) || _prompt.Kind==PromptKind.SelectTribute || _picked.Count<_prompt.Max))
                    _actions.Add((_picked.Contains(choice) ? "Deselect" :
                        _prompt.Kind==PromptKind.SelectTribute ? "Select tribute" : "Select card",null));
            }
            if (_prompt?.Kind==PromptKind.EffectYesNo && SameSlot(card,_prompt.Card))
                _actions.Add(("Activate  "+_cards.Describe(_prompt.Description),Prompt.Int(1)));
            if (_prompt?.Kind==PromptKind.SelectChain)
                for (int i=0;i<_prompt.Cards.Count;i++)
                    if (SameSlot(card,_prompt.Cards[i]))
                        _actions.Add(("Chain  "+_cards.Describe(_prompt.Descriptions[i]),Prompt.Int(i)));
        }

        void DrawCardMenu(CardRef card)
        {
            Paint(new Rect(0,0,1920,1080),new Color(0,0,0,.58f));
            Paint(new Rect(432,170,1056,740),Ink);
            Paint(new Rect(432,170,1056,5),Gold);
            Caption(new Rect(460,194,1000,76),Name(card.Code),30,Gold);
            var art=Sacred.LocalLibrary.Picture((int)card.Code);
            if (art) GUI.DrawTexture(new Rect(475,280,402,580),art,ScaleMode.ScaleToFit);
            else Caption(new Rect(475,280,402,580),Name(card.Code),25,Color.white);
            if (_checking)
            {
                var content=new GUIContent(_text);
                float height=Mathf.Max(480,GUI.skin.label.CalcHeight(content,490));
                _detailsScroll=GUI.BeginScrollView(new Rect(918,290,530,485),_detailsScroll,new Rect(0,0,495,height));
                GUI.Label(new Rect(0,0,490,height),content);
                GUI.EndScrollView();
            }
            else
            {
                if (GUI.Button(new Rect(918,290,525,62),"Check card"))
                {
                    _text=_cards.CardText(card.Code);
                    _checking=true; _detailsScroll=Vector2.zero;
                }
                _detailsScroll=GUI.BeginScrollView(new Rect(918,366,530,400),_detailsScroll,
                    new Rect(0,0,496,Mathf.Max(390,_actions.Count*82)));
                byte[] reply=null;
                for (int i=0;i<_actions.Count;i++)
                    if (GUI.Button(new Rect(0,i*82,495,76),_actions[i].label))
                    {
                        reply=_actions[i].reply;
                        if (reply==null)
                        {
                            int index=_prompt.Cards.FindIndex(c=>SameSlot(card,c));
                            if (index>=0 && !_picked.Remove(index)) _picked.Add(index);
                            _selected=null;
                        }
                    }
                GUI.EndScrollView();
                if (reply!=null) { Reply(reply); return; }
            }
            if (GUI.Button(new Rect(918,797,525,60),_checking ? "Back" : "Close") ||
                (Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape))
            {
                if (_checking) { _checking=false; _detailsScroll=Vector2.zero; }
                else _selected=null;
            }
        }

        void OnGUI()
        {
            if (!IsRunning) return;
            var matrix = GUI.matrix;
            var skin = GUI.skin;
            bool priorEnabled=GUI.enabled;
            if (!_courtSkin)
            {
                _courtSkin = Instantiate(skin);
                _courtSkin.button.fontSize = 21;
                _courtSkin.button.wordWrap = true;
                _courtSkin.button.padding = new RectOffset(5,5,10,10);
                _courtSkin.label.fontSize = _courtSkin.toggle.fontSize = 20;
                _courtSkin.label.wordWrap = true;
                _type = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold, wordWrap = true, clipping = TextClipping.Clip };
            }
            float scale = Mathf.Min(Screen.width/1920f,Screen.height/1080f);
            var offset = new Vector3((Screen.width-1920*scale)/2,(Screen.height-1080*scale)/2,0);
            try
            {
                GUI.skin = _courtSkin;
                Paint(new Rect(0,0,Screen.width,Screen.height),Ink);
                GUI.matrix = Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
                if (SunCourt.Court) GUI.DrawTexture(new Rect(0,0,1490,1080),SunCourt.Court,ScaleMode.ScaleAndCrop);
                if (_opening!=null) { DrawOpening(); return; }
                if (_failure != null && _finishedWinner == -1)
                {
                    Paint(new Rect(380,300,1160,480),Ink);
                    Caption(new Rect(420,330,1080,80),"DUEL ERROR",32,Gold);
                    Caption(new Rect(420,420,1080,210),_failure.Message,22,Color.white);
                    if (GUI.Button(new Rect(810,665,300,64),"Return")) EndDuel(-1);
                    return;
                }
                _preview = 0;
                if (_selected.HasValue) GUI.enabled=false;
                DrawBoard();
                if (_playback.Flying) DrawFlight();
                else if (_playback.ShowingAttack) DrawAttackPath();
                if (_selected.HasValue && Event.current.isMouse && Event.current.mousePosition.x>=1490)
                    Event.current.Use();
                DrawCommands();
                GUI.enabled=true;
                if (_selected.HasValue) DrawCardMenu(_selected.Value);
                else if (_preview != 0)
                {
                    var art = Sacred.LocalLibrary.Picture((int)_preview);
                    float x = Event.current.mousePosition.x < 745 ? 1040 : 50;
                    Paint(new Rect(x,220,390,582),Ink);
                    if (art) GUI.DrawTexture(new Rect(x+10,230,370,510),art,ScaleMode.ScaleToFit);
                    Caption(new Rect(x+8,art ? 740 : 450,374,60),Name(_preview),21,Gold);
                }
            }
            finally { GUI.enabled=priorEnabled; GUI.skin = skin; GUI.matrix = matrix; }
        }

        string PhaseTitle() => _state.Phase switch
        {
            1 => "DRAW", 2 => "STANDBY", 4 => "MAIN  1", 8 => "BATTLE START",
            16 => "BATTLE", 32 => "DAMAGE", 64 => "CALCULATION",
            128 => "BATTLE", 256 => "MAIN  2", 512 => "END", _ => "DUEL"
        };

        void DrawCommands()
        {
            Paint(new Rect(1490,0,430,1080),Ink);
            Paint(new Rect(1490,0,3,1080),Gold);
            Caption(new Rect(1500,24,410,32),"S U N   C O U R T",20,Gold);
            Caption(new Rect(1500,62,410,52),PhaseTitle(),35,Color.white);
            var status = _status;
            Caption(new Rect(1500,115,410,35),$"TURN  {_state.TurnCount}    /    {status}",19,Cyan);
            Paint(new Rect(1520,166,370,2),Gold);
            if (_playback.ShowingPlay)
            {
                uint code=_playback.Code;
                bool concealed=code==0 || (_playback.Flying && _playback.Progress<.36f &&
                    _playback.From.Location==OcgDuel.LocHand && _playback.From.Controller!=_human);
                if (!concealed)
                {
                    var image=Sacred.LocalLibrary.Picture((int)code);
                    if (image) GUI.DrawTexture(new Rect(1541,242,324,466),image,ScaleMode.ScaleToFit);
                    Caption(new Rect(1512,726,386,110),Name(code),24,Gold);
                }
                else
                {
                    GUI.DrawTexture(new Rect(1575,290,256,364),SunCourt.Back);
                    Caption(new Rect(1512,726,386,110),code==0 ? "Face-down card" : "Playing…",24,Gold);
                }
                return;
            }
            GUILayout.BeginArea(new Rect(1510,185,390,870));
            _scroll = GUILayout.BeginScrollView(_scroll);
            if (_state.HasAttack) GUILayout.Label($"Last attack: slot {_state.LastAttacker.Sequence} → {(_state.LastTarget.Location == 0 ? "direct" : "slot " + _state.LastTarget.Sequence)}");
            if (_memories > 0)
            {
                GUILayout.Label("Return all memories before winning. One per turn.");
                GUI.enabled = _idle != null && _state.TurnPlayer == _human && _returnedOn != _state.TurnCount;
                if (GUILayout.Button("Return memory  /  "+_memories+" left"))
                {
                    _returnedOn = _state.TurnCount;
                    _memories--;
                }
                GUI.enabled = true;
            }
            if (_idle != null) DrawIdle();
            else if (_battle != null) DrawBattle();
            else if (_prompt != null) DrawPrompt();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawCard(Rect r, uint code, bool hidden)
        {
            Paint(new Rect(r.x+4,r.y+6,r.width,r.height),new Color(0,0,0,.42f));
            Paint(r,Gold);
            var inner = new Rect(r.x+2,r.y+2,r.width-4,r.height-4);
            var art = hidden || code == 0 ? null : Sacred.LocalLibrary.Picture((int)code);
            if (hidden || code == 0) GUI.DrawTexture(inner,SunCourt.Back);
            else
            {
                if (art) GUI.DrawTexture(inner,art);
                else { Paint(inner,Ink); Caption(inner,Name(code),15,Color.white); }
                if (!_playback.Flying && r.Contains(Event.current.mousePosition)) _preview = code;
            }
        }

        void Slot(float x,float y,FieldCard card,string label,int player,int seq,bool monster=false)
        {
            GUI.DrawTexture(new Rect(x-72,y-72,144,144),SunCourt.Stone);
            var from=_playback.From;
            if (!card.Present || (_playback.Flying && from.Controller==player && from.Sequence==seq &&
                from.Location==(monster ? OcgDuel.LocMzone : OcgDuel.LocSzone)))
            {
                Caption(new Rect(x-64,y-17,128,34),label,17,new Color(.22f,.16f,.09f,.85f));
                return;
            }
            if (card.Code!=0 && (!card.FaceDown || player==_human))
                CardClick(new Rect(x-72,y-72,144,144),new CardRef(card.Code,(byte)player,
                    (byte)(monster ? OcgDuel.LocMzone : OcgDuel.LocSzone),(uint)seq));
            var old = GUI.matrix;
            // Rotate in board coordinates so the viewport scale and letterbox offset
            // cannot move a defense card away from its socket.
            if (monster && card.Defense)
            {
                var pivot = new Vector3(x,y,0);
                GUI.matrix = old * Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,90),Vector3.one)
                    * Matrix4x4.Translate(-pivot);
            }
            try { DrawCard(new Rect(x-48,y-68,96,136),card.Code,card.FaceDown); }
            finally { GUI.matrix = old; }
            if (monster && !card.FaceDown && (card.Position&5)!=0)
            {
                int atk=card.Attack, def=card.DefenseValue;
                bool link=card.Link;
                if (!card.HasStats && _cards.TryGet(card.Code,out var data,out _))
                {
                    atk=data.attack; def=data.defense; link=(data.type&0x4000000)!=0;
                }
                else if (!card.HasStats) atk=def=-1;
                string stats=(atk<0 ? "?" : atk.ToString())+"/"+(link ? "—" : def<0 ? "?" : def.ToString());
                var bar=new Rect(x-76,y+43,152,31);
                Paint(bar,Ink);
                Paint(new Rect(bar.x,bar.y,152,2),player==_human ? Cyan : Gold);
                Caption(bar,stats,23,Color.white);
                if (card.Overlays>0)
                {
                    Paint(new Rect(x-70,y-65,40,24),Ink);
                    Caption(new Rect(x-70,y-65,40,24),"+"+card.Overlays,16,Gold);
                }
                return;
            }
            if (card.FaceDown) label = "SET  " + label;
            Paint(new Rect(x-55,y+46,110,24),Ink);
            Caption(new Rect(x-55,y+46,110,24),label+(card.Overlays>0 ? "  +"+card.Overlays : ""),15,Color.white);
        }

        void PlaceTarget(float x,float y,int player,bool monster,int index)
        {
            if (_prompt == null || _prompt.Kind != PromptKind.SelectPlace) return;
            byte seq = (byte)index;
            if ((_prompt.PlaceBlocked & Prompt.ZoneBit(player==_human,monster,seq)) != 0) return;
            byte loc = (byte)(monster ? OcgDuel.LocMzone : OcgDuel.LocSzone);
            var key = ((byte)player,loc,seq);
            bool selected = _zones.Contains(key);
            var rect = new Rect(x-65,y-65,130,130);
            Paint(rect,selected ? new Color(.05f,.86f,1,.55f) : new Color(.98f,.84f,.28f,.27f));
            Paint(new Rect(x-47,y+31,94,28),Ink);
            Caption(new Rect(x-47,y+31,94,28),selected ? "PICKED" : "SELECT",15,selected ? Cyan : Gold);
            if (!GUI.Button(rect,GUIContent.none,GUIStyle.none)) return;
            if (selected) _zones.Remove(key);
            else if (_zones.Count < _prompt.PlaceCount) _zones.Add(key);
        }

        void DrawAttackPath()
        {
            var attacker=_state.LastAttacker;
            var target=_state.LastTarget;
            bool own=attacker.Controller==_human;
            var start=DuelPlayback.Socket(own,true,(int)attacker.Sequence);
            var end=target.Location==0 ? (own ? new Vector2(1302,82) : new Vector2(188,998))
                : DuelPlayback.Socket(target.Controller==_human,true,(int)target.Sequence);
            Vector2 delta=end-start;
            float t=_playback.Progress;
            float length=delta.magnitude*DuelPlayback.Ease(t*1.65f);
            float opacity=1-DuelPlayback.Ease((t-.68f)/.32f);
            var old=GUI.matrix;
            try
            {
                GUI.matrix=old*Matrix4x4.TRS(start,Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg),Vector3.one);
                var color=own ? Cyan : Gold;
                color.a=.3f*opacity;
                Paint(new Rect(0,-8,length,16),color);
                color.a=opacity;
                Paint(new Rect(0,-2,length,4),color);
                GUI.matrix=GUI.matrix*Matrix4x4.TRS(new Vector3(length,0,0),Quaternion.Euler(0,0,45),Vector3.one);
                Paint(new Rect(-9,-9,18,18),color);
            }
            finally { GUI.matrix=old; }
        }

        void DrawFlight()
        {
            var from=_playback.From;
            var to=_playback.To;
            bool own=from.Controller==_human;
            bool monster=to.Location==OcgDuel.LocMzone;
            bool receiving=to.Controller==_human;
            bool hand=to.Location==OcgDuel.LocHand;
            bool field=monster || to.Location==OcgDuel.LocSzone;
            int total=hand ? _state.Zone(to.Controller,to.Location).Count+1 : 0;
            Vector2 end=hand ? DuelPlayback.Hand(Mathf.Min((int)to.Sequence,total-1),total,receiving)
                : field ? DuelPlayback.Socket(receiving,monster,(int)to.Sequence) : DuelPlayback.Pile(receiving,to.Location);
            Vector2 origin=DuelPlayback.Pile(own,from.Location);
            if (from.Location==OcgDuel.LocHand && from.Controller<2)
                origin=DuelPlayback.Hand((int)from.Sequence,_state.Zone(from.Controller,from.Location).Count,own);
            else if ((from.Location&0x7f)==OcgDuel.LocMzone || from.Location==OcgDuel.LocSzone)
                origin=DuelPlayback.Socket(own,from.Location!=OcgDuel.LocSzone,(int)from.Sequence);
            else if (from.Location==0) origin=end+Vector2.up*90;
            float t=_playback.Progress, ease=DuelPlayback.Ease(t), lift=DuelPlayback.Lift(t);
            var center=Vector2.Lerp(origin,end,ease)+new Vector2(0,-38*lift);
            bool fromPile=from.Location==OcgDuel.LocDeck || from.Location==OcgDuel.LocExtra ||
                from.Location==OcgDuel.LocGrave || from.Location==OcgDuel.LocRemoved;
            float size=Mathf.Lerp(fromPile ? .72f : 1,hand ? 1 : field ? .96f : .72f,ease)+.46f*lift;
            float angle=(monster && (to.Position&12)!=0 ? 90*ease : 0)+Mathf.Clamp((end.x-origin.x)*.018f,-9,9)*lift;
            bool reveal=_playback.Code!=0 && ((!own && from.Location==OcgDuel.LocHand) ||
                from.Location==OcgDuel.LocDeck || from.Location==OcgDuel.LocExtra || (from.Position&10)!=0);
            float turn=reveal ? Mathf.SmoothStep(0,1,(t-.19f)/.34f) : 1;
            float width=size*Mathf.Max(.035f,Mathf.Abs(Mathf.Cos(turn*Mathf.PI)));
            var old=GUI.matrix;
            try
            {
                GUI.matrix=old*Matrix4x4.TRS(center,Quaternion.Euler(0,0,angle),new Vector3(width,size,1));
                Paint(new Rect(-49,-68+lift*15,104,146),new Color(0,0,0,.25f*lift));
                Paint(new Rect(-54,-75,108,150),new Color(1,.79f,.36f,.4f*lift));
                DrawCard(new Rect(-50,-71,100,142),_playback.Code,_playback.Code==0 || turn<.5f);
            }
            finally { GUI.matrix=old; }
        }

        void DrawPile(int seat,byte location,string title)
        {
            bool own=seat==_human;
            var center=DuelPlayback.Pile(own,location);
            var cards=_state.Zone(seat,location);
            int top=cards.Count-1;
            var source=_playback.From;
            if (_playback.Flying && source.Controller==seat && source.Location==location &&
                (source.Sequence==top || location==OcgDuel.LocDeck)) top--;
            var r=new Rect(center.x-36,center.y-51,72,102);
            var accent=own ? Cyan : Gold;
            Paint(r,Ink);
            if (top>=0)
            {
                for (int i=Mathf.Min(4,top);i>0;i--)
                {
                    var layer=new Rect(r.x+i*2,r.y+i*2,r.width,r.height);
                    Paint(layer,accent);
                    layer.height-=1; layer.width-=1;
                    Paint(layer,Ink);
                }
                DrawCard(r,cards[top],location==OcgDuel.LocDeck || cards[top]==0);
            }
            var strip=new Rect(center.x-60,center.y+46,120,27);
            Paint(strip,Ink);
            Caption(strip,title+"  "+cards.Count,17,accent);
        }

        void DrawBoard()
        {
            for (int p=1;p>=0;p--)
            {
                bool own = p==_human;
                int dir = own ? 1 : -1;
                float px = own ? 18 : 1132, py = own ? 933 : 17;
                var accent = own ? Cyan : Gold;
                Paint(new Rect(px,py,340,130),Ink);
                Paint(new Rect(px,py,340,_state.TurnPlayer==p ? 7 : 2),accent);
                Caption(new Rect(px,py+9,340,32),own ? "YOU" : _rival,21,accent);
                Caption(new Rect(px,py+39,340,50),"LP   "+_state.LifePoints[p],35,Color.white);
                Caption(new Rect(px,py+92,340,28),$"HAND   {_state.Zone(p,(byte)OcgDuel.LocHand).Count}",17,accent);
                var hand = _state.Zone(p,(byte)OcgDuel.LocHand);
                // Keep both rows inside the margins between the HUD and the spell zones.
                const float width=100f, height=142f;
                float step = Mathf.Min(106f,636f/Mathf.Max(1,hand.Count-1));
                var source=_playback.From;
                bool leaving=_playback.Flying && source.Controller==p && source.Location==OcgDuel.LocHand && source.Sequence<hand.Count;
                for (int i=0;i<hand.Count;i++)
                {
                    if (leaving && i==source.Sequence) continue;
                    var center=DuelPlayback.Hand(i,hand.Count,own);
                    if (_playback.Flying && _playback.To.Location==OcgDuel.LocHand && _playback.To.Controller==p)
                        center=Vector2.Lerp(center,DuelPlayback.Hand(i>=_playback.To.Sequence ? i+1 : i,hand.Count+1,own),
                            DuelPlayback.Ease(_playback.Progress));
                    if (leaving)
                        center=Vector2.Lerp(center,DuelPlayback.Hand(i>source.Sequence ? i-1 : i,hand.Count-1,own),
                            DuelPlayback.Ease(_playback.Progress));
                    var r=new Rect(center.x-width/2,center.y-height/2,width,height);
                    DrawCard(r,hand[i],!own);
                    if (own && hand[i]!=0)
                    {
                        if (i<hand.Count-1) r.width=Mathf.Min(width,step);
                        CardClick(r,new CardRef(hand[i],(byte)p,(byte)OcgDuel.LocHand,(uint)i));
                    }
                }
                for (int i=0;i<5;i++)
                {
                    float x = 745+dir*(i-2)*176;
                    Slot(x,530+dir*150,_state.Monster(p,i),"M  "+i,p,i,true);
                    Slot(x,530+dir*300,_state.Spell(p,i),"S  "+i,p,i);
                }
                Slot(745-dir*528,530+dir*150,_state.Spell(p,5),"FIELD  5",p,5);
                for (int i=6;i<8;i++)
                    Slot(745+dir*(i==6 ? -528 : 528),530+dir*300,_state.Spell(p,i),"P  "+i,p,i);
                if (_prompt != null && _prompt.Kind == PromptKind.SelectPlace)
                {
                    for (int i=0;i<5;i++)
                    {
                        float x = 745+dir*(i-2)*176;
                        PlaceTarget(x,530+dir*150,p,true,i);
                        PlaceTarget(x,530+dir*300,p,false,i);
                    }
                    PlaceTarget(745-dir*528,530+dir*150,p,false,5);
                    PlaceTarget(745-dir*528,530+dir*300,p,false,6);
                    PlaceTarget(745+dir*528,530+dir*300,p,false,7);
                }
                DrawPile(p,(byte)OcgDuel.LocDeck,"DECK");
                DrawPile(p,(byte)OcgDuel.LocExtra,"EXTRA");
                DrawPile(p,(byte)OcgDuel.LocGrave,"GY");
                DrawPile(p,(byte)OcgDuel.LocRemoved,"BANISHED");
            }
            for (int i=0;i<2;i++)
            {
                var c = _state.Monster(_human,5+i);
                var other = _state.Monster(1-_human,6-i);
                Slot(745+(i==0 ? -176 : 176),530,c.Present ? c : other,
                    c.Present ? "YOU  "+(5+i) : other.Present ? "OPP  "+(6-i) : "EX  "+(5+i),c.Present ? _human : 1-_human,c.Present ? 5+i : 6-i,true);
                int controller = _prompt != null && _prompt.Kind == PromptKind.SelectPlace &&
                    (_prompt.PlaceBlocked & Prompt.ZoneBit(true,true,(byte)(5+i))) != 0 ? 1 : 0;
                PlaceTarget(745+(i==0 ? -176 : 176),530,controller==0 ? _human : 1-_human,true,controller==0 ? 5+i : 6-i);
            }
        }

        void DrawIdle()
        {
            foreach (var o in _idle.ToArray())
            {
                var label = o.Kind is IdleKind.ToBattle or IdleKind.ToEnd or IdleKind.Shuffle
                    ? o.Kind.ToString()
                    : o.Kind == IdleKind.Activate
                        ? $"Activate: {Name(o.Card.Code)}  {_cards.Describe(o.EffectDescription)}"
                        : $"{o.Kind}: {Name(o.Card.Code)}";
                if (GUILayout.Button(label)) { Reply(o.ToResponse()); return; }
            }
        }

        // Toggle list for race/attribute announcements; exactly AnnounceCount bits must be set.
        void DrawAnnounce(Prompt p, (string name, ulong bit)[] all, string what, System.Func<ulong, byte[]> encode)
        {
            GUILayout.Label($"Declare {p.AnnounceCount} {what}(s)");
            int count = 0; for (ulong m = _announceMask; m != 0; m &= m - 1) count++;
            foreach (var (name, bit) in all)
            {
                if ((p.AnnounceAvailable & bit) == 0) continue;
                bool on = (_announceMask & bit) != 0;
                if (GUILayout.Toggle(on, name) != on)
                {
                    if (on) _announceMask &= ~bit;
                    else if (count < p.AnnounceCount) _announceMask |= bit;
                }
            }
            GUI.enabled = count == p.AnnounceCount;
            if (GUILayout.Button("Confirm")) Reply(encode(_announceMask));
            GUI.enabled = true;
        }

        void DrawBattle()
        {
            foreach (var o in _battle.ToArray())
            {
                var label = o.Kind switch
                {
                    BattleKind.Attack => $"Attack with {Name(o.Card.Code)} (slot {o.Card.Sequence}){(o.DirectAttack ? " - direct" : "")}",
                    BattleKind.Activate => $"Activate: {Name(o.Card.Code)}  {_cards.Describe(o.EffectDescription)}",
                    BattleKind.ToMain2 => "Main Phase 2",
                    _ => "End Phase",
                };
                if (GUILayout.Button(label)) { Reply(o.ToResponse()); return; }
            }
        }

        void DrawPrompt()
        {
            var p = _prompt;
            switch (p.Kind)
            {
                case PromptKind.YesNo:
                    GUILayout.Label(_cards.Describe(p.Description));
                    if (GUILayout.Button("Yes")) Reply(Prompt.Int(1));
                    else if (GUILayout.Button("No")) Reply(Prompt.Int(0));
                    break;

                case PromptKind.EffectYesNo:
                    GUILayout.Label($"Activate {Name(p.Card.Code)}?  {_cards.Describe(p.Description)}");
                    if (GUILayout.Button("Yes")) Reply(Prompt.Int(1));
                    else if (GUILayout.Button("No")) Reply(Prompt.Int(0));
                    break;

                case PromptKind.Option:
                    for (int i = 0; i < p.Options.Length; i++)
                        if (GUILayout.Button(_cards.Describe(p.Options[i]))) { Reply(Prompt.Int(i)); break; }
                    break;

                case PromptKind.Position:
                    GUILayout.Label($"Position for {Name(p.Card.Code)}");
                    string[] names = { "Face-up ATK", "Face-down ATK", "Face-up DEF", "Face-down DEF" };
                    for (int i = 0; i < 4; i++)
                        if ((p.Positions & (1 << i)) != 0 && GUILayout.Button(names[i])) { Reply(Prompt.Int(1 << i)); break; }
                    break;

                case PromptKind.SelectPlace: DrawPlace(p); break;

                case PromptKind.AnnounceRace: DrawAnnounce(p, Prompt.Races, "race", bits => Prompt.Mask64(bits)); break;
                case PromptKind.AnnounceAttribute: DrawAnnounce(p, Prompt.Attributes, "Attribute", bits => Prompt.Mask32((uint)bits)); break;

                case PromptKind.AnnounceNumber:
                    GUILayout.Label("Declare a number");
                    for (int i = 0; i < p.Options.Length; i++)
                        if (GUILayout.Button(p.Options[i].ToString())) { Reply(Prompt.Int(i)); break; }
                    break;

                case PromptKind.SelectUnselect:
                    GUILayout.Label($"Select cards one at a time ({p.Unselect.Count} chosen, need {p.Min}-{p.Max}). Click a chosen card to undo.");
                    for (int i = 0; i < p.Cards.Count; i++)
                        if (GUILayout.Button(Name(p.Cards[i].Code))) { Reply(Prompt.UnselectPick(i)); return; }
                    for (int i = 0; i < p.Unselect.Count; i++)
                        if (GUILayout.Button($"[chosen] {Name(p.Unselect[i].Code)}")) { Reply(Prompt.UnselectPick(p.Cards.Count + i)); return; }
                    if ((p.Finishable || p.Cancelable) && GUILayout.Button(p.Finishable ? "Finish" : "Cancel")) Reply(Prompt.Cancel);
                    break;

                case PromptKind.SelectTribute:
                case PromptKind.SelectCard:
                    GUILayout.Label(p.Kind == PromptKind.SelectTribute ? $"Tribute at least {p.Min} (max {p.Max})" : $"Select {p.Min}-{p.Max} card(s)");
                    for (int i = 0; i < p.Cards.Count; i++)
                    {
                        bool on = _picked.Contains(i);
                        if (GUILayout.Toggle(on, Name(p.Cards[i].Code)) != on)
                        {
                            if (on) _picked.Remove(i);
                            else if (p.Kind == PromptKind.SelectTribute || _picked.Count < p.Max) _picked.Add(i);
                        }
                    }
                    GUI.enabled = SelectionValid(p);
                    if (GUILayout.Button("Confirm"))
                    {
                        var idx = new List<int>(_picked); idx.Sort();
                        Reply(Prompt.CardIndices(idx));
                    }
                    GUI.enabled = true;
                    if (p.Cancelable && GUILayout.Button("Cancel")) Reply(Prompt.Cancel);
                    break;

                case PromptKind.SelectChain:
                    GUILayout.Label("Chain an effect?");
                    for (int i = 0; i < p.Cards.Count; i++)
                        if (GUILayout.Button($"{Name(p.Cards[i].Code)}  {_cards.Describe(p.Descriptions[i])}")) { Reply(Prompt.Int(i)); return; }
                    if (!p.Forced && GUILayout.Button("Don't chain")) Reply(Prompt.Cancel);
                    break;
            }
        }

        // Tributes count by release_param, so validity is a sum; plain card selects count items.
        bool SelectionValid(Prompt p)
        {
            if (p.Kind != PromptKind.SelectTribute) return _picked.Count >= p.Min && _picked.Count <= p.Max;
            int total = 0; foreach (var i in _picked) total += p.ReleaseParams[i];
            return _picked.Count <= p.Max && total >= p.Min;
        }

        // Zone picker: own monster zones (0-6) and spell/trap zones (0-7); opponent zones appear only if unblocked.
        readonly List<(byte player, byte loc, byte seq)> _zones = new();

        void DrawPlace(Prompt p)
        {
            GUILayout.Label($"Choose {p.PlaceCount} zone(s) ({_zones.Count} chosen)");
            for (byte side = 0; side < 2; side++)
            {
                bool own = side == 0;
                byte player = (byte)(own ? _human : 1-_human);
                foreach (var monster in new[] { true, false })
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{(own ? "You" : "Opp")} {(monster ? "Monster" : "Spell/Trap")}", GUILayout.Width(130));
                    int n = monster ? 7 : 8;
                    for (byte seq = 0; seq < n; seq++)
                    {
                        bool blocked = (p.PlaceBlocked & Prompt.ZoneBit(own, monster, seq)) != 0;
                        byte loc = (byte)(monster ? OcgDuel.LocMzone : OcgDuel.LocSzone);
                        var key = (player, loc, seq);
                        bool chosen = _zones.Contains(key);
                        GUI.enabled = !blocked;
                        if (GUILayout.Toggle(chosen, seq.ToString(), "Button", GUILayout.Width(28)) != chosen)
                        {
                            if (chosen) _zones.Remove(key);
                            else if (_zones.Count < p.PlaceCount) _zones.Add(key);
                        }
                        GUI.enabled = true;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUI.enabled = _zones.Count == p.PlaceCount;
            if (GUILayout.Button("Confirm zone(s)")) { var r = Prompt.Places(_zones); _zones.Clear(); Reply(r); }
            GUI.enabled = true;
        }

        void OnDestroy() { if (_courtSkin) Destroy(_courtSkin); _session?.Dispose(); _coreCards?.Dispose(); _cards?.Dispose(); }
    }
}
