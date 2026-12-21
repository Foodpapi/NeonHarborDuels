using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using NeonHarbor.Sacred;

namespace NeonHarbor.Tests
{
    public class LocalDeckTests
    {
        [Test] public void NicoStartsWithExactlyTheShippedList()
        {
            var save = new SaveData();
            Assert.True(NicoStarter.Seed(save));
            Assert.True(Duel.DeckListFile.TryLoadStarterDeckPegasus(out var expected,out var extra));
            Assert.IsEmpty(extra);
            Assert.True(NicoStarter.TryNative(save.deck,out var main));
            CollectionAssert.AreEqual(expected,main);
            Assert.AreEqual(50,save.collection.Count);
            Assert.False(NicoStarter.Seed(save));
            foreach (uint id in save.deck) Assert.AreEqual(1,save.collection[id]);
            Assert.IsEmpty(LocalLibrary.Validate(save.deck,CardCodex.Load(),id=>save.collection[(uint)id]));
        }

        [Test] public void OldStarterReplacedWithoutLosingPurchasesOrProgress()
        {
            var save = new SaveData { crownStep=7, money=123 };
            foreach (int id in SacredDecks.PlayerMain) save.deck.Add((uint)id);
            foreach (int id in SacredDecks.PlayerExtra) save.deck.Add((uint)id);
            foreach (uint id in save.deck) save.AddCard(id,1);
            save.AddCard(1,1);
            save.deck.Reverse();
            Assert.True(NicoStarter.Seed(save));
            Assert.True(NicoStarter.TryNative(save.deck,out _));
            Assert.AreEqual(1,save.collection[1]);
            Assert.AreEqual(123,save.money);
            Assert.AreEqual(7,save.crownStep);
        }

        [Test] public void EditedDeckIsPreserved()
        {
            var save = new SaveData();
            save.deck.Add(7);
            Assert.True(NicoStarter.Seed(save));
            CollectionAssert.AreEqual(new uint[]{7},save.deck);
            Assert.False(NicoStarter.TryNative(save.deck,out _));
        }

        [Test] public void LegacySaveKeepsInventory()
        {
            var s=SaveData.FromJson("{\"money\":77,\"collection\":{\"2\":3},\"deck\":[2],\"flags\":null}");
            Assert.AreEqual(SaveData.CurrentVersion,s.version);
            Assert.AreEqual(77,s.money);
            Assert.AreEqual(3,s.collection[2u]);
            Assert.AreEqual(2u,s.deck[0]);
            Assert.IsNotNull(s.flags);
        }
        [Test] public void FutureSaveRejected()
        {
            Assert.Throws<InvalidDataException>(()=>SaveData.FromJson("{\"version\":9999}"));
        }
        [Test] public void StarterValidAndOwnershipEnforced()
        {
            var db=CardCodex.Load();
            var cards=new List<uint>();
            foreach(int id in SacredDecks.PlayerMain) cards.Add((uint)id);
            foreach(int id in SacredDecks.PlayerExtra) cards.Add((uint)id);
            Assert.IsEmpty(LocalLibrary.Validate(cards,db,id=>3));
            Assert.IsNotEmpty(LocalLibrary.Validate(cards,db,id=>0));
            Assert.IsNotEmpty(LocalLibrary.Validate(cards.GetRange(0,39),db,id=>3));
            cards.Add(1000000000u);
            Assert.IsNotEmpty(LocalLibrary.Validate(cards,db,id=>3));
        }
        [Test] public void CopyLimitEnforced()
        {
            var cards=new List<uint>();
            foreach(int id in SacredDecks.PlayerMain) cards.Add((uint)id);
            cards.AddRange(new uint[]{2,2,2,2});
            Assert.IsNotEmpty(LocalLibrary.Validate(cards,CardCodex.Load(),id=>99));
        }
    }
}
