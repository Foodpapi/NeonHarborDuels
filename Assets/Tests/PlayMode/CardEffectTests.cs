using NUnit.Framework;
using NeonHarbor.Sacred;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonHarbor.Tests
{
    public class CardEffectTests
    {
        DuelEngine duel;
        Field a, b;
        CardCodex db;

        [OneTimeSetUp] public void Load()
        {
            db = CardCodex.LoadJson(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"Sacred","cards.json")));
        }

        [SetUp] public void Begin()
        {
            duel = new DuelEngine(db,17) { TurnNumber = 3, Phase = Phase.Main1 };
            a = duel.Sides[0];
            b = duel.Sides[1];
        }

        DuelCard Card(int id) => new DuelCard(db.Get(id));
        DuelCard Monster(int id) => new DuelCard(db.Get(id)) { FaceUp = true };
        DuelCard Set(int id) => new DuelCard(db.Get(id)) { Set = true, SetOnTurn = 2 };
        bool Play(int id)
        {
            a.Hand.Add(Card(id));
            return duel.ActivateSpell(0,a.Hand.Count-1);
        }

        [TestCase(5,500)] [TestCase(11,800)]
        public void SummonDamage(int id,int damage)
        {
            a.Hand.Add(Card(id));
            b.Spells[0] = Set(51);
            Assert.True(duel.SpecialSummonFromHand(0,0,false));
            Assert.IsNull(duel.Pending);
            Assert.AreEqual(8000-damage,b.LP);
        }

        [TestCase(4)] [TestCase(21)] [TestCase(7)] [TestCase(14)]
        public void SummonDrawOrSearch(int id)
        {
            var expected = Card(id == 14 ? 2 : 15);
            a.Deck.Add(Card(3));
            a.Deck.Add(expected);
            a.Hand.Add(Card(id));
            Assert.True(duel.SpecialSummonFromHand(0,0,false));
            Assert.AreSame(expected,a.Hand[0]);
        }

        [TestCase(21,15)] [TestCase(25,25)]
        public void ScaleSearch(int id,int target)
        {
            a.Hand.Add(Card(id));
            a.Deck.Add(Card(3));
            a.Deck.Add(Card(target));
            Assert.True(duel.ActivatePendulum(0,0));
            Assert.AreEqual(target,a.Hand[0].Def.id);
            Assert.AreSame(a.Spells[0],a.Pendulum[0]);
        }

        [Test] public void CounterStopsSpellAndConsumesBothExactlyOnce()
        {
            b.Spells[0] = Set(51);
            a.Monsters[0] = Monster(18);
            a.Deck.Add(Card(1));
            Assert.True(Play(30));
            duel.ResolvePrompt(0);
            Assert.IsNull(duel.Pending);
            Assert.AreEqual(8000,b.LP);
            Assert.AreEqual(1,a.Grave.Count);
            Assert.AreEqual(1,b.Grave.Count);
            Assert.AreEqual(0,a.SpellCount+b.SpellCount);
        }

        [Test] public void CounterToCounterRestoresOriginalEffect()
        {
            a.Spells[0] = Set(51);
            b.Spells[0] = Set(51);
            Assert.True(Play(30));
            duel.ResolvePrompt(0);
            duel.ResolvePrompt(0);
            Assert.AreEqual(7000,b.LP);
            Assert.AreEqual(3,a.Grave.Count+b.Grave.Count);
        }

        [Test] public void RescueTracksExactVictimAndIgnoresFreshTrap()
        {
            a.Spells[0] = Set(53);
            a.Spells[0].SetOnTurn = 3;
            a.Monsters[0] = Monster(1);
            duel.DestroyMonster(0,0);
            Assert.Zero(a.MonsterCount);
            a.Spells[0].SetOnTurn = 2;
            var victim = a.Monsters[0] = Monster(2);
            duel.DestroyMonster(0,0);
            Assert.AreSame(victim,a.Monsters[0]);
            Assert.True(victim.DefensePosition);
            Assert.AreEqual(1,a.Grave[0].Def.id);
        }

        [Test] public void ContinuousTrapOnlyAffectsAttackWhileActive()
        {
            var m = b.Monsters[0] = Monster(1);
            a.Spells[0] = Set(52);
            Assert.AreEqual(m.Def.atk,duel.EffectiveAtk(1,m));
            Assert.True(duel.ActivateSetCard(0,0));
            Assert.AreEqual(m.Def.atk-200,duel.EffectiveAtk(1,m));
            Assert.AreEqual(m.Def.def,duel.EffectiveDef(1,m));
            duel.DestroySpell(0,0);
            Assert.AreEqual(m.Def.atk,duel.EffectiveAtk(1,m));
        }

        [Test] public void DrawDiscardOnce()
        {
            a.Monsters[0] = Monster(18);
            a.Deck.Add(Card(2));
            a.Deck.Add(Card(3));
            Assert.True(duel.ActivateMonster(0,0));
            Assert.False(duel.ActivateMonster(0,0));
            Assert.Zero(a.Hand.Count);
            Assert.AreEqual(3,a.Grave[0].Def.id);
            Assert.AreEqual(1,a.Deck.Count);
        }

        [Test] public void DiscardPromptPausesUntilResolved()
        {
            b.Monsters[0] = Monster(18); // Harbor Vanguard
            b.Hand.Add(Card(1));
            b.Deck.Add(Card(3));
            duel.TurnPlayer = 1;
            duel.Phase = Phase.Main1;
            Assert.True(duel.ActivateMonster(1,0)); // ignition effect, activated on its owner's turn
            Assert.AreEqual(PromptKind.SelectCard,duel.Pending.Kind);
            duel.ResolvePrompt(-1); // the discard is mandatory - it cannot be cancelled
            Assert.AreEqual(PromptKind.SelectCard,duel.Pending.Kind);
            duel.ResolvePrompt(1);
            Assert.AreEqual(3,b.Grave[0].Def.id);
            Assert.AreEqual(1,b.Hand[0].Def.id);
            Assert.IsNull(duel.Pending);
            Assert.Zero(duel.Chain.Count);
        }

        [Test] public void XyzConsumesOneMaterialPerTurn()
        {
            a.Monsters[0] = Monster(2);
            a.Monsters[1] = Monster(3);
            a.Extra.Add(Card(19));
            b.Monsters[0] = Monster(1);
            b.Monsters[1] = Monster(2);
            Assert.True(duel.SummonFromExtra(0,0,new[] {0,1}));
            Assert.True(duel.ActivateMonster(0,0));
            Assert.False(duel.ActivateMonster(0,0));
            Assert.AreEqual(1,b.MonsterCount);
            Assert.AreEqual(1,a.Grave.Count);
            Assert.AreEqual(1,a.Monsters[0].MaterialCards.Count);
        }

        [Test] public void RitualCounterPreservesMaterials()
        {
            a.Hand.Add(Card(20));
            a.Hand.Add(Card(9));
            b.Spells[0] = Set(51);
            Assert.True(Play(33));
            duel.ResolvePrompt(0);
            Assert.AreEqual(2,a.Hand.Count);
            Assert.True(Play(33));
            Assert.AreEqual(20,a.Monsters[0].Def.id);
            Assert.AreEqual(9000,a.LP);
        }

        [Test] public void EquipAndFieldDoNotIncreaseDefense()
        {
            var m = a.Monsters[0] = Monster(15);
            Assert.True(Play(34));
            Assert.True(Play(35));
            Assert.AreEqual(m.Def.atk+700,duel.EffectiveAtk(0,m));
            Assert.AreEqual(m.Def.def,duel.EffectiveDef(0,m));
            duel.DestroyMonster(0,0);
            Assert.Zero(a.SpellCount);
            Assert.Zero(m.EquipAtk);
        }

        [Test] public void AttackResponsesOnlyHitAttackers()
        {
            a.Monsters[0] = Monster(2);
            a.Monsters[1] = Monster(1);
            a.Monsters[1].Position = CardPosition.Defense;
            b.Spells[0] = Set(54);
            duel.Phase = Phase.Battle;
            Assert.True(duel.DeclareAttack(0,0,-1));
            duel.ResolvePrompt(0);
            Assert.IsNull(a.Monsters[0]);
            Assert.NotNull(a.Monsters[1]);
            Assert.AreEqual(8000,b.LP);
        }

        [Test] public void AttackNegation()
        {
            a.Monsters[0] = Monster(2);
            b.Spells[0] = Set(50);
            duel.Phase = Phase.Battle;
            Assert.True(duel.DeclareAttack(0,0,-1));
            duel.ResolvePrompt(0);
            Assert.AreEqual(8000,b.LP);
            Assert.True(a.Monsters[0].AttackedThisTurn);
        }

        [Test] public void TemporaryEffectsExpireAtTurnBoundary()
        {
            var m = a.Monsters[0] = Monster(2);
            b.Deck.Add(Card(3));
            Assert.True(Play(36));
            Assert.True(Play(38));
            Assert.AreEqual(m.Def.atk+800,duel.EffectiveAtk(0,m));
            Assert.True(m.PiercingThisTurn);
            duel.EndTurn();
            Assert.AreEqual(m.Def.atk,duel.EffectiveAtk(0,m));
            Assert.False(m.PiercingThisTurn);
        }

        [Test] public void SpecialSummonConditionAndNestedHeal()
        {
            a.Hand.Add(Card(16));
            a.Grave.Add(Card(8));
            a.Grave.Add(Card(1));
            Assert.True(Play(39));
            Assert.AreEqual(8500,a.LP);
            Assert.AreEqual(2,a.MonsterCount);
            a.Hand.Add(Card(2));
            Assert.False(Play(39));
        }

        [Test] public void DrawBanishAndSearch()
        {
            Assert.False(Play(37));
            a.Deck.Add(Card(15));
            a.Deck.Add(Card(3));
            a.Deck.Add(Card(2));
            a.Deck.Add(Card(1));
            Assert.True(Play(31));
            Assert.True(Play(37));
            Assert.AreEqual(31,a.Banished[0].Def.id);
            Assert.True(Play(32));
            Assert.Zero(a.Deck.Count);
            Assert.AreEqual(15,a.Hand[a.Hand.Count-1].Def.id);
        }

        [Test] public void FusionAndRemovalIncludeFieldZone()
        {
            a.Monsters[0] = Monster(16);
            a.Monsters[1] = Monster(1);
            a.Extra.Add(Card(17));
            b.FieldSpell = Monster(35);
            Assert.True(duel.SummonFromExtra(0,0,new[] {0,1}));
            Assert.IsNull(b.FieldSpell);
            b.Spells[0] = Set(50);
            a.Hand.Add(Card(23));
            Assert.True(duel.SpecialSummonFromHand(0,0,false));
            Assert.Zero(b.SpellCount);
            b.FieldSpell = Monster(35);
            b.Spells[0] = Set(50);
            Assert.True(Play(40));
            Assert.IsNull(b.FieldSpell);
            Assert.Zero(b.SpellCount);
        }

        [Test] public void SummonReducesEnemyAttack()
        {
            var m = b.Monsters[0] = Monster(2);
            a.Hand.Add(Card(12));
            Assert.True(duel.SpecialSummonFromHand(0,0,false));
            Assert.AreEqual(m.Def.atk-200,duel.EffectiveAtk(1,m));
        }

        [Test] public void SpriteRevivesLowLevelMonsterFromGrave()
        {
            a.Grave.Add(Card(8));   // Lantern Spirit, level 2
            a.Grave.Add(Card(1));   // Harbor Dragon, level 7 - not eligible
            a.Hand.Add(Card(16));   // Neon Sprite
            Assert.True(duel.SpecialSummonFromHand(0,0,false));
            Assert.AreEqual(2,a.MonsterCount);
            Assert.AreEqual(8,a.Monsters[1].Def.id);
            Assert.AreEqual(1,a.Grave.Count);
        }

        [Test] public void FusionSummonDestroysOpponentSpellTrap()
        {
            a.Monsters[0] = Monster(16); // Neon Sprite (material)
            a.Monsters[1] = Monster(1);  // Harbor Dragon (material)
            a.Extra.Add(Card(17));       // Neon Leviathan
            b.Spells[0] = Set(50);
            Assert.True(duel.SummonFromExtra(0,0,new[]{0,1}));
            Assert.Zero(b.SpellCount);
            Assert.AreEqual(1,b.Grave.Count);
        }

        [Test] public void LinkSummonUsesTwoFaceUpMaterials()
        {
            a.Monsters[0] = Monster(2);
            a.Monsters[1] = Monster(15);
            a.Extra.Add(Card(26)); // Breakwater Relay, LINK-2
            Assert.True(duel.SummonFromExtra(0,0,new[]{0,1}));
            Assert.AreEqual(26,a.Monsters[5].Def.id);
            Assert.AreEqual(1,a.MonsterCount);
        }

        [Test] public void PendulumSummonTriggersOracleDraw()
        {
            a.Hand.Add(Card(21)); // Harbor Oracle, scale 3
            a.Hand.Add(Card(25)); // Beacon Pilot, scale 8
            Assert.True(duel.ActivatePendulum(0,0));
            Assert.True(duel.ActivatePendulum(0,0));

            var low = Card(15); // Abyss Fish, level 3 - not strictly between the scales
            a.Hand.Add(low);
            Assert.False(duel.CanSwing(0,low));
            a.Hand.Remove(low);

            var oracle = Card(21);
            a.Hand.Add(oracle);
            a.Deck.Add(Card(3));
            int hand = a.Hand.Count;
            Assert.True(duel.CanSwing(0,oracle));
            Assert.True(duel.Swing(0,new List<DuelCard>{oracle}));
            Assert.IsTrue(System.Array.IndexOf(a.Monsters,oracle) >= 0);
            Assert.AreEqual(hand,a.Hand.Count); // pendulum summoned, then drew 1
        }

        [Test] public void PiercingBattleDealsDefenseDifference()
        {
            a.Monsters[0] = Monster(1); // 2500 ATK
            a.Monsters[0].PiercingThisTurn = true;
            b.Monsters[0] = Monster(3); // 2000 DEF
            b.Monsters[0].Position = CardPosition.Defense;
            duel.Phase = Phase.Battle;
            Assert.True(duel.DeclareAttack(0,0,0));
            Assert.Zero(b.MonsterCount);
            Assert.AreEqual(7500,b.LP);
            Assert.AreEqual(1,a.MonsterCount);
        }

        [Test] public void DirectAttackDealsDamage()
        {
            a.Monsters[0] = Monster(2); // 1800 ATK
            duel.Phase = Phase.Battle;
            Assert.True(duel.DeclareAttack(0,0,-1));
            Assert.AreEqual(6200,b.LP);
        }

        [Test] public void TributeSummonUsesTwoMonsters()
        {
            a.Monsters[0] = Monster(3);
            a.Monsters[1] = Monster(2);
            a.Hand.Add(Card(1)); // Harbor Dragon, level 7 - two tributes
            Assert.True(duel.NormalSummon(0,0,false));
            Assert.AreEqual(1,a.MonsterCount);
            Assert.AreEqual(1,a.Monsters[0].Def.id);
            Assert.AreEqual(2,a.Grave.Count);
        }

        [Test] public void MonsterIgnitionEffectIsNotChainable()
        {
            a.Monsters[0] = Monster(18); // Harbor Vanguard
            a.Deck.Add(Card(2));
            a.Deck.Add(Card(3));
            b.Hand.Add(Card(30)); // Harbor Bolt
            duel.TurnPlayer = 1;
            Assert.True(duel.ActivateSpell(1,0));
            Assert.IsNull(duel.Pending);     // no chain window for the ignition effect
            Assert.AreEqual(7000,a.LP);
            Assert.Zero(a.Hand.Count);      // it never drew or discarded
        }

        [Test] public void TrapCannotActivateTheTurnItIsSet()
        {
            a.Monsters[0] = Monster(2);
            b.Monsters[0] = Monster(1);
            var ward = Set(50);
            ward.SetOnTurn = duel.TurnNumber;
            a.Spells[0] = ward;
            duel.TurnPlayer = 1;
            duel.Phase = Phase.Battle;
            Assert.True(duel.DeclareAttack(1,0,0));
            Assert.IsNull(duel.Pending); // the fresh trap is not offered
            Assert.Zero(a.MonsterCount);
        }

        [Test] public void MonsterThatChangedPositionCannotAttack()
        {
            a.Monsters[0] = Monster(2);
            a.Monsters[0].Position = CardPosition.Defense;
            duel.Phase = Phase.Main1;
            Assert.True(duel.ChangePosition(0,0));
            duel.Phase = Phase.Battle;
            Assert.False(duel.CanAttack(0,0));
        }

        [Test] public void EndPhaseHandLimitLetsYouChooseTheDiscard()
        {
            for (int i = 0; i < 7; i++) a.Hand.Add(Card(2));
            b.Deck.Add(Card(3));
            duel.TurnPlayer = 0;
            duel.Phase = Phase.End;
            duel.AdvancePhase();
            Assert.AreEqual(PromptKind.HandLimit,duel.Pending.Kind);
            Assert.AreEqual(7,duel.Pending.Options.Count);
            var chosen = duel.Pending.Options[2].Card;
            duel.ResolvePrompt(2);
            Assert.AreEqual(6,a.Hand.Count);
            Assert.IsTrue(a.Grave.Contains(chosen));
            Assert.IsNull(duel.Pending);
            Assert.AreEqual(1,duel.TurnPlayer);
        }
    }
}
