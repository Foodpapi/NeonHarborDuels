using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace NeonHarbor.Sacred
{
    public enum CardType { Monster, Spell, Trap }

    public enum MonsterKind { Normal, Effect, Tuner, Ritual, Fusion, Synchro, Xyz, Pendulum, Link }
    public enum SpellKind { Normal, QuickPlay, Continuous, Equip, Field, Ritual }
    public enum TrapKind { Normal, Continuous, Counter }

    public enum CardAttribute { EARTH, WATER, FIRE, WIND, LIGHT, DARK, DIVINE }

    public enum CardRace
    {
        Warrior, Spellcaster, Fairy, Fiend, Zombie, Machine, Aqua, Pyro, Rock, WingedBeast,
        Plant, Insect, Thunder, Dragon, Beast, BeastWarrior, Dinosaur, Fish, SeaSerpent,
        Reptile, Psychic, DivineBeast, Cyberse, Wyrm,
    }

    public enum EffectTrigger
    {
        OnActivate, OnSummon, OnFlip, Quick, Continuous,
        OnAttackDeclared, OnMonsterDestroyed, OnTurnStart, OnBattle,
    }

    public enum EffectAction
    {
        Damage, DestroyMonster, DestroySpellTrap, DestroyAllSpellTrap,
        Draw, Heal, Search, SpecialSummonGrave, SpecialSummonHand,
        BoostAtk, ReduceAtk, ReduceAtkAll, Negate, BanishDraw, AddToHand,
        Equip, FieldBoost, RitualSummon, DetachDestroy, AttackNegate,
        NegateSpellTrap, Pierce,
    }

    public enum EffectTarget
    {
        None, Self, Opponent, OwnMonster, OpponentMonster, AnyMonster,
        OwnSpellTrap, OpponentSpellTrap, AnySpellTrap,
        AllOwnMonsters, AllOpponentMonsters, AllOpponentSpellTraps,
        OwnGrave, OpponentGrave, AnyGrave,
    }

    /// <summary>Data-driven description of what a card does when its trigger fires.</summary>
    public sealed class EffectDef
    {
        public EffectTrigger trigger;
        public EffectAction action;
        public int value;
        public int discard;
        public EffectTarget target;
        public string race;     // optional race filter for Search / FieldBoost
        public int levelMax;    // optional level cap for special summons
        public int cardId;      // optional specific card (ritual summon)
    }

    /// <summary>Static card definition, loaded from StreamingAssets/Sacred/cards.json.</summary>
    public sealed class CardDef
    {
        public int id;
        public string name;
        public string text;
        public CardType type;

        public string kind;       // monster kind
        public string spellType;  // spell kind
        public string trapType;   // trap kind

        public int level;         // monster level, or Xyz rank
        public CardAttribute attribute;
        public CardRace race;
        public int atk;
        public int def;
        public int pendulumScale;

        public List<string> materials = new List<string>();  // fusion materials (by name)
        public EffectDef effect;
        public EffectDef pendulumEffect;

        public string RawKind => !string.IsNullOrEmpty(kind) ? kind : (spellType ?? trapType);

        public bool IsMonster => type == CardType.Monster;
        public bool IsSpell => type == CardType.Spell;
        public bool IsTrap => type == CardType.Trap;

        public bool IsExtraDeck => IsMonster && (RawKind == "Fusion" || RawKind == "Synchro" || RawKind == "Xyz" || IsLink);
        public bool IsLink => IsMonster && RawKind == "Link";
        public bool IsFusion => IsMonster && RawKind == "Fusion";
        public bool IsSynchro => IsMonster && RawKind == "Synchro";
        public bool IsXyz => IsMonster && RawKind == "Xyz";
        public bool IsRitual => IsMonster && RawKind == "Ritual";
        public bool IsPendulum => IsMonster && RawKind == "Pendulum";
        public bool IsTuner => IsMonster && RawKind == "Tuner";
        public bool IsNormalMonster => IsMonster && (RawKind == "Normal" || RawKind == "Effect" || RawKind == "Tuner" || RawKind == "Pendulum");

        public override string ToString() => name;
    }

    /// <summary>Card database: loads the JSON codex and resolves cards by id or name.</summary>
    public sealed class CardCodex
    {
        readonly Dictionary<int, CardDef> _byId = new Dictionary<int, CardDef>();
        readonly Dictionary<string, CardDef> _byName = new Dictionary<string, CardDef>(StringComparer.OrdinalIgnoreCase);
        readonly List<CardDef> _list = new List<CardDef>();

        /// <summary>All cards in codex order; indexable so screens can page through them.</summary>
        public List<CardDef> All => _list;
        public int Count => _byId.Count;

        public CardDef Get(int id) => _byId.TryGetValue(id, out var c) ? c : null;
        public CardDef GetByName(string name) => _byName.TryGetValue(name, out var c) ? c : null;

        public static CardCodex LoadJson(string json)
        {
            var codex = new CardCodex();
            var root = JsonConvert.DeserializeObject<CodexRoot>(json);
            if (root?.cards == null)
            {
                Debug.LogError("[Sacred] cards.json had no 'cards' array.");
                return codex;
            }
            foreach (var card in root.cards)
            {
                if (card == null) continue;
                codex._byId[card.id] = card;
                codex._byName[card.name] = card;
                codex._list.Add(card);
            }
            return codex;
        }

        /// <summary>Loads from StreamingAssets/Sacred/cards.json, falling back to a small built-in set.</summary>
        public static CardCodex Load()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Sacred", "cards.json");
            try
            {
                if (File.Exists(path)) return WithLocal(LoadJson(File.ReadAllText(path)));

                // Editor fallback: streamingAssetsPath can be relative to the project root.
                string editorPath = Path.Combine(Application.dataPath, "StreamingAssets", "Sacred", "cards.json");
                if (File.Exists(editorPath)) return WithLocal(LoadJson(File.ReadAllText(editorPath)));

                Debug.LogWarning("[Sacred] cards.json not found at " + path + " - using built-in codex.");
            }
            catch (Exception e)
            {
                Debug.LogError("[Sacred] failed to load cards.json: " + e.Message);
            }
            return CreateDefault();
        }

        static CardCodex WithLocal(CardCodex db)
        {
            foreach (var item in LocalLibrary.Read())
            {
                var c=item.card;
                if (c==null || db._byId.ContainsKey(c.id)) continue;
                db._byId.Add(c.id,c);
                if (!db._byName.ContainsKey(c.name)) db._byName.Add(c.name,c);
                db._list.Add(c);
            }
            return db;
        }

        public sealed class CodexRoot { public List<CardDef> cards; }

        /// <summary>Minimal built-in codex so a duel can always start.</summary>
        public static CardCodex CreateDefault()
        {
            var codex = new CardCodex();
            foreach (var c in new[]
            {
                new CardDef { id = 1, name = "Harbor Dragon", type = CardType.Monster, kind = "Normal", level = 7, attribute = CardAttribute.DARK, race = CardRace.Dragon, atk = 2500, def = 2000 },
                new CardDef { id = 2, name = "Neon Lancer", type = CardType.Monster, kind = "Normal", level = 4, attribute = CardAttribute.WIND, race = CardRace.Warrior, atk = 1800, def = 1200 },
                new CardDef { id = 4, name = "Voltage Cat", type = CardType.Monster, kind = "Effect", level = 3, attribute = CardAttribute.LIGHT, race = CardRace.Thunder, atk = 1200, def = 800,
                    effect = new EffectDef { trigger = EffectTrigger.OnSummon, action = EffectAction.Draw, value = 1, target = EffectTarget.None } },
                new CardDef { id = 30, name = "Harbor Bolt", type = CardType.Spell, spellType = "Normal",
                    effect = new EffectDef { trigger = EffectTrigger.OnActivate, action = EffectAction.Damage, value = 1000, target = EffectTarget.Opponent } },
            })
            {
                codex._byId[c.id] = c;
                codex._byName[c.name] = c;
                codex._list.Add(c);
            }
            return codex;
        }
    }
}
