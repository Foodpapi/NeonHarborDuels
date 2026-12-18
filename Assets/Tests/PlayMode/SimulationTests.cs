using NUnit.Framework;
using Newtonsoft.Json;
using NeonHarbor.Crown;

namespace NeonHarbor.Tests
{
    public class SimulationTests
    {
        [Test] public void SwitchingMachinesAndReplayingDoesNotSkipASeal()
        {
            var save=new SaveData();
            Assert.AreEqual(0,Simulation.Award(save,1));
            Assert.AreEqual(100,Simulation.Award(save,0));
            Assert.AreEqual(100,Simulation.Award(save,25));
            Assert.AreEqual(25,Simulation.Award(save,0));
            save=SaveData.FromJson(JsonConvert.SerializeObject(save));
            Assert.AreEqual(1,Simulation.Progress(save,0));
            Assert.AreEqual(1,Simulation.Progress(save,5));
            Assert.AreEqual(0,Simulation.Progress(save,1));
            Assert.AreEqual(225,save.simPoints);
            Assert.AreEqual(500,save.money);
            Assert.IsFalse(Simulation.Ready(save));
        }

        [Test] public void LastVictoryUnlocksSorn()
        {
            var save=new SaveData();
            for(int i=0;i<30;i++)
            {
                Assert.IsFalse(Simulation.Ready(save));
                Assert.AreEqual(i%5==4?250:100,Simulation.Award(save,i));
            }
            Assert.IsTrue(Simulation.Ready(save));
            Assert.AreEqual(3900,save.simPoints);
            Assert.AreEqual(0,Simulation.Award(save,30));
        }
    }
}
