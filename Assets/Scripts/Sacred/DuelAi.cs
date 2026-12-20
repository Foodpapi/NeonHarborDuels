using System;
using System.Collections.Generic;

namespace NeonHarbor.Sacred
{
    /// <summary>
    /// A greedy AI opponent for the Sacred Cards engine. It plans a queue of actions at the start of
    /// its turn and executes them one at a time so the UI can pace the turn. It never resolves prompts
    /// addressed to the human; the screen does that.
    /// </summary>
    public sealed class DuelAi
    {
        readonly int _side;
        readonly System.Random _rng;
        readonly List<Action<DuelEngine>> _queue = new List<Action<DuelEngine>>();
        readonly List<string> _notes = new List<string>();

        public DuelAi(int side, int seed = 0)
        {
            _side = side;
            _rng = seed == 0 ? new System.Random() : new System.Random(seed);
        }

        public IReadOnlyList<string> Notes => _notes;

        /// <summary>Builds the action queue for the AI's current turn. Call when it becomes the AI's turn.</summary>
        public void Plan(DuelEngine e)
        {
            _queue.Clear();
            _notes.Clear();
            int side = _side;

            _queue.Add(en => { if (en.Phase == Phase.Draw) en.AdvancePhase(); if (en.Phase == Phase.Standby) en.AdvancePhase(); });
            for (int i = 0; i < DuelEngine.SpellSlots; i++)
            {
                int slot = i;
                _queue.Add(en => {
                    var c = en.Sides[side].Spells[slot];
                    if (c != null && c.Def.IsTrap && en.CanActivateSet(side,slot)) en.ActivateSetCard(side,slot);
                });
            }
            // 1. Activate useful normal/quick-play spells in hand.
            for (int i = 0; i < e.Sides[side].Hand.Count; i++)
            {
                var c = e.Sides[side].Hand[i];
                if (c.Def.IsSpell && (c.Def.RawKind == "Normal" || c.Def.RawKind == "Field" || c.Def.RawKind == "Ritual" || c.Def.RawKind == "Equip"))
                {
                    var spell = c;
                    _queue.Add(en =>
                    {
                        int idx = en.Sides[side].Hand.IndexOf(spell);
                        if (idx >= 0) en.ActivateSpell(side, idx);
                    });
                }
            }

            // 2. Summon the strongest monster that can be normal summoned.
            _queue.Add(en =>
            {
                var hand = en.Sides[side].Hand;
                int best = -1; int bestAtk = -1;
                for (int i = 0; i < hand.Count; i++)
                {
                    var d = hand[i].Def;
                    if (!d.IsMonster || d.IsExtraDeck || d.IsRitual) continue;
                    if (!en.CanNormalSummon(side, hand[i])) continue;
                    if (d.atk > bestAtk) { bestAtk = d.atk; best = i; }
                }
                if (best >= 0)
                {
                    var d = hand[best].Def;
                    if (d.atk < 1000) en.SetMonster(side,best); else en.NormalSummon(side,best,false);
                }
            });

            _queue.Add(en =>
            {
                var f = en.Sides[side];
                for (int i=f.Hand.Count-1; i>=0; i--)
                {
                    var d=f.Hand[i].Def;
                    if (d.IsTrap || (d.IsSpell && d.RawKind=="QuickPlay")) en.SetSpellTrap(side,i);
                }
                for (int z=0; z<DuelEngine.MonsterSlots; z++)
                {
                    var m=f.Monsters[z];
                    if (m==null || m.SummonedThisTurn) continue;
                    if (m.Set && en.Sides[1-side].MonsterCount==0) en.FlipSummon(side,z);
                    else if (m.DefensePosition && en.ChangePositionWouldWork(side,z) &&
                        (m.Def.atk>m.Def.def || en.Sides[1-side].MonsterCount==0)) en.ChangePosition(side,z);
                    if (en.Pending!=null || en.GameOver) break;
                }
            });

            // 3. Pendulum scales.
            _queue.Add(en =>
            {
                var hand = en.Sides[side].Hand;
                for (int i = 0; i < hand.Count; i++)
                    if (hand[i].Def.IsPendulum) { en.ActivatePendulum(side, i); break; }
            });

            // 4. Extra deck summons, strongest first.
            _queue.Add(en =>
            {
                // Work on a snapshot: SummonFromExtra removes the card from the live extra deck.
                var snapshot = new List<DuelCard>(en.Sides[side].Extra);
                foreach (var card in snapshot)
                {
                    var d = card.Def;
                    if (!d.IsExtraDeck) continue;
                    int[] mats = FindMaterials(en, side, d);
                    if (mats == null) continue;
                    int idx = en.Sides[side].Extra.IndexOf(card);
                    if (idx >= 0) en.SummonFromExtra(side, idx, mats);
                }
            });

            for (int i = 0; i < DuelEngine.MonsterSlots; i++)
            {
                int slot = i;
                _queue.Add(en => en.ActivateMonster(side,slot));
            }
            _queue.Add(en => { if (en.Phase == Phase.Main1) en.AdvancePhase(); });
            // 5. Battle with every available monster.
            _queue.Add(en =>
            {
                if (en.Phase != Phase.Battle) return;
                for (int z = 0; z < DuelEngine.MonsterSlots; z++)
                {
                    if (!en.CanAttack(side, z)) continue;
                    var opp = en.Sides[1 - side];
                    int target = -1;
                    if (opp.MonsterCount > 0)
                    {
                        // Attack the weakest opposing monster; direct only if none.
                        int bestZone = -1; int bestDef = int.MaxValue;
                        for (int o = 0; o < DuelEngine.MonsterSlots; o++)
                        {
                            var m = opp.Monsters[o];
                            if (m == null) continue;
                            int score = m.DefensePosition ? en.EffectiveDef(1 - side, m) : en.EffectiveAtk(1 - side, m);
                            if (score < bestDef) { bestDef = score; bestZone = o; }
                        }
                        target = bestZone;
                    }
                    en.DeclareAttack(side, z, target);
                    if (en.Pending != null || en.GameOver) return;
                }
            });

            _queue.Add(en => en.EndTurn());
        }

        int[] FindMaterials(DuelEngine e, int side, CardDef d)
        {
            var mons = e.Sides[side].Monsters;
            var available = new List<int>();
            for (int i = 0; i < DuelEngine.MonsterSlots; i++) if (mons[i] != null) available.Add(i);

            if (d.IsLink)
            {
                available.RemoveAll(z => !mons[z].FaceUp);
                available.Sort((a,b) => mons[a].Def.atk.CompareTo(mons[b].Def.atk));
                if (available.Count >= 2 && mons[available[1]].Def.atk < d.atk)
                    return new[] {available[0], available[1]};
                return null;
            }
            if (d.IsFusion)
            {
                if (d.materials == null || d.materials.Count == 0) return available.Count > 0 ? new[] { available[0] } : null;
                var need = new List<string>(d.materials);
                var picked = new List<int>();
                foreach (int i in available)
                {
                    for (int k = 0; k < need.Count; k++)
                    {
                        if (string.Equals(need[k], mons[i].Def.name, StringComparison.OrdinalIgnoreCase))
                        { need.RemoveAt(k); picked.Add(i); break; }
                    }
                }
                return need.Count == 0 ? picked.ToArray() : null;
            }

            if (d.IsSynchro)
            {
                foreach (int t in available)
                {
                    if (!mons[t].Def.IsTuner) continue;
                    var rest = new List<KeyValuePair<int, int>>();
                    foreach (int i in available)
                        if (i != t) rest.Add(new KeyValuePair<int, int>(i, mons[i].LevelOrRank));
                    var combo = PickSum(rest, d.level - mons[t].LevelOrRank);
                    if (combo != null)
                    {
                        var result = new List<int> { t };
                        result.AddRange(combo);
                        return result.ToArray();
                    }
                }
                return null;
            }

            if (d.IsXyz)
            {
                var same = new List<int>();
                foreach (int i in available) if (mons[i].LevelOrRank == d.level) same.Add(i);
                return same.Count >= 2 ? new[] { same[0], same[1] } : null;
            }

            return null;
        }

        static List<int> PickSum(List<KeyValuePair<int, int>> candidates, int target)
        {
            if (target <= 0) return null;
            foreach (var pair in candidates) if (pair.Value == target) return new List<int> { pair.Key };
            for (int i = 0; i < candidates.Count; i++)
                for (int j = i + 1; j < candidates.Count; j++)
                    if (candidates[i].Value + candidates[j].Value == target)
                        return new List<int> { candidates[i].Key, candidates[j].Key };
            return null;
        }

        /// <summary>Runs the next planned action. Returns false when the queue is empty.</summary>
        public bool Step(DuelEngine e)
        {
            if (e.Pending != null || e.GameOver) return false;
            if (_queue.Count == 0) return false;
            var action = _queue[0];
            _queue.RemoveAt(0);
            action(e);
            return true;
        }

        public bool HasActions => _queue.Count > 0;
    }
}
