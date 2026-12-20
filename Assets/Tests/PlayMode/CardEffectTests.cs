using NUnit.Framework;
using NeonHarbor.Sacred;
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

        [Test] public void DiscardResumesRemainingChain()
        {
            b.Monsters[0] = Monster(18);
            b.Hand.Add(Card(1));
            b.Deck.Add(Card(3));
            Assert.True(Play(30));
            duel.ResolvePrompt(0);
            Assert.AreEqual(PromptKind.SelectCard,duel.Pending.Kind);
            duel.ResolvePrompt(-1);
            Assert.AreEqual(8000,b.LP);
            duel.ResolvePrompt(1);
            Assert.AreEqual(3,b.Grave[0].Def.id);
            Assert.AreEqual(1,b.Hand[0].Def.id);
            Assert.AreEqual(7000,b.LP);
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
    }
}
