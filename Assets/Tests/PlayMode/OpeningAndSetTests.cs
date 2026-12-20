using System;
using System.IO;
using NUnit.Framework;
using NeonHarbor.Duel;

namespace NeonHarbor.Tests
{
    public class OpeningAndSetTests
    {
        static byte[] Message(byte type, Action<BinaryWriter> payload)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(type);
            payload(writer);
            return stream.ToArray();
        }

        static void Location(BinaryWriter w, byte seat, byte zone, uint index, uint position)
        {
            w.Write(seat); w.Write(zone); w.Write(index); w.Write(position);
        }

        [TestCase(0,4,8)]
        [TestCase(1,4,8)]
        [TestCase(0,8,2)]
        [TestCase(1,8,2)]
        public void SetSurvivesHiddenCodeAndRevealsOnFlip(int player,int location,int position)
        {
            var state = new DuelState();
            byte seat=(byte)player, zone=(byte)location;
            FieldCard Current() => zone==4 ? state.Monster(player,2) : state.Spell(player,2);
            state.Apply(Message(Msg.Set,w=>{
                w.Write(0u);
                Location(w,seat,zone,2,(uint)position);
            }));
            Assert.True(Current().Present);
            Assert.True(Current().FaceDown);
            state.Apply(Message(Msg.PosChange,w=>{
                w.Write(123u); w.Write(seat); w.Write(zone); w.Write((byte)2);
                w.Write((byte)position); w.Write((byte)1);
            }));
            Assert.False(Current().FaceDown);
            Assert.AreEqual(123u,Current().Code);
        }

        [Test] public void SetConfirmationKeepsKnownCardAndOnlyRemovesOneCopy()
        {
            var state=new DuelState();
            state.Apply(Message(Msg.Draw,w=>{
                w.Write((byte)0); w.Write(2u);
                w.Write(123u); w.Write(1u); w.Write(456u); w.Write(1u);
            }));
            state.Apply(Message(Msg.Move,w=>{
                w.Write(123u); Location(w,0,2,0,1); Location(w,0,8,3,2);
            }));
            state.Apply(Message(Msg.Set,w=>{ w.Write(0u); Location(w,0,8,3,2); }));
            Assert.AreEqual(123u,state.Spell(0,3).Code);
            Assert.True(state.Spell(0,3).FaceDown);
            CollectionAssert.AreEqual(new uint[]{456},state.Zone(0,2));
            state.Apply(Message(Msg.Move,w=>{
                w.Write(123u); Location(w,0,8,3,2); Location(w,0,16,0,1);
            }));
            Assert.False(state.Spell(0,3).Present);
        }

        [Test] public void ShufflePreservesDeckAndVariesBothEnds()
        {
            Assert.True(DeckListFile.TryLoadStarterDeckPegasus(out var deck,out _));
            var original=(uint[])deck.Clone();
            var random=new Random(23);
            var first=OpeningShuffle.MainDeck(deck,random);
            var second=OpeningShuffle.MainDeck(deck,random);
            CollectionAssert.AreEqual(original,deck);
            CollectionAssert.AreEquivalent(original,first);
            CollectionAssert.AreEquivalent(original,second);
            foreach (int start in new[]{0,deck.Length-5})
                CollectionAssert.AreNotEquivalent(new ArraySegment<uint>(first,start,5),
                    new ArraySegment<uint>(second,start,5));
        }
    }
}
