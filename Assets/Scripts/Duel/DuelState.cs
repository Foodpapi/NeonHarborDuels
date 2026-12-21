using System;
using System.Collections.Generic;
using System.IO;

namespace NeonHarbor.Duel
{
    /// <summary>A card on the field: a code (0 if hidden), its position bits (1 FaceUpAtk, 2 FaceDownAtk, 4 FaceUpDef, 8 FaceDownDef) and attached Xyz materials.</summary>
    public struct FieldCard
    {
        public uint Code; public uint Position; public int Overlays;
        public bool HasStats, Link;
        public int Attack, DefenseValue;
        public bool Present => Code != 0 || Position != 0;
        public bool FaceDown => (Position & 0xA) != 0;
        public bool Defense => (Position & 0xC) != 0;
    }

    /// <summary>
    /// Client-side mirror of the visible duel, rebuilt from the message stream the host sends to seat 0.
    /// Deck, hand, grave, banished and extra are ordered lists; monster and spell/trap zones are fixed slots
    /// (7 and 8 per player) because the core addresses them by slot, not by order.
    /// </summary>
    public sealed class DuelState
    {
        // Internal UI packet, never sent to WindBot.
        internal const byte StatsMessage=255;
        public const int MonsterSlots = 7, SpellSlots = 8;

        public readonly int[] LifePoints = { 8000, 8000 };
        public int TurnPlayer = -1, TurnCount;
        public ushort Phase;
        public int Winner = -1;

        readonly Dictionary<(int, byte), List<uint>> _lists = new();
        readonly FieldCard[][] _mzone = { new FieldCard[MonsterSlots], new FieldCard[MonsterSlots] };
        readonly FieldCard[][] _szone = { new FieldCard[SpellSlots], new FieldCard[SpellSlots] };

        /// <summary>Most recent declared attack: attacker slot and target slot (target Location 0 = direct attack).</summary>
        public LocInfo LastAttacker, LastTarget; public bool HasAttack;

        public event Action Changed;

        public IReadOnlyList<uint> Zone(int player, byte location) =>
            _lists.TryGetValue((player, location), out var l) ? l : (IReadOnlyList<uint>)Array.Empty<uint>();

        public FieldCard Monster(int player, int slot) => _mzone[player][slot];
        public FieldCard Spell(int player, int slot) => _szone[player][slot];

        List<uint> ListOf(int player, byte loc)
        {
            if (!_lists.TryGetValue((player, loc), out var l)) _lists[(player, loc)] = l = new List<uint>();
            return l;
        }

        static bool IsSlot(byte loc) => loc == OcgDuel.LocMzone || loc == OcgDuel.LocSzone;

        ref FieldCard Slot(int player, byte loc, uint seq) =>
            ref (loc == OcgDuel.LocMzone ? ref _mzone[player][seq] : ref _szone[player][seq]);

        bool SlotInRange(byte loc, uint seq) => seq < (loc == OcgDuel.LocMzone ? MonsterSlots : SpellSlots);

        public void Apply(byte[] msg)
        {
            var r = new BinaryReader(new MemoryStream(msg));
            switch (r.ReadByte())
            {
                case Msg.Start:
                    if (msg.Length<18) return;
                    r.ReadByte();
                    LifePoints[0]=r.ReadInt32(); LifePoints[1]=r.ReadInt32();
                    _lists.Clear();
                    for (int seat=0;seat<2;seat++)
                    {
                        ListOf(seat,(byte)OcgDuel.LocDeck).AddRange(new uint[r.ReadUInt16()]);
                        ListOf(seat,(byte)OcgDuel.LocExtra).AddRange(new uint[r.ReadUInt16()]);
                    }
                    break;
                case StatsMessage:
                    if (msg.Length!=15) return;
                    byte player=r.ReadByte(), index=r.ReadByte();
                    if (player>=2 || index>=MonsterSlots) return;
                    ref var monster=ref _mzone[player][index];
                    if (!monster.Present || monster.FaceDown) return;
                    monster.Link=(r.ReadUInt32()&0x4000000)!=0;
                    monster.Attack=r.ReadInt32();
                    monster.DefenseValue=r.ReadInt32();
                    monster.HasStats=true;
                    break;
                case Msg.NewTurn: TurnPlayer = r.ReadByte(); TurnCount++; break;
                case Msg.NewPhase: Phase = r.ReadUInt16(); break;
                case Msg.Damage: LifePoints[r.ReadByte()] -= (int)r.ReadUInt32(); break;
                case Msg.PayLpCost: LifePoints[r.ReadByte()] -= (int)r.ReadUInt32(); break;
                case Msg.Recover: LifePoints[r.ReadByte()] += (int)r.ReadUInt32(); break;
                case Msg.Win: Winner = r.ReadByte(); break;
                case Msg.ShuffleHand:
                    if (msg.Length<6 || msg[1]>1) return;
                    byte owner=r.ReadByte();
                    uint count=r.ReadUInt32();
                    if (msg.Length-6!=4L*count) return;
                    var hand=ListOf(owner,(byte)OcgDuel.LocHand);
                    hand.Clear();
                    for (int i=0;i<count;i++) hand.Add(r.ReadUInt32());
                    break;
                case Msg.Draw: ApplyDraw(r); break;
                case Msg.Move: ApplyMove(r); break;
                case Msg.Set: ApplySet(r); break;
                case Msg.FlipSummoning: ApplyFlip(r); break;
                case Msg.FlipSummoned: break; // ocgcore sends this one with no payload; the flip arrives as FLIPSUMMONING
                case Msg.PosChange: ApplyPosChange(r); break;
                case Msg.Swap: ApplySwap(r); break;
                case Msg.Attack: LastAttacker = new LocInfo(r); LastTarget = new LocInfo(r); HasAttack = true; break;
                default: return;
            }
            Changed?.Invoke();
        }

        void ApplyDraw(BinaryReader r)
        {
            int player = r.ReadByte(); uint n = r.ReadUInt32();
            var deck = ListOf(player, (byte)OcgDuel.LocDeck);
            var hand = ListOf(player, (byte)OcgDuel.LocHand);
            for (int i = 0; i < n; i++)
            {
                uint code = r.ReadUInt32(); r.ReadUInt32(); // position
                if (deck.Count > 0) deck.RemoveAt(deck.Count - 1);
                hand.Add(code);
            }
        }

        // MSG_SET confirms the destination after MSG_MOVE. Never remove a second hand card.
        void ApplySet(BinaryReader r)
        {
            uint code = r.ReadUInt32();
            var at = new LocInfo(r);
            if (at.Controller > 1 || !IsSlot(at.Location) || !SlotInRange(at.Location,at.Sequence)) return;
            ref var card = ref Slot(at.Controller,at.Location,at.Sequence);
            if (code != 0) card.Code = code;
            card.Position = (at.Position & 0xA) != 0 ? at.Position :
                (at.Location == OcgDuel.LocMzone ? 8u : 2u);
        }

        // MSG_FLIPSUMMONING: the core flips the monster in place (no MSG_MOVE or MSG_POS_CHANGE is
        // sent), so the mirror has to apply the new face-up position itself.
        void ApplyFlip(BinaryReader r)
        {
            uint code = r.ReadUInt32();
            var at = new LocInfo(r);
            if (at.Controller > 1 || !IsSlot(at.Location) || !SlotInRange(at.Location, at.Sequence)) return;
            ref var card = ref Slot(at.Controller, at.Location, at.Sequence);
            if (code != 0) card.Code = code;
            card.Position = at.Position != 0 ? at.Position : 1u; // default: face-up attack
        }

        // Playback and removal must agree even if a preceding discard compacted the hand.
        // Prefer the exact sequence for duplicates. Hidden cards have no usable identity.
        internal LocInfo ResolveSource(LocInfo from,uint code)
        {
            if (from.Location!=OcgDuel.LocHand || from.Controller>1 || code==0) return from;
            var hand=Zone(from.Controller,from.Location);
            if (from.Sequence<hand.Count && hand[(int)from.Sequence]==code) return from;
            for (int i=0;i<hand.Count;i++)
                if (hand[i]==code) return new LocInfo(from.Controller,from.Location,(uint)i,from.Position);
            return from;
        }

        void ApplyMove(BinaryReader r)
        {
            uint code = r.ReadUInt32();
            var from = ResolveSource(new LocInfo(r),code); var to = new LocInfo(r);

            // Overlay locations carry the host monster's slot, and the material index in the position field.
            bool fromOverlay = (from.Location & 0x80) != 0, toOverlay = (to.Location & 0x80) != 0;

            if (fromOverlay) AdjustOverlay(from, -1);
            else if (from.Location != 0) Remove(from);

            if (toOverlay) { AdjustOverlay(to, +1); return; }
            if (to.Location==0) return;
            if (to.Location==OcgDuel.LocDeck ||
                ((to.Location==OcgDuel.LocExtra || to.Location==OcgDuel.LocRemoved) && (to.Position&5)==0)) code=0;
            Place(code, to);
        }

        void Remove(LocInfo at)
        {
            if (IsSlot(at.Location)) { if (SlotInRange(at.Location, at.Sequence)) Slot(at.Controller, at.Location, at.Sequence) = default; }
            else
            {
                var l = ListOf(at.Controller, at.Location);
                if (at.Sequence < l.Count) l.RemoveAt((int)at.Sequence);
            }
        }

        void Place(uint code, LocInfo at)
        {
            if (IsSlot(at.Location))
            {
                if (SlotInRange(at.Location, at.Sequence))
                    Slot(at.Controller, at.Location, at.Sequence) = new FieldCard { Code = code, Position = at.Position };
            }
            else
            {
                var l = ListOf(at.Controller, at.Location);
                l.Insert((int)Math.Min(at.Sequence, (uint)l.Count), code);
            }
        }

        void AdjustOverlay(LocInfo info, int delta)
        {
            byte hostLoc = (byte)(info.Location & 0x7F);
            if (!IsSlot(hostLoc) || !SlotInRange(hostLoc, info.Sequence)) return;
            ref var host = ref Slot(info.Controller, hostLoc, info.Sequence);
            host.Overlays = Math.Max(0, host.Overlays + delta);
        }

        void ApplyPosChange(BinaryReader r)
        {
            uint code = r.ReadUInt32();
            byte con = r.ReadByte(), loc = r.ReadByte(), seq = r.ReadByte();
            r.ReadByte();   // previous position
            byte now = r.ReadByte();
            if (con > 1 || !IsSlot(loc) || !SlotInRange(loc,seq)) return;
            ref var card = ref Slot(con,loc,seq);
            card.Position = now;
            if (code != 0) card.Code = code;
        }

        void ApplySwap(BinaryReader r)
        {
            r.ReadUInt32(); var a = new LocInfo(r);
            r.ReadUInt32(); var b = new LocInfo(r);
            if (!IsSlot(a.Location) || !IsSlot(b.Location)) return;
            if (!SlotInRange(a.Location, a.Sequence) || !SlotInRange(b.Location, b.Sequence)) return;
            var tmp = Slot(a.Controller, a.Location, a.Sequence);
            Slot(a.Controller, a.Location, a.Sequence) = Slot(b.Controller, b.Location, b.Sequence);
            Slot(b.Controller, b.Location, b.Sequence) = tmp;
        }
    }
}
