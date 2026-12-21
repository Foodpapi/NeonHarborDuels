using System.Collections.Generic;
using System.IO;
using NeonHarbor.Duel;
using NUnit.Framework;

namespace NeonHarbor.Tests
{
    public class DuelPlaybackTests
    {
        static byte[] Play(byte seat,uint code,uint slot,uint position)
        {
            using var stream=new MemoryStream();
            using var w=new BinaryWriter(stream);
            w.Write(Msg.Move); w.Write(code);
            w.Write(seat); w.Write((byte)OcgDuel.LocHand); w.Write(0u); w.Write(0u);
            w.Write(seat); w.Write((byte)OcgDuel.LocMzone); w.Write(slot); w.Write(position);
            return stream.ToArray();
        }

        [TestCase(0)]
        [TestCase(1)]
        public void BotPlaysLandSeparatelyBeforeResult(int human)
        {
            byte bot=(byte)(1-human);
            var state=new DuelState();
            var clock=new DuelPlayback();
            var queue=new Queue<byte[]>();
            queue.Enqueue(Play(bot,123,0,1));
            queue.Enqueue(Play(bot,456,1,8));
            queue.Enqueue(new byte[]{Msg.Win,bot,0});
            Assert.False(clock.Advance(state,queue,human,0));
            Assert.True(clock.Flying);
            Assert.False(state.Monster(bot,0).Present);
            Assert.False(clock.Advance(state,queue,human,.55f));
            Assert.False(state.Monster(bot,0).Present);
            Assert.False(clock.Advance(state,queue,human,.8f));
            Assert.AreEqual(123u,state.Monster(bot,0).Code);
            Assert.False(clock.Flying);
            Assert.False(clock.Advance(state,queue,human,1.6f));
            Assert.True(clock.Flying);
            Assert.Zero(clock.Code,"Set cards must never reveal the artwork");
            Assert.False(clock.Advance(state,queue,human,2.4f));
            Assert.True(state.Monster(bot,1).FaceDown);
            Assert.AreEqual(-1,state.Winner);
            Assert.True(clock.Advance(state,queue,human,3.3f));
            Assert.AreEqual(bot,state.Winner);
        }

        [Test] public void EmptyQueueStillWaitsForPlayerLandingBeforePrompt()
        {
            var queue=new Queue<byte[]>();
            queue.Enqueue(Play(0,222,2,1));
            var state=new DuelState();
            var clock=new DuelPlayback();
            Assert.False(clock.Advance(state,queue,0,0));
            Assert.IsEmpty(queue);
            Assert.False(clock.Advance(state,queue,0,.5f));
            Assert.True(state.Monster(0,2).Present);
            Assert.True(clock.Advance(state,queue,0,.8f));
        }

        [Test] public void HandAndExtraZoneCoordinatesMatchBothSeats()
        {
            Assert.AreEqual(745,DuelPlayback.Hand(2,5,true).x);
            Assert.AreEqual(75,DuelPlayback.Hand(2,5,false).y);
            Assert.AreEqual(DuelPlayback.Socket(true,true,5),DuelPlayback.Socket(false,true,6));
            Assert.AreEqual(DuelPlayback.Socket(true,true,6),DuelPlayback.Socket(false,true,5));
            Assert.AreEqual(0,DuelPlayback.Ease(0));
            Assert.AreEqual(1,DuelPlayback.Ease(1));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void OpeningDrawsLandOneAtATimeAndRespectSeats(int human)
        {
            var state=new DuelState();
            var clock=new DuelPlayback();
            var queue=new Queue<byte[]>();
            queue.Enqueue(new byte[]{Msg.Start,(byte)human,64,31,0,0,64,31,0,0,40,0,5,0,44,0,8,0});
            queue.Enqueue(new byte[]{Msg.Draw,0,2,0,0,0,42,0,0,0,1,0,0,0,43,0,0,0,1,0,0,0});
            queue.Enqueue(new byte[]{Msg.NewTurn,1});
            Assert.False(clock.Advance(state,queue,human,0));
            Assert.AreEqual(40,state.Zone(0,1).Count);
            Assert.AreEqual(44,state.Zone(1,1).Count);
            Assert.AreEqual(5,state.Zone(0,64).Count);
            Assert.AreEqual(8,state.Zone(1,64).Count);
            Assert.AreEqual(human==0 ? 42u : 0u,clock.Code);
            Assert.IsEmpty(state.Zone(0,2));
            Assert.False(clock.Advance(state,queue,human,.25f));
            Assert.AreEqual(39,state.Zone(0,1).Count);
            Assert.AreEqual(1,state.Zone(0,2).Count);
            Assert.False(clock.Advance(state,queue,human,.32f));
            Assert.AreEqual(human==0 ? 43u : 0u,clock.Code);
            Assert.AreEqual(0,state.TurnCount);
            Assert.False(clock.Advance(state,queue,human,.6f));
            Assert.AreEqual(38,state.Zone(0,1).Count);
            Assert.AreEqual(2,state.Zone(0,2).Count);
            Assert.AreEqual(human==0 ? 43u : 0u,state.Zone(0,2)[1]);
        }

        [Test] public void HiddenBanishRemovesMonsterWithoutExposingArt()
        {
            var state=new DuelState();
            state.Apply(Play(0,99,0,1));
            var move=Play(0,99,0,8);
            move[6]=(byte)OcgDuel.LocMzone;
            move[16]=(byte)OcgDuel.LocRemoved;
            var queue=new Queue<byte[]>();
            queue.Enqueue(move);
            var clock=new DuelPlayback();
            Assert.False(clock.Advance(state,queue,0,0));
            Assert.Zero(clock.Code);
            Assert.True(state.Monster(0,0).Present);
            Assert.False(clock.Advance(state,queue,0,.5f));
            Assert.False(state.Monster(0,0).Present);
            CollectionAssert.AreEqual(new uint[]{0},state.Zone(0,32));
        }

        [Test] public void PublicStatsFollowTheMonsterAndClearOnRemoval()
        {
            var state=new DuelState();
            state.Apply(Play(1,99,5,4));
            state.Apply(new byte[]{255,1,5,1,0,0,0,80,5,0,0,88,2,0,0});
            Assert.True(state.Monster(1,5).HasStats);
            Assert.AreEqual(1360,state.Monster(1,5).Attack);
            Assert.AreEqual(600,state.Monster(1,5).DefenseValue);
            var move=Play(1,99,0,1);
            move[6]=4; move[7]=5; move[16]=16;
            state.Apply(move);
            Assert.False(state.Monster(1,5).HasStats);
            CollectionAssert.AreEqual(new uint[]{99},state.Zone(1,16));
        }

        static byte[] HandOrder(byte seat,params uint[] cards)
        {
            using var stream=new MemoryStream();
            using var w=new BinaryWriter(stream);
            w.Write(Msg.ShuffleHand); w.Write(seat); w.Write((uint)cards.Length);
            foreach (uint code in cards) w.Write(code);
            return stream.ToArray();
        }

        static byte[] Discard(byte seat,uint code,uint index,uint graveIndex)
        {
            using var stream=new MemoryStream();
            using var w=new BinaryWriter(stream);
            w.Write(Msg.Move); w.Write(code);
            w.Write(seat); w.Write((byte)OcgDuel.LocHand); w.Write(index); w.Write(10u);
            w.Write(seat); w.Write((byte)OcgDuel.LocGrave); w.Write(graveIndex); w.Write(1u);
            return stream.ToArray();
        }

        [TestCase(0)]
        [TestCase(1)]
        public void GracefulCharityBothFlightsRemoveTheSelectedCards(int player)
        {
            byte seat=(byte)player;
            const uint castleWalls=44209392, gryphonWing=55608151;
            var state=new DuelState();
            var clock=new DuelPlayback();
            var queue=new Queue<byte[]>();
            state.Apply(HandOrder(seat,11,castleWalls,22,gryphonWing,33));
            queue.Enqueue(Discard(seat,castleWalls,1,0));
            // The original fourth slot now holds a different card.
            queue.Enqueue(Discard(seat,gryphonWing,3,1));
            Assert.False(clock.Advance(state,queue,player,0));
            Assert.AreEqual(1u,clock.From.Sequence);
            Assert.False(clock.Advance(state,queue,player,.5f));
            CollectionAssert.AreEqual(new uint[]{11,22,gryphonWing,33},state.Zone(seat,2));
            Assert.False(clock.Advance(state,queue,player,.8f));
            Assert.AreEqual(2u,clock.From.Sequence);
            Assert.AreEqual(gryphonWing,clock.Code);
            Assert.False(clock.Advance(state,queue,player,1.3f));
            CollectionAssert.AreEqual(new uint[]{11,22,33},state.Zone(seat,2));
            CollectionAssert.AreEqual(new uint[]{castleWalls,gryphonWing},state.Zone(seat,16));
        }

        [Test] public void HandSnapshotPreservesDuplicatesAndReplacesOnlyItsSeat()
        {
            var state=new DuelState();
            state.Apply(HandOrder(1,0,0));
            state.Apply(HandOrder(0,42,42,7));
            state.Apply(HandOrder(0,42,7,42));
            state.Apply(Discard(0,42,2,0));
            CollectionAssert.AreEqual(new uint[]{42,7},state.Zone(0,2));
            state.Apply(new byte[]{Msg.ShuffleHand,0,2,0,0,0,42,0,0,0});
            Assert.AreEqual(2,state.Zone(0,2).Count);
            state.Apply(HandOrder(0));
            Assert.IsEmpty(state.Zone(0,2));
            Assert.AreEqual(2,state.Zone(1,2).Count);
        }

        [Test] public void SacredAiDoesNotSetMultipleTrapsInOneStep()
        {
            var db=Sacred.CardCodex.Load();
            var duel=new Sacred.DuelEngine(db,17) { TurnPlayer=1, TurnNumber=2, Phase=Sacred.Phase.Main1 };
            var ai=new Sacred.DuelAi(1,17);
            var side=duel.Sides[1];
            for (int i=0;i<3;i++) side.Hand.Add(new Sacred.DuelCard(db.Get(50)));
            ai.Plan(duel);
            int count=0;
            for (int n=0;n<64 && count<3 && ai.HasActions;n++)
            {
                ai.Step(duel);
                Assert.LessOrEqual(side.SpellCount-count,1);
                count=side.SpellCount;
            }
            Assert.AreEqual(3,count);
        }
    }
}
