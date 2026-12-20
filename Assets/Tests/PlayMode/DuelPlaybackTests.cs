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
