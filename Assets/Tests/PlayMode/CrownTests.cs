using NUnit.Framework;
using NeonHarbor.Sacred;
using UnityEngine;

namespace NeonHarbor.Tests
{
    public class CrownTests
    {
        [Test] public void ConcordanceRequiresThreeSeparateTurns()
        {
            var duel=new DuelEngine(CardCodex.Load(),17);
            duel.BeginConcordance();
            duel.Damage(1,9000);
            Assert.AreEqual(1,duel.Sides[1].LP);
            Assert.IsFalse(duel.GameOver);
            for(int i=0;i<3;i++)
            {
                duel.TurnNumber=1+2*i;
                duel.TurnPlayer=1;
                duel.Phase=Phase.Main1;
                Assert.IsFalse(duel.CanRelease);
                duel.TurnPlayer=0;
                duel.ReleaseMemory();
                duel.Phase=Phase.Main2;
                duel.ReleaseMemory();
                Assert.AreEqual(2-i,duel.CaptiveMemories);
            }
            duel.Damage(1,1);
            Assert.IsTrue(duel.GameOver);
            Assert.AreEqual(0,duel.Winner);
        }

        [Test] public void CrownResourcesAndRoute()
        {
            var route=Resources.Load<TextAsset>("Crown/Route").text.Trim().Split('\n');
            var lines=Resources.Load<TextAsset>("Crown/Story").text.Trim().Split('\n');
            int cursor=1;
            foreach(var row in route)
            {
                var cols=row.Split('|');
                Assert.AreEqual(8,cols.Length);
                Assert.AreEqual(cursor,int.Parse(cols[2]));
                cursor=int.Parse(cols[3])+1;
                Assert.IsNotNull(Resources.Load<Texture2D>("Crown/Maps/"+cols[0]));
                Assert.IsNotNull(Resources.Load<Texture2D>("Crown/Actors/"+cols[1]));
            }
            Assert.AreEqual(lines.Length+1,cursor);
            foreach(var line in lines) Assert.IsNotNull(Resources.Load<Texture2D>("Crown/Actors/"+line.Split('|')[1]));
        }
    }
}
