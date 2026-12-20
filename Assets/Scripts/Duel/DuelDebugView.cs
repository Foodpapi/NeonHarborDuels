using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// Minimal immediate-mode duel UI: LP, phase, your hand, and buttons for the idle command plus the common
    /// prompts (yes/no, effect yes/no, option, position, select card, chain). Prompts it cannot decode yet
    /// (sum, counter, sort, announce card) are declined with -1; the core may re-ask.
    /// A proper uGUI/UI Toolkit view replaces this later.
    /// </summary>
    public class DuelDebugView : MonoBehaviour
    {
        [SerializeField] string scriptsFolder = LocalDuelPaths.ScriptsDir;
        [SerializeField] string botName = "Harbor Bot";
        [SerializeField] string botDeck = "Blue-Eyes";
        [SerializeField] uint[] playerMain;
        [SerializeField] uint[] playerExtra;
        [SerializeField] bool autoStart = true;   // false when the overworld launches duels through Begin()
        System.Action<int> _onFinished;
        int _finishedWinner = -2;

        readonly DuelState _state = new();
        readonly object _lock = new();
        readonly List<byte[]> _incoming = new();
        readonly Queue<byte[]> _prompts = new();

        DuelSession _session;
        CdbCardSource _cards;
        string _status = "Starting...";

        // Current prompt, set on the main thread only.
        List<IdleOption> _idle;
        List<BattleOption> _battle;
        Prompt _prompt;
        readonly HashSet<int> _picked = new();
        ulong _announceMask;
        byte[] _undecoded;

        void Start() { if (autoStart) Begin(playerMain, playerExtra, botName, botDeck, null); }

        /// <summary>Starts a duel. onFinished(winner) runs on the main thread: 0 you, 1 bot, 2 draw.</summary>
        public void Begin(uint[] main, uint[] extra, string opponentName, string opponentDeck, System.Action<int> onFinished)
        {
            _onFinished = onFinished;
            _finishedWinner = -2;
            // Default to the Starter Deck: Pegasus preset when no deck is supplied.
            if ((main == null || main.Length == 0) && DeckListFile.TryLoadStarterDeckPegasus(out var starterMain, out var starterExtra))
            {
                main = starterMain;
                extra = starterExtra;
            }
            _cards = new CdbCardSource(LocalDuelPaths.CardsCdb);
            var scripts = new FolderScriptSource(scriptsFolder, Path.Combine(scriptsFolder, "official"));
            _session = new DuelSession(_cards, scripts, (main, extra));

            // Events arrive on the duel thread; queue them and apply on the main thread in Update().
            _session.Message += m => { lock (_lock) _incoming.Add(m); };
            _session.Prompt += p => { lock (_lock) _prompts.Enqueue(p); };
            _session.Failed += e => { lock (_lock) { _status = "Error: " + e.Message; _finishedWinner = -1; } };
            _session.Finished += w => { lock (_lock) { _status = w == 0 ? "You win" : w == 1 ? "Bot wins" : "Draw"; _finishedWinner = w; } };
            _session.Start(opponentName, opponentDeck);
            enabled = true;
        }

        /// <summary>Public so the world can show the duel's card names when it needs them.</summary>
        public bool IsRunning => _session != null;

        bool Busy => _idle != null || _battle != null || _prompt != null;

        void Update()
        {
            lock (_lock)
            {
                foreach (var m in _incoming) _state.Apply(m);
                _incoming.Clear();

                if (!Busy && _undecoded == null && _prompts.Count > 0)
                {
                    var msg = _prompts.Dequeue();
                    _picked.Clear();
                    if (msg[0] == Msg.SelectIdleCmd) { _idle = IdleCommand.Parse(msg, out _); _status = "Your move"; }
                    else if (msg[0] == Msg.SelectBattleCmd) { _battle = BattleCommand.Parse(msg, out _); _status = "Battle Phase"; }
                    else if ((_prompt = Prompt.Parse(msg)) != null) _status = "Choose";
                    else _undecoded = msg;
                }
            }

            int done; lock (_lock) done = _finishedWinner;
            if (done > -2 && _session != null && _prompts.Count == 0 && !Busy)
            {
                // Show the result for a moment, then hand control back to the world (-1 = error).
                _finishAt = _finishAt < 0 ? Time.unscaledTime + 2f : _finishAt;
                if (Time.unscaledTime >= _finishAt) EndDuel(done);
            }

            if (_undecoded != null)
            {
                _status = $"Declining undecoded prompt {_undecoded[0]}";
                _undecoded = null;
                _session.Respond(Prompt.Cancel);
            }
        }

        float _finishAt = -1f;

        void EndDuel(int winner)
        {
            _session?.Dispose(); _session = null;
            _cards?.Dispose(); _cards = null;
            _finishAt = -1f; _finishedWinner = -2;
            var cb = _onFinished; _onFinished = null;
            enabled = false;
            cb?.Invoke(winner);
        }

        string Name(uint code) => _cards.Name(code);

        void Reply(byte[] response)
        {
            _idle = null; _battle = null; _prompt = null; _picked.Clear(); _zones.Clear(); _announceMask = 0;
            _session.Respond(response);
        }

        void OnGUI()
        {
            if (_session == null) return;
            GUILayout.BeginArea(new Rect(10, 10, 760, Screen.height - 20));
            GUILayout.Label($"{_status}   Turn {_state.TurnCount}  Phase 0x{_state.Phase:X}");
            GUILayout.Label($"You {_state.LifePoints[0]} LP   |   Bot {_state.LifePoints[1]} LP");

            var sb = new StringBuilder("Hand: ");
            foreach (var c in _state.Zone(0, (byte)OcgDuel.LocHand)) sb.Append(Name(c)).Append(" | ");
            GUILayout.Label(sb.ToString());
            GUILayout.Label($"Bot hand: {_state.Zone(1, (byte)OcgDuel.LocHand).Count} cards");
            DrawBoard();

            if (_state.HasAttack) GUILayout.Label($"Last attack: slot {_state.LastAttacker.Sequence} -> {(_state.LastTarget.Location == 0 ? "direct" : "slot " + _state.LastTarget.Sequence)}");
            if (_idle != null) DrawIdle();
            else if (_battle != null) DrawBattle();
            else if (_prompt != null) DrawPrompt();
            GUILayout.EndArea();
        }

        string Cell(FieldCard c)
        {
            if (!c.Present) return "-";
            var n = c.FaceDown ? "(set)" : Name(c.Code);
            if (n.Length > 11) n = n.Substring(0, 10) + "…";
            return (c.Defense ? "[DEF] " : "") + n + (c.Overlays > 0 ? $" +{c.Overlays}" : "");
        }

        // Opponent rows on top, you at the bottom. Slot numbers match the zone picker.
        void DrawBoard()
        {
            foreach (int p in new[] { 1, 0 })
            {
                foreach (var monster in p == 1 ? new[] { false, true } : new[] { true, false })
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(p == 0 ? (monster ? "You M" : "You S/T") : (monster ? "Opp M" : "Opp S/T"), GUILayout.Width(60));
                    int n = monster ? DuelState.MonsterSlots : DuelState.SpellSlots;
                    for (int i = 0; i < n; i++)
                        GUILayout.Box(Cell(monster ? _state.Monster(p, i) : _state.Spell(p, i)), GUILayout.Width(74), GUILayout.Height(34));
                    GUILayout.EndHorizontal();
                }
                GUILayout.Label($"   Grave {_state.Zone(p, (byte)OcgDuel.LocGrave).Count}  Banished {_state.Zone(p, (byte)OcgDuel.LocRemoved).Count}  Deck {_state.Zone(p, (byte)OcgDuel.LocDeck).Count}");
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
                byte player = (byte)(own ? 0 : 1);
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

        void OnDestroy() { _session?.Dispose(); _cards?.Dispose(); }
    }
}
