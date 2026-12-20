using NeonHarbor.Crown;
using NUnit.Framework;
using UnityEngine;

namespace NeonHarbor.Tests
{
    public class NicoWalkTests
    {
        NicoWalk actor;

        [SetUp] public void Create()
        {
            actor=new GameObject("Nico test").AddComponent<NicoWalk>();
        }

        [TearDown] public void Cleanup() => Object.Destroy(actor.gameObject);

        [TestCase(0,1,NicoWalk.Facing.Down)]
        [TestCase(0,-1,NicoWalk.Facing.Up)]
        [TestCase(1,0,NicoWalk.Facing.Right)]
        [TestCase(-1,0,NicoWalk.Facing.Left)]
        public void AlternatesFeetThenKeepsFacing(int x,int y,NicoWalk.Facing facing)
        {
            Assert.AreEqual(8,actor.GetComponent<Animation>().GetClipCount());
            var step=new Vector2(x,y)*(NicoWalk.CycleDistance/4f);
            actor.Step(step*1.1f);
            Assert.AreEqual(facing,actor.Direction);
            Assert.AreEqual(1,actor.Pose);
            actor.Step(step*2);
            Assert.AreEqual(2,actor.Pose);
            actor.Step(Vector2.zero);
            Assert.IsFalse(actor.Moving);
            Assert.AreEqual(0,actor.Pose);
            Assert.AreEqual(facing,actor.Direction);
        }

        [Test] public void DiagonalMovementKeepsFacingUntilDirectionChanges()
        {
            actor.Step(Vector2.left);
            actor.Step(new Vector2(-3,3));
            Assert.AreEqual(NicoWalk.Facing.Left,actor.Direction);
            actor.Step(new Vector2(-1,-4));
            Assert.AreEqual(NicoWalk.Facing.Up,actor.Direction);
            actor.ResetFacing();
            Assert.AreEqual(NicoWalk.Facing.Down,actor.Direction);
            Assert.IsFalse(actor.Moving);
        }

        [Test] public void SheetIsAvailableAndFramesStayInBounds()
        {
            Assert.IsNotNull(Resources.Load<Texture2D>("Crown/NicoWalk"));
            for (int i=0;i<4;i++)
                for (int j=0;j<3;j++)
                {
                    var r=NicoWalk.Source((NicoWalk.Facing)i,j);
                    Assert.GreaterOrEqual(r.xMin,0);
                    Assert.GreaterOrEqual(r.yMin,0);
                    Assert.LessOrEqual(r.xMax,1254);
                    Assert.LessOrEqual(r.yMax,1254);
                }
        }
    }
}
