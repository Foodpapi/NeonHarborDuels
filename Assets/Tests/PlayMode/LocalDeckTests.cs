using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using NeonHarbor.Sacred;

namespace NeonHarbor.Tests
{
    public class LocalDeckTests
    {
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
