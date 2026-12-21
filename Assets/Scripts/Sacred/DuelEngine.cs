using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonHarbor.Sacred
{
    public enum Phase { Draw, Standby, Main1, Battle, Main2, End }

    public enum CardPosition { Attack, Defense }

    public enum PromptKind { Chain, SelectCard, SelectPosition, SelectTribute, HandLimit }

    /// <summary>A card in play. Mutable per-duel state lives here; static data lives on <see cref="CardDef"/>.</summary>
    public sealed class DuelCard
    {
        static int _nextUid;

        public readonly int Uid = ++_nextUid;
        public readonly CardDef Def;

        public bool FaceUp;
        public CardPosition Position = CardPosition.Attack;
        public int SetOnTurn = -1, LastDetach = -1, LastQuick = -1;
        public bool Set;                    // set (face-down) in a spell/trap zone
        public bool SummonedThisTurn;
        public bool NormalSummonedThisTurn;
        public bool AttackedThisTurn;
        public bool PositionChangedThisTurn;
        public bool PiercingThisTurn;
        public bool Negated;
        public int LastingAtk;
        public int TempAtk;                 // this-turn ATK delta
        public int EquipAtk;                // equip spell bonus
        public int Materials;               // Xyz material count
        public readonly List<DuelCard> MaterialCards = new List<DuelCard>();
        public int EquipTargetUid = -1;     // equip spell -> monster uid

        public DuelCard(CardDef def) { Def = def; }

        public bool IsMonster => Def.IsMonster;
        public int LevelOrRank => Def.level;
        public bool DefensePosition => Position == CardPosition.Defense;
    }

    /// <summary>One player's zones and cards.</summary>
    public sealed class Field
    {
        public readonly int Owner;
        public readonly List<DuelCard> Deck = new List<DuelCard>();
        public readonly List<DuelCard> Hand = new List<DuelCard>();
        public readonly DuelCard[] Monsters = new DuelCard[DuelEngine.MonsterSlots];
        public readonly DuelCard[] Spells = new DuelCard[DuelEngine.SpellSlots];
        public DuelCard FieldSpell;
        public readonly DuelCard[] Pendulum = new DuelCard[2];
        public readonly List<DuelCard> Grave = new List<DuelCard>();
        public readonly List<DuelCard> Banished = new List<DuelCard>();
        public readonly List<DuelCard> Extra = new List<DuelCard>();
        public int LP = 8000;

        public Field(int owner) { Owner = owner; }

        public int MonsterCount { get { int n = 0; for (int i = 0; i < Monsters.Length; i++) if (Monsters[i] != null) n++; return n; } }
        public int SpellCount { get { int n = 0; for (int i = 0; i < Spells.Length; i++) if (Spells[i] != null) n++; return n; } }
    }

    public sealed class ChainLink
    {
        public int Owner;
        public DuelCard Card;
        public int FromZone = -1;          // -1 = hand, otherwise spell/trap zone index
        public int HandIndex = -1;
        public EffectDef Effect;
        public int TargetZone = -1;
        public DuelCard Target;
        public bool IsAttack;
        public int AttackTargetSide = -1;
        public int AttackTargetZone = -1;
        public bool Negated;
    }

    public sealed class PromptOption
    {
        public string Label;
        public DuelCard Card;
        public int Zone = -1;
        public int HandIndex = -1;
        public EffectDef Effect;
    }

    /// <summary>A decision the engine needs from a player. The UI (or AI) calls <see cref="DuelEngine.ResolvePrompt"/>.</summary>
    public sealed class DuelPrompt
    {
        public PromptKind Kind;
        public int Player;
        public string Text = "";
        public List<PromptOption> Options = new List<PromptOption>();
        public List<DuelCard> Candidates = new List<DuelCard>();
        public int Min = 1, Max = 1;
        public int HandIndex = -1;
        public DuelCard Card;
        public int Zone = -1;
    }

    /// <summary>
    /// Self-contained modern-rules (Master Rule 5) duel engine. Pure C#, so it runs in the editor and in a
    /// player build with only the JSON codex - no native library required.
    /// </summary>
    public sealed class DuelEngine
    {
        public const int MonsterSlots = 6; // 0..4 main, 5 assigned extra zone
        bool normalUsed, pendulumUsed;
        public const int SpellSlots = 5;
        public const int MaxHand = 6;
        public const int OpeningHand = 5;

        public readonly Field[] Sides = { new Field(0), new Field(1) };

        // Story-only rule. Ordinary matches start with zero captive memories.
        public int CaptiveMemories { get; private set; }
        int releaseTurn = -1;
        public void BeginConcordance() { CaptiveMemories = 3; releaseTurn = -1; }
        public bool CanRelease => CaptiveMemories > 0 && TurnPlayer == 0 && releaseTurn != TurnNumber &&
            !GameOver && Pending == null && (Phase == Phase.Main1 || Phase == Phase.Main2);
        public void ReleaseMemory()
        {
            if (!CanRelease) return;
            releaseTurn = TurnNumber;
            CaptiveMemories--;
            Sides[0].LP += 500;
            Log?.Invoke("Hearthbound: returned a memory. +500 LP.");
            Changed?.Invoke();
        }

        public int TurnPlayer;
        public int TurnNumber;
        public Phase Phase = Phase.Draw;
        public int Winner = -1;
        public bool GameOver;
        public bool AwaitingResponse;
        public int RespondingPlayer = -1;

        public DuelPrompt Pending;
        public readonly List<ChainLink> Chain = new List<ChainLink>();

        public event Action Changed;
        // Capture the destination before a one-shot spell can resolve and leave play.
        public event Action<int,DuelCard,int,bool> CardPlayed;
        public event Action<int,DuelCard> CardDrawn;
        public event Action<int,DuelCard,List<DuelCard>> Piled;

        void AddToPile(Field field,List<DuelCard> pile,DuelCard card)
        {
            pile.Add(card);
            Piled?.Invoke(field.Owner,card,pile);
        }
        public event Action<string> Log;
        public event Action<DuelPrompt> Prompt;

        readonly System.Random _rng;
        bool _resolving;

        public DuelEngine(CardCodex codex, int seed = 0)
        {
            Codex = codex;
            _rng = seed == 0 ? NeonHarbor.Duel.OpeningShuffle.FreshRandom() : new System.Random(seed);
        }

        public CardCodex Codex { get; private set; }

        // ---------------------------------------------------------------- setup

        public void LoadDeck(int side, IEnumerable<int> main, IEnumerable<int> extra)
        {
            var f = Sides[side];
            f.Deck.Clear(); f.Extra.Clear();
            if (main != null)
                foreach (int id in main) { var d = Codex.Get(id); if (d != null) f.Deck.Add(new DuelCard(d)); }
            if (extra != null)
                foreach (int id in extra) { var d = Codex.Get(id); if (d != null) f.Extra.Add(new DuelCard(d)); }
            Shuffle(f.Deck);
            Shuffle(f.Extra);
        }

        public void Shuffle(List<DuelCard> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        public void Start() => Start(0);

        public void Start(int firstPlayer)
        {
            if (firstPlayer<0 || firstPlayer>1) throw new ArgumentOutOfRangeException(nameof(firstPlayer));
            for (int s = 0; s < 2; s++)
            {
                for (int i = 0; i < OpeningHand && Sides[s].Deck.Count > 0; i++) DrawCard(s, true);
                foreach (var c in Sides[s].Hand) c.FaceUp = false;
            }
            TurnNumber = 0;
            StartTurn(firstPlayer);
        }

        void StartTurn(int side)
        {
            TurnPlayer = side;
            TurnNumber++;
            normalUsed = pendulumUsed = false;
            Phase = Phase.Draw;
            ResetTurnFlags(side);
            foreach (var m in OwnMonsters(1 - side))
            {
                m.TempAtk = 0;
                m.PiercingThisTurn = false;
            }
            // The opening hand is 5 cards, so the very first turn does not draw.
            if (TurnNumber > 1) DrawCard(side);
            Phase = Phase.Standby;
            Log?.Invoke($"-- Turn {TurnNumber}: player {side + 1} --");
            Changed?.Invoke();
        }

        void ResetTurnFlags(int side)
        {
            var f = Sides[side];
            for (int i = 0; i < MonsterSlots; i++)
            {
                var m = f.Monsters[i];
                if (m == null) continue;
                m.SummonedThisTurn = false;
                m.NormalSummonedThisTurn = false;
                m.AttackedThisTurn = false;
                m.PositionChangedThisTurn = false;
                m.PiercingThisTurn = false;
                m.TempAtk = 0;
            }
            for (int i = 0; i < SpellSlots; i++)
            {
                var s = f.Spells[i];
                if (s != null) s.SummonedThisTurn = false;
            }
        }

        // ---------------------------------------------------------------- draw

        public void DrawCard(int side, bool silent = false)
        {
            var f = Sides[side];
            if (f.Deck.Count == 0)
            {
                GameOver = true;
                Winner = side == 1 && CaptiveMemories > 0 ? 1 : 1 - side;
                Log?.Invoke($"Player {side + 1} cannot draw. Duel ends.");
                Changed?.Invoke();
                return;
            }
            var card = f.Deck[f.Deck.Count - 1];
            f.Deck.RemoveAt(f.Deck.Count - 1);
            card.FaceUp = false;
            card.Position = CardPosition.Attack;
            card.Set = false;
            f.Hand.Add(card);
            CardDrawn?.Invoke(side,card);
            if (!silent) Log?.Invoke($"Player {side + 1} draws a card.");
            Changed?.Invoke();
        }

        public void AdvancePhase()
        {
            if (GameOver || AwaitingResponse) return;
            switch (Phase)
            {
                case Phase.Draw: Phase = Phase.Standby; break;
                case Phase.Standby: Phase = Phase.Main1; break;
                case Phase.Main1: Phase = TurnNumber == 1 ? Phase.End : Phase.Battle; break;
                case Phase.Battle: Phase = Phase.Main2; break;
                case Phase.Main2: Phase = Phase.End; break;
                case Phase.End:
                    if (Sides[TurnPlayer].Hand.Count > MaxHand) { PromptHandLimit(); return; }
                    StartTurn(1 - TurnPlayer); return;
            }
            Log?.Invoke("Phase: " + Phase);
            Changed?.Invoke();
        }

        public void EndTurn()
        {
            if (GameOver || AwaitingResponse) return;
            Phase = Phase.End;
            AdvancePhase();
        }

        /// <summary>End phase hand limit: the turn player picks each card over six to discard.</summary>
        void PromptHandLimit()
        {
            var field = Sides[TurnPlayer];
            Pending = new DuelPrompt { Kind = PromptKind.HandLimit, Player = TurnPlayer, Text = "Hand limit (6): choose a card to discard" };
            foreach (var option in field.Hand)
                Pending.Options.Add(new PromptOption { Card = option, Label = option.Def.name });
            AwaitingResponse = true;
            RespondingPlayer = TurnPlayer;
            Log?.Invoke($"Player {TurnPlayer + 1} must discard down to {MaxHand} cards.");
            Prompt?.Invoke(Pending);
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- queries

        public int TributeCount(CardDef def)
        {
            if (def == null || !def.IsMonster) return 0;
            if (def.IsExtraDeck || def.IsRitual) return 0;
            if (def.level >= 7) return 2;
            if (def.level >= 5) return 1;
            return 0;
        }

        public int EffectiveAtk(int side, DuelCard c)
        {
            if (c == null || !c.Def.IsMonster) return 0;
            return Mathf.Max(0, c.Def.atk + c.LastingAtk + c.TempAtk + c.EquipAtk + ContinuousDelta(side, c));
        }

        public int EffectiveDef(int side, DuelCard c)
        {
            if (c == null || !c.Def.IsMonster) return 0;
            return Mathf.Max(0, c.Def.def);
        }

        int ContinuousDelta(int side, DuelCard c)
        {
            int delta = 0;
            for (int p = 0; p < 2; p++)
            {
                var fld = Sides[p];
                var fs = fld.FieldSpell;
                if (fs != null && fs.Def.effect != null && fs.Def.effect.action == EffectAction.FieldBoost &&
                    p == side && RaceMatches(fs.Def.effect.race, c.Def))
                    delta += fs.Def.effect.value;

                for (int i = 0; i < SpellSlots; i++)
                {
                    var s = fld.Spells[i];
                    if (s == null || s.Set || !s.FaceUp || s.Negated) continue;
                    var e = s.Def.effect;
                    if (e == null || e.trigger != EffectTrigger.Continuous) continue;
                    if (e.action == EffectAction.FieldBoost && p == side && RaceMatches(e.race, c.Def))
                        delta += e.value;
                    else if (e.action == EffectAction.ReduceAtkAll && e.target == EffectTarget.AllOpponentMonsters && p != side)
                        delta -= e.value;
                }
            }
            return delta;
        }

        /// <summary>
        /// A card filter written in the codex may name either a race (e.g. "Dragon") or an
        /// attribute (e.g. "WATER"); both are accepted so "add 1 WATER monster" works.
        /// </summary>
        public static bool RaceMatches(string filter, CardDef def)
        {
            if (def == null) return false;
            return FilterMatches(filter, def.race) || FilterMatches(filter, def.attribute);
        }

        public static bool RaceMatches(string filter, CardRace race)
        {
            return FilterMatches(filter, race);
        }

        static bool FilterMatches(string filter, Enum value)
        {
            return string.IsNullOrEmpty(filter) || string.Equals(filter, value.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        public List<DuelCard> OwnMonsters(int side)
        {
            var list = new List<DuelCard>();
            var m = Sides[side].Monsters;
            for (int i = 0; i < MonsterSlots; i++) if (m[i] != null) list.Add(m[i]);
            return list;
        }

        public List<DuelCard> OwnSpellTraps(int side)
        {
            var list = new List<DuelCard>();
            var s = Sides[side].Spells;
            for (int i = 0; i < SpellSlots; i++) if (s[i] != null) list.Add(s[i]);
            return list;
        }

        public int FirstFreeMonsterZone(int side)
        {
            var m = Sides[side].Monsters;
            for (int i = 0; i < 5; i++) if (m[i] == null) return i;
            return -1;
        }

        public int FirstFreeSpellZone(int side)
        {
            var s = Sides[side].Spells;
            for (int i = 0; i < SpellSlots; i++) if (s[i] == null) return i;
            return -1;
        }

        public int ZoneOfMonster(int side, DuelCard card)
        {
            var m = Sides[side].Monsters;
            for (int i = 0; i < MonsterSlots; i++) if (m[i] == card) return i;
            return -1;
        }

        public int ZoneOfSpell(int side, DuelCard card)
        {
            var s = Sides[side].Spells;
            for (int i = 0; i < SpellSlots; i++) if (s[i] == card) return i;
            return -1;
        }

        public IEnumerable<int> OwnMonsterZones(int side)
        {
            for (int i = 0; i < MonsterSlots; i++) if (Sides[side].Monsters[i] != null) yield return i;
        }

        public IEnumerable<int> OwnSpellZones(int side)
        {
            for (int i = 0; i < SpellSlots; i++) if (Sides[side].Spells[i] != null) yield return i;
        }

        // ---------------------------------------------------------------- summon

        public bool CanNormalSummon(int side, DuelCard card)
        {
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            if (card == null || !card.Def.IsMonster || card.Def.IsExtraDeck || card.Def.IsRitual) return false;
            int t = TributeCount(card.Def);
            return !normalUsed && (t == 0 ? FirstFreeMonsterZone(side) >= 0 :
                Sides[side].MonsterCount >= t && (FirstFreeMonsterZone(side) >= 0 || Sides[side].MonsterCount > 1));
        }

        public bool NormalSummon(int side, int handIndex, bool defense, int[] tributeZones = null)
        {
            var f = Sides[side];
            if (handIndex < 0 || handIndex >= f.Hand.Count) return false;
            var card = f.Hand[handIndex];
            if (defense) return SetMonster(side,handIndex);
            if (!CanNormalSummon(side, card)) { Log?.Invoke("You cannot normal summon that card now."); return false; }

            int tributes = TributeCount(card.Def);
            if (tributes > 0)
            {
                var chosen = tributeZones ?? AutoTribute(side, tributes);
                if (chosen == null || chosen.Length != tributes || new HashSet<int>(chosen).Count != tributes ||
                    Array.Exists(chosen, z => z < 0 || z >= MonsterSlots || f.Monsters[z] == null) ||
                    (FirstFreeMonsterZone(side) < 0 && !Array.Exists(chosen, z => z < 5))) return false;
                if (chosen == null) { Log?.Invoke("Not enough monsters to tribute."); return false; }
                foreach (int z in chosen) SendToGrave(side, z);
            }

            f.Hand.RemoveAt(handIndex);
            int zone = FirstFreeMonsterZone(side);
            if (zone < 0) { f.Hand.Add(card); Log?.Invoke("No monster zone available."); return false; }
            PlaceMonster(side, zone, card, defense ? CardPosition.Defense : CardPosition.Attack, true);
            normalUsed = true;
            card.NormalSummonedThisTurn = true;
            card.SummonedThisTurn = true;
            Log?.Invoke($"Player {side + 1} summons {card.Def.name}.");
            Changed?.Invoke();
            TriggerSummon(side, card);
            return true;
        }

        int[] AutoTribute(int side, int count)
        {
            var own = new List<KeyValuePair<int, DuelCard>>();
            var m = Sides[side].Monsters;
            for (int i = 0; i < MonsterSlots; i++) if (m[i] != null) own.Add(new KeyValuePair<int, DuelCard>(i, m[i]));
            own.Sort((a, b) => EffectiveAtk(side, a.Value).CompareTo(EffectiveAtk(side, b.Value)));
            if (own.Count < count) return null;
            var result = new int[count];
            for (int i = 0; i < count; i++) result[i] = own[i].Key;
            return result;
        }

        public bool SpecialSummonFromHand(int side, int handIndex, bool defense)
        {
            var f = Sides[side];
            if (handIndex < 0 || handIndex >= f.Hand.Count) return false;
            var card = f.Hand[handIndex];
            if (!card.Def.IsNormalMonster) return false;
            int zone = FirstFreeMonsterZone(side);
            if (zone < 0) { Log?.Invoke("No monster zone available."); return false; }
            f.Hand.RemoveAt(handIndex);
            PlaceMonster(side, zone, card, defense ? CardPosition.Defense : CardPosition.Attack, true);
            card.SummonedThisTurn = true;
            Log?.Invoke($"Player {side + 1} special summons {card.Def.name}.");
            Changed?.Invoke();
            TriggerSummon(side, card);
            return true;
        }

        public bool SpecialSummonFromGrave(int side, int graveIndex, bool defense, int levelMax = 99)
        {
            var f = Sides[side];
            if (graveIndex < 0 || graveIndex >= f.Grave.Count) return false;
            var card = f.Grave[graveIndex];
            if (!card.Def.IsMonster || card.Def.level > levelMax) return false;
            int zone = FirstFreeMonsterZone(side);
            if (zone < 0) return false;
            f.Grave.RemoveAt(graveIndex);
            PlaceMonster(side, zone, card, defense ? CardPosition.Defense : CardPosition.Attack, true);
            card.SummonedThisTurn = true;
            Log?.Invoke($"Player {side + 1} special summons {card.Def.name} from the graveyard.");
            Changed?.Invoke();
            TriggerSummon(side, card);
            return true;
        }

        public bool SummonFromExtra(int side, int extraIndex, int[] materialZones)
        {
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            var f = Sides[side];
            if (extraIndex < 0 || extraIndex >= f.Extra.Count) return false;
            var card = f.Extra[extraIndex];
            var def = card.Def;
            if (!def.IsExtraDeck || materialZones == null || materialZones.Length < 2 ||
                new HashSet<int>(materialZones).Count != materialZones.Length) return false;
            var materials = new List<DuelCard>();
            int tuners = 0, levels = 0;
            foreach (int z in materialZones)
            {
                if (z < 0 || z >= MonsterSlots) return false;
                var m = f.Monsters[z];
                if (m == null || (!m.FaceUp && !def.IsFusion)) return false;
                if ((def.IsXyz || def.IsSynchro) && (m.Def.IsLink || m.Def.IsXyz)) return false;
                if (def.IsXyz && m.LevelOrRank != def.level) return false;
                if (m.Def.IsTuner) tuners++;
                levels += m.LevelOrRank;
                materials.Add(m);
            }
            if (def.IsFusion && !FusionMatches(side, def, materialZones)) return false;
            if (def.IsSynchro && (tuners != 1 || levels != def.level)) return false;
            if ((def.IsXyz || def.IsLink) && materials.Count != 2) return false;
            int zone = -1;
            if (def.IsLink) zone = ArrowZone(f, materialZones);
            else for (int z = 0; z < MonsterSlots; z++)
                if (f.Monsters[z] == null || Array.IndexOf(materialZones,z) >= 0) { zone = z; break; }
            if (zone < 0) return false;
            foreach (int z in materialZones)
            {
                var m = f.Monsters[z];
                f.Monsters[z] = null;
                ReleaseOverlay(f, m);
                if (!def.IsXyz) LeaveMonster(f,m);
                else ClearMonsterState(f,m);
            }
            f.Extra.RemoveAt(extraIndex);
            PlaceMonster(side, zone, card, CardPosition.Attack, true);
            if (def.IsXyz)
            {
                card.Materials = materials.Count;
                card.MaterialCards.AddRange(materials);
            }
            card.SummonedThisTurn = true;
            Log?.Invoke($"Player {side + 1} extra summons {card.Def.name}.");
            Changed?.Invoke();
            TriggerSummon(side, card);
            return true;
        }

        // Each player uses a fixed extra zone over column 1 in their own view.
        static int ArrowZone(Field f, int[] spent)
        {
            if (f.Monsters[5] == null || Array.IndexOf(spent,5) >= 0) return 5;
            if (f.Monsters[5].Def.IsLink)
                foreach (int z in new[] { 0, 2 })
                    if (f.Monsters[z] == null || Array.IndexOf(spent,z) >= 0) return z;
            return -1;
        }

        void ReleaseOverlay(Field f, DuelCard c)
        {
            foreach (var material in c.MaterialCards) AddToPile(f,f.Grave,material);
            c.MaterialCards.Clear();
            c.Materials = 0;
        }

        void ClearMonsterState(Field f, DuelCard c)
        {
            for (int i = 0; i < SpellSlots; i++)
                if (f.Spells[i]?.EquipTargetUid == c.Uid) DestroySpell(f.Owner, i);
            c.LastingAtk = c.TempAtk = c.EquipAtk = 0;
            c.LastQuick = c.LastDetach = -1;
            c.PiercingThisTurn = c.Negated = false;
        }

        void LeaveMonster(Field f, DuelCard c)
        {
            ClearMonsterState(f,c);
            ReleaseOverlay(f,c);
            if (c.Def.IsPendulum) { c.FaceUp = true; AddToPile(f,f.Extra,c); }
            else AddToPile(f,f.Grave,c);
        }

        bool FusionMatches(int side, CardDef def, int[] zones)
        {
            var names = new List<string>();
            foreach (int z in zones)
            {
                if (z < 0 || z >= MonsterSlots) return false;
                var m = Sides[side].Monsters[z];
                if (m == null) return false;
                names.Add(m.Def.name);
            }
            if (def.materials == null || def.materials.Count == 0) return names.Count > 0;
            if (def.materials.Count != names.Count) return false;
            var remaining = new List<string>(def.materials);
            foreach (var n in names)
            {
                for (int i = 0; i < remaining.Count; i++)
                    if (string.Equals(remaining[i], n, StringComparison.OrdinalIgnoreCase)) { remaining.RemoveAt(i); break; }
            }
            return remaining.Count == 0;
        }

        void PlaceMonster(int side, int zone, DuelCard card, CardPosition pos, bool faceUp)
        {
            card.FaceUp = faceUp;
            card.Position = card.Def.IsLink ? CardPosition.Attack : pos;
            card.Set = false;
            Sides[side].Monsters[zone] = card;
            CardPlayed?.Invoke(side,card,zone,!faceUp);
        }

        public bool SetMonster(int side, int handIndex)
        {
            var f = Sides[side];
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            if (handIndex < 0 || handIndex >= f.Hand.Count) return false;
            var card = f.Hand[handIndex];
            if (!CanNormalSummon(side, card)) return false;
            int cost = TributeCount(card.Def);
            if (cost > 0)
            {
                var payment = AutoTribute(side, cost);
                if (payment == null || (FirstFreeMonsterZone(side) < 0 && !Array.Exists(payment, z => z < 5))) return false;
                foreach (int z in payment) SendToGrave(side, z);
            }
            int zone = FirstFreeMonsterZone(side);
            if (zone < 0) return false;
            f.Hand.RemoveAt(handIndex);
            card.FaceUp = false;
            card.Position = CardPosition.Defense;
            card.Set = true;
            card.SummonedThisTurn = true;
            Sides[side].Monsters[zone] = card;
            CardPlayed?.Invoke(side,card,zone,true);
            normalUsed = true;
            Log?.Invoke($"Player {side + 1} sets a monster.");
            Changed?.Invoke();
            return true;
        }

        /// <summary>Sets a trap (or any spell/trap) face-down in a free spell/trap zone.</summary>
        public bool SetSpellTrap(int side, int handIndex)
        {
            var f = Sides[side];
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            if (handIndex < 0 || handIndex >= f.Hand.Count) return false;
            var card = f.Hand[handIndex];
            if (!card.Def.IsTrap && !(card.Def.IsSpell && card.Def.RawKind != "Field")) return false;
            int zone = FirstFreeSpellZone(side);
            if (zone < 0) return false;
            f.Hand.RemoveAt(handIndex);
            card.FaceUp = false;
            card.Set = true;
            card.Position = CardPosition.Defense;
            card.SetOnTurn = TurnNumber;
            Sides[side].Spells[zone] = card;
            CardPlayed?.Invoke(side,card,zone,true);
            Log?.Invoke($"Player {side + 1} sets a card.");
            Changed?.Invoke();
            return true;
        }

        public bool FlipSummon(int side, int zone)
        {
            var f = Sides[side];
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            var card = f.Monsters[zone];
            if (card == null || card.FaceUp || !card.Set || card.SummonedThisTurn || card.PositionChangedThisTurn) return false;
            card.Set = false;
            card.FaceUp = true;
            card.Position = CardPosition.Attack;
            Log?.Invoke($"Player {side + 1} flip summons {card.Def.name}.");
            Changed?.Invoke();
            TriggerFlip(side, card);
            TriggerSummon(side, card);
            return true;
        }

        /// <summary>True if <see cref="ChangePosition"/> would currently succeed for this monster.</summary>
        public bool ChangePositionWouldWork(int side, int zone)
        {
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            var card = Sides[side].Monsters[zone];
            if (card == null || !card.FaceUp) return false;
            if (card.Def.IsLink || card.SummonedThisTurn || card.AttackedThisTurn || card.PositionChangedThisTurn) return false;
            return !(card.DefensePosition && card.SummonedThisTurn);
        }

        public bool ChangePosition(int side, int zone)
        {
            var f = Sides[side];
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            var card = f.Monsters[zone];
            if (card == null || !card.FaceUp) return false;
            if (card.Def.IsLink || card.SummonedThisTurn || card.AttackedThisTurn || card.PositionChangedThisTurn) return false;
            if (card.DefensePosition && card.SummonedThisTurn) return false;
            card.Position = card.DefensePosition ? CardPosition.Attack : CardPosition.Defense;
            card.PositionChangedThisTurn = true;
            Log?.Invoke($"Player {side + 1} changes {card.Def.name} to {(card.DefensePosition ? "defense" : "attack")} position.");
            Changed?.Invoke();
            return true;
        }

        // ---------------------------------------------------------------- spells / traps

        public bool CanActivateFromHand(int side, DuelCard card)
        {
            if (GameOver || _resolving || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            if (card == null || !card.Def.IsSpell) return false;
            var f = Sides[side];
            var effect = card.Def.effect;
            if (effect == null) return false;
            if (effect.action == EffectAction.BanishDraw && (f.Grave.Count == 0 || f.Deck.Count == 0)) return false;
            if (effect.action == EffectAction.SpecialSummonHand &&
                (f.MonsterCount != 0 || !f.Hand.Exists(c => c.Def.IsNormalMonster && c.Def.level <= effect.levelMax))) return false;
            if (effect.action == EffectAction.Draw && f.Deck.Count < effect.value) return false;
            if (effect.action == EffectAction.Search && !f.Deck.Exists(c => c.Def.IsMonster && RaceMatches(effect.race,c.Def))) return false;
            var k = card.Def.RawKind;
            return k == "Normal" || k == "QuickPlay" || k == "Continuous" || k == "Equip" || k == "Field" || k == "Ritual";
        }

        public bool ActivateSpell(int side, int handIndex)
        {
            var f = Sides[side];
            if (handIndex < 0 || handIndex >= f.Hand.Count) return false;
            var card = f.Hand[handIndex];
            if (!CanActivateFromHand(side, card)) { Log?.Invoke("You cannot activate that spell now."); return false; }

            var eff = card.Def.effect;
            if (eff == null) return false;

            if (card.Def.RawKind == "Ritual" && !ResolveRitualSummon(side,card,true)) return false;

            int target = -1;
            if (eff.action == EffectAction.Equip || eff.action == EffectAction.BoostAtk || eff.action == EffectAction.Pierce)
            {
                target = AutoTargetMonster(side, eff.target);
                if (target < 0) { Log?.Invoke("No valid target."); return false; }
            }

            if (card.Def.RawKind != "Field" && FirstFreeSpellZone(side) < 0) return false;

            AddChain(new ChainLink { Owner = side, Card = card, HandIndex = handIndex, Effect = eff, TargetZone = target });
            OpenResponse(1 - side);
            return true;
        }

        public bool CanActivateSet(int side, int zone)
        {
            if (GameOver || _resolving || AwaitingResponse || side != TurnPlayer ||
                (Phase != Phase.Main1 && Phase != Phase.Main2) || zone < 0 || zone >= SpellSlots) return false;
            var c = Sides[side].Spells[zone];
            if (c == null || !c.Set || c.Def.effect == null) return false;
            if (c.SetOnTurn == TurnNumber && (c.Def.IsTrap || c.Def.RawKind == "QuickPlay")) return false;
            return c.Def.IsTrap ? c.Def.effect.trigger == EffectTrigger.Continuous : CanActivateFromHand(side,c);
        }

        public bool ActivateSetCard(int side, int zone)
        {
            if (!CanActivateSet(side,zone)) return false;
            var f = Sides[side];
            var card = f.Spells[zone];
            if (card.Def.IsTrap)
            {
                AddChain(new ChainLink { Owner = side, Card = card, FromZone = zone, Effect = card.Def.effect });
                OpenResponse(1-side);
                return true;
            }
            // Reuse the hand activation checks, restoring the exact slot on failure.
            f.Spells[zone] = null;
            f.Hand.Add(card);
            if (ActivateSpell(side,f.Hand.Count-1)) return true;
            f.Hand.Remove(card);
            f.Spells[zone] = card;
            return false;
        }

        bool ResolveRitualSummon(int side, DuelCard spell, bool validateOnly)
        {
            var f = Sides[side];
            var eff = spell.Def.effect;
            var monsterDef = Codex != null ? Codex.Get(eff.cardId) : null;
            if (monsterDef == null) { Log?.Invoke("Ritual monster not found."); return false; }
            var monster = f.Hand.Find(c => c.Def == monsterDef);
            if (monster == null) { Log?.Invoke("You do not have the ritual monster in hand."); return false; }

            var materials = new List<DuelCard>();
            int total = 0, need = monsterDef.level;
            foreach (var c in f.Hand)
            {
                if (total >= need) break;
                if (c == monster || !c.Def.IsMonster) continue;
                if (c.Def.IsXyz || c.Def.IsLink) continue;
                total += c.LevelOrRank; materials.Add(c);
            }
            foreach (int z in OwnMonsterZones(side))
            {
                if (total >= need) break;
                var c = f.Monsters[z];
                if (c.Def.IsXyz || c.Def.IsLink) continue;
                total += c.LevelOrRank; materials.Add(c);
            }
            if (total < need) { Log?.Invoke("Not enough ritual materials."); return false; }

            if (FirstFreeMonsterZone(side) < 0 && !materials.Exists(m => ZoneOfMonster(side,m) >= 0 && ZoneOfMonster(side,m) < 5)) return false;
            if (validateOnly) return true;
            f.Hand.Remove(monster);
            foreach (var m in materials)
            {
                if (f.Hand.Remove(m)) AddToPile(f,f.Grave,m);
                else SendToGrave(side,ZoneOfMonster(side,m));
            }
            int zone = FirstFreeMonsterZone(side);
            if (zone < 0) return false;
            PlaceMonster(side, zone, monster, CardPosition.Attack, true);
            monster.SummonedThisTurn = true;
            Log?.Invoke($"Player {side + 1} ritual summons {monster.Def.name}.");
            Changed?.Invoke();
            TriggerSummon(side, monster);
            return true;
        }

        int AutoTargetMonster(int side, EffectTarget target)
        {
            var own = OwnMonsters(side);
            var opp = OwnMonsters(1 - side);
            switch (target)
            {
                case EffectTarget.OpponentMonster: return PickZone(1 - side, opp);
                case EffectTarget.OwnMonster: return PickZone(side, own);
                case EffectTarget.AnyMonster:
                    { int z = PickZone(1 - side, opp); return z >= 0 ? z : PickZone(side, own); }
                default: return -1;
            }
        }

        int PickZone(int side, List<DuelCard> cards)
        {
            var m = Sides[side].Monsters;
            DuelCard best = null; int bestZone = -1;
            foreach (var c in cards)
            {
                for (int i = 0; i < MonsterSlots; i++)
                {
                    if (m[i] != c) continue;
                    if (best == null || EffectiveAtk(side, c) > EffectiveAtk(side, best)) { best = c; bestZone = i; }
                }
            }
            return bestZone;
        }

        // ---------------------------------------------------------------- chain

        bool CanQuick(int side, DuelCard m)
        {
            var e = m?.Def.effect;
            return e != null && e.trigger == EffectTrigger.Quick && m.FaceUp && !m.Negated &&
                m.LastQuick != TurnNumber && !Chain.Exists(l => !l.IsAttack && l.Card == m) &&
                (e.action != EffectAction.Draw || Sides[side].Deck.Count >= e.value) &&
                (e.action != EffectAction.DetachDestroy || (m.MaterialCards.Count > 0 && Sides[1-side].MonsterCount > 0));
        }

        public bool CanActivateMonster(int side, int zone)
        {
            return !GameOver && !_resolving && !AwaitingResponse && TurnPlayer == side &&
                (Phase == Phase.Main1 || Phase == Phase.Main2) && zone >= 0 && zone < MonsterSlots &&
                CanQuick(side,Sides[side].Monsters[zone]);
        }

        public bool ActivateMonster(int side, int zone)
        {
            if (!CanActivateMonster(side,zone)) return false;
            var m = Sides[side].Monsters[zone];
            AddChain(new ChainLink { Owner = side, Card = m, FromZone = zone, Effect = m.Def.effect });
            OpenResponse(1-side);
            return true;
        }

        void AddChain(ChainLink link)
        {
            var card = link.Card;
            var f = Sides[link.Owner];
            if (!link.IsAttack && link.Effect != null)
            {
                if (card.Def.IsMonster && link.Effect.trigger == EffectTrigger.Quick) card.LastQuick = TurnNumber;
                if (card.Def.IsSpell || card.Def.IsTrap)
                {
                    card.Set = false;
                    if (link.HandIndex >= 0)
                    {
                        f.Hand.Remove(card);
                        if (card.Def.RawKind != "Field")
                        {
                            link.FromZone = FirstFreeSpellZone(link.Owner);
                            f.Spells[link.FromZone] = card;
                        }
                        CardPlayed?.Invoke(link.Owner,card,link.FromZone,false);
                    }
                }
                var action = link.Effect.action;
                if (action == EffectAction.Equip || action == EffectAction.Pierce || action == EffectAction.BoostAtk)
                {
                    if (link.TargetZone < 0) link.TargetZone = AutoTargetMonster(link.Owner,link.Effect.target);
                    if (link.TargetZone >= 0) link.Target = f.Monsters[link.TargetZone];
                }
                if (action == EffectAction.DetachDestroy)
                {
                    AddToPile(f,f.Grave,card.MaterialCards[0]);
                    card.MaterialCards.RemoveAt(0);
                    card.Materials = card.MaterialCards.Count;
                    card.LastDetach = TurnNumber;
                }
                if (action == EffectAction.DestroyMonster || action == EffectAction.DetachDestroy)
                {
                    int opp = 1-link.Owner;
                    var choices = OwnMonsters(opp);
                    if (action == EffectAction.DestroyMonster) choices.RemoveAll(m => m.DefensePosition);
                    link.TargetZone = PickZone(opp,choices);
                    if (link.TargetZone >= 0) link.Target = Sides[opp].Monsters[link.TargetZone];
                }
            }
            Chain.Add(link);
            Log?.Invoke($"Player {link.Owner + 1} chains {link.Card.Def.name}.");
        }

        void OpenResponse(int responder)
        {
            if (_resolving) return;
            var options = GetChainableCards(responder);
            if (options.Count == 0) { ResolveChain(); return; }
            AwaitingResponse = true;
            RespondingPlayer = responder;
            Pending = new DuelPrompt { Kind = PromptKind.Chain, Player = responder, Text = "Respond?", Options = options };
            Prompt?.Invoke(Pending);
            Changed?.Invoke();
        }

        List<PromptOption> GetChainableCards(int side)
        {
            var list = new List<PromptOption>();
            var f = Sides[side];
            for (int i = 0; i < f.Hand.Count; i++)
            {
                var c = f.Hand[i];
                var he = c.Def.effect;
                bool needsMonster = he != null && (he.action == EffectAction.BoostAtk || he.action == EffectAction.Pierce || he.action == EffectAction.Equip);
                if (side == TurnPlayer && FirstFreeSpellZone(side) >= 0 && (!needsMonster || f.MonsterCount > 0) && !Chain.Exists(l => l.Card == c) && c.Def.IsSpell && c.Def.RawKind == "QuickPlay" && he != null)
                    list.Add(new PromptOption { Label = c.Def.name, Card = c, HandIndex = i, Effect = c.Def.effect });
            }
            for (int i = 0; i < SpellSlots; i++)
            {
                var c = f.Spells[i];
                if (c == null || !c.Set || c.SetOnTurn == TurnNumber || Chain.Exists(l => l.Card == c)) continue;
                var e = c.Def.effect;
                if (e == null) continue;
                // Attack-triggered traps can only be chained while an attack is actually pending.
                var last = Chain[Chain.Count-1];
                bool attackPending = Chain.Exists(l => l.IsAttack && l.Owner != side);
                if (e.action == EffectAction.NegateSpellTrap &&
                    (last.Owner == side || last.IsAttack || !(last.Card.Def.IsSpell || last.Card.Def.IsTrap || (last.Card.Def.IsPendulum && last.Effect == last.Card.Def.pendulumEffect)))) continue;
                if (e.action == EffectAction.BoostAtk && f.MonsterCount == 0) continue;
                bool chainable = (c.Def.IsTrap && (e.trigger == EffectTrigger.Quick
                                                || (e.trigger == EffectTrigger.OnAttackDeclared && attackPending)))
                                || (c.Def.IsSpell && e.trigger == EffectTrigger.Quick);
                if (chainable) list.Add(new PromptOption { Label = c.Def.name, Card = c, Zone = i, Effect = e });
            }
            // Monster effects here are ignition effects ("Once per turn:"), activated from the
            // monster menu on their controller's turn - not chainable like Quick Effects.
            if (Chain[Chain.Count-1].Card.Def.RawKind == "Counter")
                list.RemoveAll(o => o.Card.Def.RawKind != "Counter");
            return list;
        }

        public void ResolvePrompt(int choice)
        {
            if (Pending == null) return;
            var p = Pending;
            if ((p.Kind == PromptKind.SelectCard || p.Kind == PromptKind.HandLimit) && (choice < 0 || choice >= p.Options.Count)) return;
            Pending = null;
            AwaitingResponse = false;
            RespondingPlayer = -1;

            if (p.Kind == PromptKind.SelectCard || p.Kind == PromptKind.HandLimit)
            {
                var f = Sides[p.Player];
                var discard = p.Options[choice].Card;
                if (f.Hand.Remove(discard)) AddToPile(f,f.Grave,discard);
                if (p.Kind == PromptKind.HandLimit)
                {
                    if (f.Hand.Count > MaxHand) PromptHandLimit();
                    else StartTurn(1 - p.Player);
                }
                else ResolveChain();
                return;
            }
            if (p.Kind != PromptKind.Chain) return;
            if (choice < 0 || choice >= p.Options.Count) { ResolveChain(); return; }
            var opt = p.Options[choice];
            AddChain(new ChainLink { Owner = p.Player, Card = opt.Card, FromZone = opt.Zone, HandIndex = opt.HandIndex, Effect = opt.Effect, TargetZone = -1 });
            OpenResponse(1 - p.Player);
        }

        void ResolveChain()
        {
            _resolving = true;
            try
            {
                while (Chain.Count > 0)
                {
                    int i = Chain.Count - 1;
                    var link = Chain[i];
                    Chain.RemoveAt(i);
                    if (link.IsAttack)
                    {
                        if (!link.Negated) PerformBattle(link);
                        else Log?.Invoke("The attack is negated.");
                    }
                    else ResolveLink(link);
                    if (GameOver || Pending != null) break;
                }
            }
            finally
            {
                _resolving = false;
                if (Pending == null) Chain.Clear();
            }
            if (Pending != null) Prompt?.Invoke(Pending);
            Changed?.Invoke();
        }

        void ResolveLink(ChainLink link)
        {
            var card = link.Card;
            if (card == null) return;
            var f = Sides[link.Owner];
            var e = link.Effect;
            if (e == null) return;
            bool negated = link.Negated || card.Negated;
            bool inSlot = link.FromZone >= 0 && link.FromZone < SpellSlots && f.Spells[link.FromZone] == card;
            if (card.Def.IsPendulum && e == card.Def.pendulumEffect)
            {
                if (!inSlot) return;
                if (negated)
                {
                    f.Spells[link.FromZone] = null;
                    f.Pendulum[link.FromZone / 4] = null;
                    AddToPile(f,f.Grave,card);
                }
                else ApplyEffect(link.Owner,card,e,-1);
                return;
            }
            if (!negated && card.Def.RawKind == "Field")
            {
                if (f.FieldSpell != null) AddToPile(f,f.Grave,f.FieldSpell);
                f.FieldSpell = card;
                card.FaceUp = true;
                return;
            }
            if (!negated && inSlot && e.trigger == EffectTrigger.Continuous)
            {
                card.FaceUp = true;
                return;
            }
            if (!negated && e.trigger != EffectTrigger.Continuous)
            {
                if (e.action == EffectAction.RitualSummon) ResolveRitualSummon(link.Owner,card,false);
                else if (e.trigger == EffectTrigger.OnMonsterDestroyed)
                {
                    int index = f.Grave.IndexOf(link.Target);
                    if (index >= 0) SpecialSummonFromGrave(link.Owner,index,true,e.levelMax);
                }
                else if (e.action == EffectAction.Equip)
                {
                    if (inSlot && link.Target != null && f.Monsters[link.TargetZone] == link.Target)
                    {
                        card.FaceUp = true;
                        card.EquipTargetUid = link.Target.Uid;
                        link.Target.EquipAtk += e.value;
                        return;
                    }
                }
                else if (e.action == EffectAction.DestroyMonster || e.action == EffectAction.DetachDestroy)
                {
                    if (link.Target != null && Sides[1-link.Owner].Monsters[link.TargetZone] == link.Target &&
                        (e.action != EffectAction.DestroyMonster || !link.Target.DefensePosition))
                        ApplyEffect(link.Owner,card,e,link.TargetZone);
                }
                else if (link.Target == null || f.Monsters[link.TargetZone] == link.Target)
                    ApplyEffect(link.Owner,card,e,link.TargetZone);
            }
            if (!card.Def.IsSpell && !card.Def.IsTrap) return;
            if (inSlot) f.Spells[link.FromZone] = null;
            if ((inSlot || card.Def.RawKind == "Field") && !f.Grave.Contains(card)) AddToPile(f,f.Grave,card);
        }

        /// <summary>
        /// Activates a pendulum monster from the hand into a pendulum scale, resolving its pendulum effect once.
        /// A scale is required on both sides before pendulum summoning becomes available.
        /// </summary>
        public bool ActivatePendulum(int side, int handIndex)
        {
            var f = Sides[side];
            if (GameOver || AwaitingResponse || TurnPlayer != side) return false;
            if (Phase != Phase.Main1 && Phase != Phase.Main2) return false;
            if (handIndex < 0 || handIndex >= f.Hand.Count) return false;
            var card = f.Hand[handIndex];
            if (!card.Def.IsPendulum || card.Def.pendulumEffect?.trigger != EffectTrigger.OnActivate) return false;
            int scale = card.Def.pendulumScale;
            if (scale < 1 || scale > 12) return false;
            int slot = f.Spells[0] == null ? 0 : f.Spells[4] == null ? 1 : -1;
            if (slot < 0) { Log?.Invoke("No free pendulum scale."); return false; }
            f.Hand.RemoveAt(handIndex);
            card.FaceUp = true;
            card.Set = false;
            f.Pendulum[slot] = card;
            f.Spells[slot * 4] = card;
            CardPlayed?.Invoke(side,card,slot*4,false);
            Log?.Invoke($"Player {side + 1} sets a pendulum scale ({scale}).");
            Changed?.Invoke();
            AddChain(new ChainLink { Owner = side, Card = card, Effect = card.Def.pendulumEffect, FromZone = slot*4 });
            OpenResponse(1-side);
            return true;
        }

        public bool CanSwing(int side, DuelCard card)
        {
            var f = Sides[side];
            if (pendulumUsed || GameOver || AwaitingResponse || TurnPlayer != side ||
                (Phase != Phase.Main1 && Phase != Phase.Main2) || f.Pendulum[0] == null || f.Pendulum[1] == null ||
                !card.Def.IsNormalMonster) return false;
            int a = f.Pendulum[0].Def.pendulumScale, b = f.Pendulum[1].Def.pendulumScale;
            return card.Def.level > Math.Min(a,b) && card.Def.level < Math.Max(a,b) &&
                ((f.Hand.Contains(card) && FirstFreeMonsterZone(side) >= 0) ||
                (f.Extra.Contains(card) && card.FaceUp && card.Def.IsPendulum && ArrowZone(f,Array.Empty<int>()) >= 0));
        }

        public bool Swing(int side, List<DuelCard> picks)
        {
            var f = Sides[side];
            if (picks.Count == 0 || new HashSet<DuelCard>(picks).Count != picks.Count) return false;
            var slots = new List<int>();
            foreach (var c in picks)
            {
                if (!CanSwing(side,c)) return false;
                int zone = -1;
                if (f.Extra.Contains(c))
                {
                    foreach (int z in new[] {5,0,2})
                        if (f.Monsters[z] == null && !slots.Contains(z) &&
                            (z == 5 || (f.Monsters[5] != null && f.Monsters[5].Def.IsLink))) { zone=z; break; }
                }
                else for (int z=4; z>=0; z--)
                    if (f.Monsters[z] == null && !slots.Contains(z)) { zone=z; break; }
                if (zone < 0) { Log?.Invoke("Choose fewer monsters."); return false; }
                slots.Add(zone);
            }
            pendulumUsed = true;
            for (int i=0; i<picks.Count; i++)
            {
                var c = picks[i];
                f.Hand.Remove(c); f.Extra.Remove(c);
                PlaceMonster(side,slots[i],c,CardPosition.Attack,true);
                c.SummonedThisTurn = true;
            }
            foreach (var c in picks)
                if (c.Def.effect?.trigger == EffectTrigger.OnSummon)
                    AddChain(new ChainLink { Owner = side, Card = c, FromZone = ZoneOfMonster(side,c), Effect = c.Def.effect });
            if (Chain.Count > 0) OpenResponse(1-side);
            Changed?.Invoke();
            return true;
        }

        public bool HasPendulumScale(int side, int scale)
        {
            return scale >= 1 && scale <= 5 ? Sides[side].Pendulum[0] != null : Sides[side].Pendulum[1] != null;
        }

        // ---------------------------------------------------------------- effects

        void ApplyEffect(int side, DuelCard card, EffectDef eff, int targetZone)
        {
            Log?.Invoke(card.Def.name + ": " + eff.action + ".");
            switch (eff.action)
            {
                case EffectAction.Damage: Damage(1 - side, eff.value); break;
                case EffectAction.Heal: Sides[side].LP += eff.value; break;
                case EffectAction.Draw:
                    for (int i = 0; i < eff.value && !GameOver; i++) DrawCard(side);
                    var field = Sides[side];
                    if (eff.discard == 1 && !GameOver && field.Hand.Count > 1)
                    {
                        Pending = new DuelPrompt { Kind = PromptKind.SelectCard, Player = side, Text = "Choose a card to discard" };
                        foreach (var option in field.Hand)
                            Pending.Options.Add(new PromptOption { Card = option, Label = option.Def.name });
                        AwaitingResponse = true;
                        RespondingPlayer = side;
                    }
                    else if (eff.discard == 1 && !GameOver && field.Hand.Count == 1)
                    {
                        AddToPile(field,field.Grave,field.Hand[0]);
                        field.Hand.RemoveAt(0);
                    }
                    break;
                case EffectAction.Search: Search(side, eff.race); break;
                case EffectAction.BanishDraw:
                    if (Sides[side].Grave.Count > 0)
                    {
                        var b = Sides[side].Grave[Sides[side].Grave.Count - 1];
                        Sides[side].Grave.RemoveAt(Sides[side].Grave.Count - 1);
                        AddToPile(Sides[side],Sides[side].Banished,b);
                        DrawCard(side);
                    }
                    break;
                case EffectAction.SpecialSummonGrave: SpecialSummonBestFromGrave(side, eff.levelMax); break;
                case EffectAction.SpecialSummonHand: SpecialSummonBestFromHand(side, eff.levelMax); break;
                case EffectAction.DestroyMonster: DestroyOpponentMonster(side, targetZone); break;
                case EffectAction.DestroySpellTrap: DestroyOpponentSpellTrap(side, targetZone); break;
                case EffectAction.DestroyAllSpellTrap: DestroyAllOpponentSpellTraps(side); break;
                case EffectAction.BoostAtk: BoostMonster(side, targetZone, eff.value); break;
                case EffectAction.ReduceAtkAll:
                    foreach (var m in OwnMonsters(1 - side)) m.LastingAtk -= eff.value;
                    break;
                case EffectAction.DetachDestroy: DestroyOpponentMonster(side, targetZone); break;
                case EffectAction.Pierce: PierceMonster(side, targetZone); break;
                case EffectAction.AttackNegate:
                    foreach (var l in Chain)
                        if (l.IsAttack) { l.Negated = true; Log?.Invoke("The attack is negated."); break; }
                    break;
                case EffectAction.NegateSpellTrap: NegateLastChain(); break;
            }
            Changed?.Invoke();
        }

        void Search(int side, string race)
        {
            var f = Sides[side];
            for (int i = 0; i < f.Deck.Count; i++)
            {
                var d = f.Deck[i].Def;
                if (d.IsMonster && RaceMatches(race, d))
                {
                    var c = f.Deck[i];
                    f.Deck.RemoveAt(i);
                    c.FaceUp = false;
                    f.Hand.Add(c);
                    Shuffle(f.Deck);
                    Log?.Invoke($"Player {side + 1} adds {c.Def.name} to hand.");
                    Changed?.Invoke();
                    return;
                }
            }
            Log?.Invoke("No matching card in the deck.");
        }

        void SpecialSummonBestFromGrave(int side, int levelMax)
        {
            var f = Sides[side];
            int best = -1, bestLevel = -1;
            for (int i = 0; i < f.Grave.Count; i++)
            {
                var c = f.Grave[i];
                if (!c.Def.IsMonster || c.Def.IsXyz || c.Def.IsLink || c.Def.level > levelMax) continue;
                if (c.Def.level > bestLevel) { bestLevel = c.Def.level; best = i; }
            }
            if (best >= 0) SpecialSummonFromGrave(side, best, false, levelMax);
        }

        void SpecialSummonBestFromHand(int side, int levelMax)
        {
            var f = Sides[side];
            int best = -1, bestLevel = -1;
            for (int i = 0; i < f.Hand.Count; i++)
            {
                var c = f.Hand[i];
                if (!c.Def.IsNormalMonster || c.Def.level > levelMax) continue;
                if (c.Def.level > bestLevel) { bestLevel = c.Def.level; best = i; }
            }
            if (best >= 0) SpecialSummonFromHand(side, best, false);
        }

        void DestroyOpponentMonster(int side, int targetZone)
        {
            int opp = 1 - side;
            int zone = targetZone;
            if (zone < 0 || zone >= MonsterSlots || Sides[opp].Monsters[zone] == null)
                zone = PickZone(opp, OwnMonsters(opp));
            if (zone >= 0) DestroyMonster(opp, zone);
        }

        void DestroyOpponentSpellTrap(int side, int targetZone)
        {
            int opp = 1 - side;
            int zone = targetZone;
            if (zone < 0 || zone >= SpellSlots || Sides[opp].Spells[zone] == null)
            {
                var list = OwnSpellTraps(opp);
                if (list.Count == 0)
                {
                    var f = Sides[opp];
                    if (f.FieldSpell != null) { AddToPile(f,f.Grave,f.FieldSpell); f.FieldSpell = null; }
                    return;
                }
                zone = ZoneOfSpell(opp, list[0]);
            }
            DestroySpell(opp, zone);
        }

        void DestroyAllOpponentSpellTraps(int side)
        {
            int opp = 1 - side;
            var f = Sides[opp];
            if (f.FieldSpell != null) { AddToPile(f,f.Grave,f.FieldSpell); f.FieldSpell = null; }
            for (int i = 0; i < SpellSlots; i++)
                if (Sides[opp].Spells[i] != null) DestroySpell(opp, i);
        }

        void BoostMonster(int side, int targetZone, int value)
        {
            int zone = targetZone;
            if (zone < 0 || zone >= MonsterSlots || Sides[side].Monsters[zone] == null)
            {
                var own = OwnMonsters(side);
                if (own.Count == 0) return;
                zone = ZoneOfMonster(side, own[0]);
            }
            if (zone >= 0) Sides[side].Monsters[zone].TempAtk += value;
        }

        void PierceMonster(int side, int targetZone)
        {
            int zone = targetZone;
            if (zone < 0 || zone >= MonsterSlots || Sides[side].Monsters[zone] == null)
            {
                var own = OwnMonsters(side);
                if (own.Count == 0) return;
                zone = ZoneOfMonster(side, own[0]);
            }
            if (zone >= 0) Sides[side].Monsters[zone].PiercingThisTurn = true;
        }

        void NegateLastChain()
        {
            for (int i = Chain.Count - 1; i >= 0; i--)
            {
                if (!Chain[i].IsAttack && Chain[i].Card != null)
                {
                    Chain[i].Negated = true;
                    Log?.Invoke(Chain[i].Card.Def.name + " is negated.");
                    return;
                }
            }
        }

        // ---------------------------------------------------------------- battle

        public bool CanAttack(int side, int zone)
        {
            if (GameOver || AwaitingResponse || TurnPlayer != side || Phase != Phase.Battle) return false;
            var c = Sides[side].Monsters[zone];
            return c != null && c.FaceUp && !c.DefensePosition && !c.AttackedThisTurn && !c.PositionChangedThisTurn;
        }

        public bool DeclareAttack(int side, int zone, int targetZone)
        {
            if (!CanAttack(side, zone)) return false;
            int opp = 1 - side;
            if (targetZone < 0)
            {
                if (Sides[opp].MonsterCount > 0) { Log?.Invoke("You cannot attack directly while your opponent controls a monster."); return false; }
            }
            else if (targetZone >= MonsterSlots || Sides[opp].Monsters[targetZone] == null)
            {
                Log?.Invoke("Invalid attack target.");
                return false;
            }

            var attacker = Sides[side].Monsters[zone];
            attacker.AttackedThisTurn = true;
            Log?.Invoke($"Player {side + 1} declares an attack with {attacker.Def.name}.");

            AddChain(new ChainLink
            {
                Owner = side,
                Card = attacker,
                FromZone = zone,
                IsAttack = true,
                AttackTargetSide = opp,
                AttackTargetZone = targetZone,
            });
            OpenResponse(opp);
            return true;
        }

        void PerformBattle(ChainLink link)
        {
            int side = link.Owner;
            int opp = link.AttackTargetSide;
            int zone = link.FromZone;
            if (zone < 0 || zone >= MonsterSlots) return;
            var attacker = Sides[side].Monsters[zone];
            if (attacker != link.Card || attacker == null) return;

            int atk = EffectiveAtk(side, attacker);
            if (link.AttackTargetZone < 0)
            {
                Log?.Invoke($"{attacker.Def.name} attacks directly for {atk}.");
                Damage(opp, atk);
                return;
            }

            var target = Sides[opp].Monsters[link.AttackTargetZone];
            if (target == null) return;
            if (!target.FaceUp)
            {
                target.FaceUp = true;
                target.Set = false;
                Log?.Invoke(target.Def.name + " is flipped face-up.");
            }

            if (target.DefensePosition)
            {
                int def = EffectiveDef(opp, target);
                if (atk > def)
                {
                    int pierce = attacker.PiercingThisTurn ? atk - def : 0;
                    Log?.Invoke($"{attacker.Def.name} destroys {target.Def.name} ({atk} vs {def}).");
                    DestroyMonster(opp, link.AttackTargetZone);
                    if (pierce > 0) Damage(opp, pierce);
                }
                else if (atk < def)
                {
                    int dmg = def - atk;
                    Log?.Invoke($"{target.Def.name} holds ({atk} vs {def}); player {side + 1} takes {dmg}.");
                    Damage(side, dmg);
                }
                else Log?.Invoke($"{attacker.Def.name} and {target.Def.name} are evenly matched.");
                return;
            }

            int tAtk = EffectiveAtk(opp, target);
            if (atk > tAtk)
            {
                Log?.Invoke($"{attacker.Def.name} destroys {target.Def.name} ({atk} vs {tAtk}).");
                DestroyMonster(opp, link.AttackTargetZone);
                Damage(opp, atk - tAtk);
            }
            else if (atk < tAtk)
            {
                Log?.Invoke($"{target.Def.name} destroys {attacker.Def.name} ({tAtk} vs {atk}).");
                DestroyMonster(side, zone);
                Damage(side, tAtk - atk);
            }
            else
            {
                Log?.Invoke($"Both monsters are destroyed ({atk}).");
                DestroyMonster(side, zone);
                DestroyMonster(opp, link.AttackTargetZone);
            }
        }

        public void Damage(int side, int amount)
        {
            if (amount <= 0) return;
            if (side == 1 && CaptiveMemories > 0 && amount >= Sides[1].LP)
            {
                amount = Sides[1].LP - 1;
                Log?.Invoke("Concordance protects Sorn. Return the remaining memories.");
            }
            Sides[side].LP -= amount;
            Log?.Invoke($"Player {side + 1} takes {amount} damage (LP {Mathf.Max(0, Sides[side].LP)}).");
            if (Sides[side].LP <= 0)
            {
                Sides[side].LP = 0;
                GameOver = true;
                Winner = 1 - side;
                Log?.Invoke($"Player {1 - side + 1} wins the duel!");
            }
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- removal

        public void DestroyMonster(int side, int zone)
        {
            var f = Sides[side];
            var c = f.Monsters[zone];
            if (c == null) return;
            f.Monsters[zone] = null;
            c.EquipAtk = 0;
            LeaveMonster(f,c);
            Log?.Invoke(c.Def.name + " is destroyed.");
            Changed?.Invoke();
            TriggerMonsterDestroyed(side, c);
        }

        public void DestroySpell(int side, int zone)
        {
            var f = Sides[side];
            var c = f.Spells[zone];
            if (c == null) return;
            f.Spells[zone] = null;
            if (c.Def.IsPendulum)
            {
                f.Pendulum[zone / 4] = null;
                AddToPile(f,f.Extra,c);
                Changed?.Invoke();
                return;
            }
            if (c.EquipTargetUid >= 0)
            {
                foreach (var m in OwnMonsters(side))
                    if (m.Uid == c.EquipTargetUid) { m.EquipAtk = Mathf.Max(0, m.EquipAtk - (c.Def.effect != null ? c.Def.effect.value : 0)); break; }
                c.EquipTargetUid = -1;
            }
            AddToPile(f,f.Grave,c);
            Log?.Invoke(c.Def.name + " is destroyed.");
            Changed?.Invoke();
        }

        void SendToGrave(int side, int zone)
        {
            var f = Sides[side];
            var c = f.Monsters[zone];
            if (c == null) return;
            f.Monsters[zone] = null;
            LeaveMonster(f,c);
            Changed?.Invoke();
        }

        void SendToGraveCard(int side, DuelCard c)
        {
            if (c == null) return;
            AddToPile(Sides[side],Sides[side].Grave,c);
        }

        // ---------------------------------------------------------------- triggers

        void TriggerSummon(int side, DuelCard card)
        {
            var e = card.Def.effect;
            if (e == null || e.trigger != EffectTrigger.OnSummon) return;
            AddChain(new ChainLink { Owner = side, Card = card, FromZone = ZoneOfMonster(side, card), Effect = e });
            OpenResponse(1 - side);
        }

        void TriggerFlip(int side, DuelCard card)
        {
            var e = card.Def.effect;
            if (e == null || e.trigger != EffectTrigger.OnFlip) return;
            AddChain(new ChainLink { Owner = side, Card = card, FromZone = ZoneOfMonster(side, card), Effect = e });
            OpenResponse(1 - side);
        }

        void TriggerMonsterDestroyed(int side, DuelCard card)
        {
            var f = Sides[side];
            for (int i = 0; i < SpellSlots; i++)
            {
                var t = f.Spells[i];
                if (t == null || !t.Def.IsTrap || !t.Set || t.SetOnTurn == TurnNumber || !f.Grave.Contains(card)) continue;
                var e = t.Def.effect;
                if (e != null && e.trigger == EffectTrigger.OnMonsterDestroyed)
                {
                    AddChain(new ChainLink { Owner = side, Card = t, FromZone = i, Effect = e, Target = card });
                    if (!_resolving) OpenResponse(1 - side);
                    break;
                }
            }
        }
    }
}
