using System;
using System.Collections.Generic;
using System.IO;

namespace NeonHarbor.Duel
{
    /// <summary>Message ids and wire layouts, taken from ocgcore's ocgapi_constants.h / playerop.cpp / operations.cpp.</summary>
    public static class Msg
    {
        public const byte Start = 4, Win = 5, SelectBattleCmd = 10, SelectIdleCmd = 11, Attack = 110, ShuffleHand = 33, NewTurn = 40, NewPhase = 41, Move = 50,
                          PosChange = 53, Set = 54, Swap = 55, FlipSummoning = 64, FlipSummoned = 65, Chaining = 70, Draw = 90, Damage = 91, Recover = 92, PayLpCost = 100;
    }

    public readonly struct LocInfo
    {
        public readonly byte Controller, Location; public readonly uint Sequence, Position;
        public LocInfo(byte player,byte location,uint sequence,uint position=0) { Controller=player; Location=location; Sequence=sequence; Position=position; }
        public LocInfo(BinaryReader r) { Controller = r.ReadByte(); Location = r.ReadByte(); Sequence = r.ReadUInt32(); Position = r.ReadUInt32(); }
    }

    public readonly struct CardRef
    {
        public readonly uint Code; public readonly byte Controller, Location; public readonly uint Sequence;
        public CardRef(uint code, byte con, byte loc, uint seq) { Code = code; Controller = con; Location = loc; Sequence = seq; }
    }

    public enum IdleKind { Summon = 0, SpecialSummon = 1, Reposition = 2, SetMonster = 3, SetSpellTrap = 4, Activate = 5, ToBattle = 6, ToEnd = 7, Shuffle = 8 }

    public readonly struct IdleOption
    {
        public readonly IdleKind Kind; public readonly int Index; public readonly CardRef Card; public readonly ulong EffectDescription;
        public IdleOption(IdleKind k, int i, CardRef c, ulong desc = 0) { Kind = k; Index = i; Card = c; EffectDescription = desc; }
        /// <summary>Response for MSG_SELECT_IDLECMD: int32 = (index &lt;&lt; 16) | kind.</summary>
        public byte[] ToResponse() => BitConverter.GetBytes((Index << 16) | (int)Kind);
    }

    public static class IdleCommand
    {
        /// <summary>Parses MSG_SELECT_IDLECMD (layout from playerop.cpp). Offsets differ per list: note the reposition list uses a u8 sequence.</summary>
        public static List<IdleOption> Parse(byte[] msg, out byte player)
        {
            var r = new BinaryReader(new MemoryStream(msg));
            r.ReadByte(); // id
            player = r.ReadByte();
            var list = new List<IdleOption>();

            void Cards(IdleKind kind, bool byteSeq)
            {
                uint n = r.ReadUInt32();
                for (int i = 0; i < n; i++)
                {
                    uint code = r.ReadUInt32(); byte con = r.ReadByte(); byte loc = r.ReadByte();
                    uint seq = byteSeq ? r.ReadByte() : r.ReadUInt32();
                    list.Add(new IdleOption(kind, i, new CardRef(code, con, loc, seq)));
                }
            }

            Cards(IdleKind.Summon, false);
            Cards(IdleKind.SpecialSummon, false);
            Cards(IdleKind.Reposition, true);
            Cards(IdleKind.SetMonster, false);
            Cards(IdleKind.SetSpellTrap, false);

            uint acts = r.ReadUInt32();
            for (int i = 0; i < acts; i++)
            {
                uint code = r.ReadUInt32(); byte con = r.ReadByte(); byte loc = r.ReadByte(); uint seq = r.ReadUInt32();
                ulong desc = r.ReadUInt64(); r.ReadByte(); // client mode
                list.Add(new IdleOption(IdleKind.Activate, i, new CardRef(code, con, loc, seq), desc));
            }

            if (r.ReadByte() != 0) list.Add(new IdleOption(IdleKind.ToBattle, 0, default));
            if (r.ReadByte() != 0) list.Add(new IdleOption(IdleKind.ToEnd, 0, default));
            if (r.ReadByte() != 0) list.Add(new IdleOption(IdleKind.Shuffle, 0, default));
            return list;
        }
    }
}

namespace NeonHarbor.Duel
{
    public enum BattleKind { Activate = 0, Attack = 1, ToMain2 = 2, ToEnd = 3 }

    public readonly struct BattleOption
    {
        public readonly BattleKind Kind; public readonly int Index; public readonly CardRef Card;
        public readonly bool DirectAttack; public readonly ulong EffectDescription;
        public BattleOption(BattleKind k, int i, CardRef c, bool direct = false, ulong desc = 0)
        { Kind = k; Index = i; Card = c; DirectAttack = direct; EffectDescription = desc; }
        /// <summary>Reply for MSG_SELECT_BATTLECMD: int32 = (index &lt;&lt; 16) | kind.</summary>
        public byte[] ToResponse() => BitConverter.GetBytes((Index << 16) | (int)Kind);
    }

    public static class BattleCommand
    {
        /// <summary>Parses MSG_SELECT_BATTLECMD (layout from playerop.cpp). Note attackers use a u8 sequence.</summary>
        public static List<BattleOption> Parse(byte[] msg, out byte player)
        {
            var r = new BinaryReader(new MemoryStream(msg));
            r.ReadByte(); player = r.ReadByte();
            var list = new List<BattleOption>();

            uint acts = r.ReadUInt32();
            for (int i = 0; i < acts; i++)
            {
                uint code = r.ReadUInt32(); byte con = r.ReadByte(); byte loc = r.ReadByte(); uint seq = r.ReadUInt32();
                ulong desc = r.ReadUInt64(); r.ReadByte(); // client mode
                list.Add(new BattleOption(BattleKind.Activate, i, new CardRef(code, con, loc, seq), false, desc));
            }

            uint atks = r.ReadUInt32();
            for (int i = 0; i < atks; i++)
            {
                uint code = r.ReadUInt32(); byte con = r.ReadByte(); byte loc = r.ReadByte(); uint seq = r.ReadByte();
                bool direct = r.ReadByte() != 0;
                list.Add(new BattleOption(BattleKind.Attack, i, new CardRef(code, con, loc, seq), direct));
            }

            if (r.ReadByte() != 0) list.Add(new BattleOption(BattleKind.ToMain2, 0, default));
            if (r.ReadByte() != 0) list.Add(new BattleOption(BattleKind.ToEnd, 0, default));
            return list;
        }
    }

    public enum PromptKind { YesNo, EffectYesNo, Option, Position, SelectCard, SelectChain, SelectPlace, SelectTribute, AnnounceRace, AnnounceAttribute, AnnounceNumber, SelectUnselect }

    /// <summary>A decoded prompt the UI can render. Layouts come from ocgcore playerop.cpp.</summary>
    public sealed class Prompt
    {
        public PromptKind Kind;
        public byte Player;
        public ulong Description;          // YesNo / EffectYesNo
        public CardRef Card;               // EffectYesNo subject / Position subject
        public byte Positions;             // Position: bitmask of 1 FaceUpAtk, 2 FaceDownAtk, 4 FaceUpDef, 8 FaceDownDef
        public ulong[] Options;            // Option descriptions
        public bool Cancelable; public bool Forced;
        public uint Min, Max;
        public List<CardRef> Cards = new();
        public List<ulong> Descriptions = new(); // SelectChain: per-effect descriptions
        public byte PlaceCount; public uint PlaceBlocked; // SelectPlace: zones to pick, and bitmask of unavailable zones
        public byte AnnounceCount; public ulong AnnounceAvailable; // AnnounceRace/Attribute: how many to pick, bitmask of choices
        public List<CardRef> Unselect = new(); public bool Finishable; // SelectUnselect: cards already chosen (clicking removes them)
        public List<int> ReleaseParams = new();           // SelectTribute: how many tributes each card counts for

        /// <summary>True when the only possible reply is "don't chain": an optional chain prompt with no chainable cards.</summary>
        public bool CanOnlyPass => Kind == PromptKind.SelectChain && !Forced && Cards.Count == 0;

        static CardRef ReadCard(BinaryReader r)
        {
            uint code = r.ReadUInt32(); var loc = new LocInfo(r);
            return new CardRef(code, loc.Controller, loc.Location, loc.Sequence);
        }

        /// <summary>Returns null for messages this project does not decode yet.</summary>
        public static Prompt Parse(byte[] msg)
        {
            var r = new BinaryReader(new MemoryStream(msg));
            byte id = r.ReadByte();
            var p = new Prompt { Player = r.ReadByte() };
            switch (id)
            {
                case 13: p.Kind = PromptKind.YesNo; p.Description = r.ReadUInt64(); return p;
                case 12:
                    p.Kind = PromptKind.EffectYesNo; p.Card = ReadCard(r); p.Description = r.ReadUInt64(); return p;
                case 14:
                {
                    p.Kind = PromptKind.Option; int n = r.ReadByte(); p.Options = new ulong[n];
                    for (int i = 0; i < n; i++) p.Options[i] = r.ReadUInt64();
                    return p;
                }
                case 19:
                    p.Kind = PromptKind.Position; p.Card = new CardRef(r.ReadUInt32(), p.Player, 0, 0); p.Positions = r.ReadByte(); return p;
                case 15:
                {
                    p.Kind = PromptKind.SelectCard; p.Cancelable = r.ReadByte() != 0; p.Min = r.ReadUInt32(); p.Max = r.ReadUInt32();
                    uint n = r.ReadUInt32();
                    for (uint i = 0; i < n; i++) p.Cards.Add(ReadCard(r));
                    return p;
                }
                case 16:
                {
                    p.Kind = PromptKind.SelectChain; r.ReadByte(); p.Forced = r.ReadByte() != 0; r.ReadUInt32(); r.ReadUInt32();
                    uint n = r.ReadUInt32();
                    for (uint i = 0; i < n; i++) { p.Cards.Add(ReadCard(r)); p.Descriptions.Add(r.ReadUInt64()); r.ReadByte(); }
                    return p;
                }
                case 140: p.Kind = PromptKind.AnnounceRace; p.AnnounceCount = r.ReadByte(); p.AnnounceAvailable = r.ReadUInt64(); return p;
                case 141: p.Kind = PromptKind.AnnounceAttribute; p.AnnounceCount = r.ReadByte(); p.AnnounceAvailable = r.ReadUInt32(); return p;
                case 143:
                {
                    p.Kind = PromptKind.AnnounceNumber; int n = r.ReadByte(); p.Options = new ulong[n];
                    for (int i = 0; i < n; i++) p.Options[i] = r.ReadUInt64();
                    return p;
                }
                case 26:
                {
                    p.Kind = PromptKind.SelectUnselect; p.Finishable = r.ReadByte() != 0; p.Cancelable = r.ReadByte() != 0;
                    p.Min = r.ReadUInt32(); p.Max = r.ReadUInt32();
                    uint n = r.ReadUInt32(); for (uint i = 0; i < n; i++) p.Cards.Add(ReadCard(r));
                    uint m = r.ReadUInt32(); for (uint i = 0; i < m; i++) p.Unselect.Add(ReadCard(r));
                    return p;
                }
                case 18: case 24:
                    p.Kind = PromptKind.SelectPlace; p.PlaceCount = r.ReadByte(); p.PlaceBlocked = r.ReadUInt32(); return p;
                case 20:
                {
                    p.Kind = PromptKind.SelectTribute; p.Cancelable = r.ReadByte() != 0; p.Min = r.ReadUInt32(); p.Max = r.ReadUInt32();
                    uint n = r.ReadUInt32();
                    for (uint i = 0; i < n; i++)
                    {
                        uint code = r.ReadUInt32(); byte con = r.ReadByte(); byte loc = r.ReadByte(); uint seq = r.ReadUInt32();
                        p.Cards.Add(new CardRef(code, con, loc, seq)); p.ReleaseParams.Add(r.ReadByte());
                    }
                    return p;
                }
                default: return null;
            }
        }

        /// <summary>
        /// Zone flag bit for a (player, location, sequence). Bits 0-6 own monster zones, 8-15 own spell/trap,
        /// 16-22 opponent monster, 24-31 opponent spell/trap (from field::process SelectPlace). Set bit = not allowed.
        /// </summary>
        public static uint ZoneBit(bool own, bool monster, int seq) =>
            (1u << seq) << (monster ? 0 : 8) << (own ? 0 : 16);

        /// <summary>Zone reply: 3 bytes per zone (absolute player, location bit, sequence).</summary>
        public static byte[] Places(IEnumerable<(byte player, byte location, byte seq)> zones)
        {
            var b = new List<byte>();
            foreach (var z in zones) { b.Add(z.player); b.Add(z.location); b.Add(z.seq); }
            return b.ToArray();
        }

        // ---- replies (int32 little-endian unless noted) ----
        public static byte[] Int(int v) => BitConverter.GetBytes(v);
        public static byte[] Cancel => Int(-1);
        public static byte[] Mask64(ulong v) => BitConverter.GetBytes(v);   // announce race
        public static byte[] Mask32(uint v) => BitConverter.GetBytes(v);    // announce attribute
        /// <summary>Incremental pick: int32 1, int32 index into (selectable cards, then already-selected cards).</summary>
        public static byte[] UnselectPick(int index) { var b = new byte[8]; BitConverter.GetBytes(1).CopyTo(b, 0); BitConverter.GetBytes(index).CopyTo(b, 4); return b; }

        public static readonly (string name, ulong bit)[] Races =
        {
            ("Warrior",0x1),("Spellcaster",0x2),("Fairy",0x4),("Fiend",0x8),("Zombie",0x10),("Machine",0x20),("Aqua",0x40),("Pyro",0x80),
            ("Rock",0x100),("Winged Beast",0x200),("Plant",0x400),("Insect",0x800),("Thunder",0x1000),("Dragon",0x2000),("Beast",0x4000),
            ("Beast-Warrior",0x8000),("Dinosaur",0x10000),("Fish",0x20000),("Sea Serpent",0x40000),("Reptile",0x80000),("Psychic",0x100000),
            ("Divine-Beast",0x200000),("Creator God",0x400000),("Wyrm",0x800000),("Cyberse",0x1000000),("Illusion",0x2000000),("Cyborg",0x4000000),
            ("Magical Knight",0x8000000),("High Dragon",0x10000000),("Omega Psychic",0x20000000),("Celestial Warrior",0x40000000),
            ("Galaxy",0x80000000),("Yokai",0x4000000000000000),
        };
        public static readonly (string name, ulong bit)[] Attributes =
        {
            ("EARTH",0x1),("WATER",0x2),("FIRE",0x4),("WIND",0x8),("LIGHT",0x10),("DARK",0x20),("DIVINE",0x40),
        };

        /// <summary>Card selection reply, "type 0" format: int32 0, u32 count, then u32 indices.</summary>
        public static byte[] CardIndices(IReadOnlyList<int> indices)
        {
            var b = new byte[8 + 4 * indices.Count];
            BitConverter.GetBytes(0).CopyTo(b, 0);
            BitConverter.GetBytes((uint)indices.Count).CopyTo(b, 4);
            for (int i = 0; i < indices.Count; i++) BitConverter.GetBytes((uint)indices[i]).CopyTo(b, 8 + 4 * i);
            return b;
        }
    }
}
