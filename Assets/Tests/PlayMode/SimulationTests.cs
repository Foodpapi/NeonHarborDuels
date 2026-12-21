using NUnit.Framework;
using Newtonsoft.Json;
using NeonHarbor.Crown;

namespace NeonHarbor.Tests
{
    public class SimulationTests
    {
        [Test] public void InvitationAndParkSurviveReload()
        {
            var save = new SaveData { invitationLine = 4, parkX = 320, parkY = 233,
                machineMap = "yugi_shop", machineX = 7, machineY = 9 };
            save.SetFlag("yugi.grandpa");
            save = SaveData.FromJson(JsonConvert.SerializeObject(save));
            Assert.AreEqual(4, save.invitationLine);
            Assert.AreEqual(320, save.parkX);
            Assert.AreEqual(233, save.parkY);
            Assert.AreEqual("yugi_shop", save.machineMap);
            Assert.AreEqual(7, save.machineX);
            Assert.AreEqual(9, save.machineY);
            Assert.IsTrue(Simulation.Migrate(save));
            Assert.AreEqual(1, Simulation.Progress(save, 0));
            Assert.IsFalse(Simulation.Migrate(save));
            Assert.AreEqual(0, save.simPoints);
        }

        [Test] public void SwitchingMachinesAndReplayingDoesNotSkipASeal()
        {
            var save = new SaveData();
            Assert.AreEqual(0, Simulation.Award(save, 0, 1));
            Assert.AreEqual(100, Simulation.Award(save, 0, 0));
            Assert.AreEqual(100, Simulation.Award(save, 5, 0));
            Assert.AreEqual(25, Simulation.Award(save, 0, 0));
            save = SaveData.FromJson(JsonConvert.SerializeObject(save));
            Assert.AreEqual(1, Simulation.Progress(save, 0));
            Assert.AreEqual(1, Simulation.Progress(save, 5));
            Assert.AreEqual(0, Simulation.Progress(save, 1));
            Assert.AreEqual(225, save.simPoints);
            Assert.AreEqual(500, save.money);
            Assert.IsFalse(Simulation.Ready(save));
        }

        [Test] public void LastVictoryUnlocksSorn()
        {
            var save = new SaveData();
            for (int m = 0; m < Simulation.Machines; m++)
                for (int n = 0; n < Simulation.Length(m); n++)
                {
                    Assert.IsFalse(Simulation.Ready(save));
                    Assert.AreEqual(n == Simulation.Length(m) - 1 ? 250 : 100, Simulation.Award(save, m, n));
                }
            Assert.IsTrue(Simulation.Ready(save));
            Assert.AreEqual(122700, save.simPoints);
            Assert.AreEqual(0, Simulation.Award(save, Simulation.Machines, 0));
            Assert.AreEqual(0, Simulation.Award(save, 0, Simulation.Length(0)));
        }

        [Test] public void SixMachineSavesMigrateWithoutLosingClears()
        {
            var save = new SaveData();
            for (int i = 0; i < 30; i++) save.SetFlag("crown.sim." + i);
            Assert.IsTrue(Simulation.Migrate(save));
            Assert.AreEqual(6, Simulation.Clears(save));
            Assert.IsFalse(Simulation.Ready(save));
            Assert.AreEqual(Simulation.Length(0), Simulation.Progress(save, 0));
            Assert.AreEqual(Simulation.Length(5), Simulation.Progress(save, 5));
            Assert.AreEqual(0, Simulation.Progress(save, 6));
            for (int i = 0; i < 30; i++) Assert.IsFalse(save.HasFlag("crown.sim." + i));
            Assert.IsFalse(Simulation.Migrate(save));
        }

        [Test] public void PartialSixMachineSaveMigratesOnlyClearedEpisodes()
        {
            var save = new SaveData();
            for (int i = 0; i < 3; i++) save.SetFlag("crown.sim." + i);
            Assert.IsTrue(Simulation.Migrate(save));
            Assert.AreEqual(3, Simulation.Progress(save, 0));
            Assert.AreEqual(0, Simulation.Progress(save, 1));
            Assert.AreEqual(0, Simulation.Clears(save));
        }
    }
}
