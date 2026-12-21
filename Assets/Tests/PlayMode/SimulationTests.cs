using NUnit.Framework;
using Newtonsoft.Json;
using NeonHarbor.Crown;

namespace NeonHarbor.Tests
{
    public class SimulationTests
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Test] public void PlaytestJumpCanRewindEveryMachineWithoutAwardingPoints()
        {
            var save=new SaveData {simPoints=73};
            save.SetFlag("outside.done.0");
            for(int m=1;m<=Simulation.Machines;m++)
            {
                int last=Simulation.Length(m-1);
                save.visits[m]=new SaveData.Visit {episode=3,scene=19};
                Assert.IsTrue(Simulation.SeekEpisode(save,m,last));
                Assert.AreEqual(last-1,Simulation.Progress(save,m-1));
                Assert.IsFalse(save.visits.ContainsKey(m));
                Assert.IsTrue(Simulation.SeekEpisode(save,m,2));
                Assert.AreEqual(1,Simulation.Progress(save,m-1));
                Assert.IsFalse(Simulation.SeekEpisode(save,m,0));
                Assert.IsFalse(Simulation.SeekEpisode(save,m,last+1));
                Assert.AreEqual(1,Simulation.Progress(save,m-1));
            }
            save.SetFlag("yugi.called");
            save.SetFlag("series.1.1");
            Assert.IsTrue(Simulation.SeekEpisode(save,1,1));
            Simulation.Migrate(save);
            Assert.AreEqual(0,Simulation.Progress(save,0));
            Assert.AreEqual(1,Simulation.Progress(save,1));
            Assert.AreEqual(73,save.simPoints);
            Assert.IsTrue(save.HasFlag("outside.done.0"));
            Assert.IsFalse(save.HasFlag("yugi.called"));
            Assert.AreEqual("yugi_classroom",save.machineMap);
        }
#endif

        [Test] public void PegasusAcceptsBothResultsButWithdrawalIsNotAResult()
        {
            Assert.IsTrue(Simulation.AdvancesStory(true,true));
            Assert.IsTrue(Simulation.AdvancesStory(false,true));
            Assert.IsFalse(Simulation.AdvancesStory(null,true));
            Assert.IsFalse(Simulation.AdvancesStory(false,false));
            Assert.IsTrue(Simulation.AdvancesStory(true,false));
        }

        [Test] public void MemoryUnlocksAreLocalAndSurviveReload()
        {
            var save = new SaveData();
            var tea = new MemoryMatch(1,"2|Tea|Joey Wheeler|academy|gia|class".Split('|'));
            var regional = new MemoryMatch(1,"2|Weevil Underwood|Rex Raptor|academy|mechanic|regional".Split('|'));
            var other = new MemoryMatch(2,"2|A|B|academy|king|class".Split('|'));
            Assert.IsFalse(tea.Available(save));
            tea.Reveal(save);
            Assert.IsTrue(tea.Available(save));
            Assert.IsFalse(regional.Available(save));
            tea.Record(save,false,false);
            tea.Record(save,true,true);
            Assert.IsFalse(tea.Reverse(save));
            tea.Record(save,false,true);
            save = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(save));
            Assert.IsTrue(tea.Reverse(save));
            Assert.IsFalse(other.Available(save));
            Assert.AreEqual(0,Simulation.Progress(save,0));
            Assert.AreEqual(0,save.simPoints);
            save.SetFlag(Simulation.Key(0,1));
            Assert.IsTrue(regional.Available(save));
            Assert.IsFalse(regional.Reverse(save));
            Assert.IsTrue(tea.Reverse(save));
        }

        [Test] public void OnlyLeadMatchupsBelongInTheStory()
        {
            int n = 0;
            foreach (var name in new[]{"Yugi and Joey","Jaden","Yusei","Yuma","Yuya","Playmaker","Yuga","Yudias"})
                Assert.IsTrue(MemoryMatch.IsLead(++n,name));
            Assert.IsTrue(MemoryMatch.IsLead(1,"Yami Yugi"));
            Assert.IsFalse(MemoryMatch.IsLead(1,"Yami Bakura"));
            Assert.Throws<System.ArgumentException>(() => new MemoryMatch(1,"144|Joey|Yugi|king|academy|bad".Split('|')));
        }

        [Test] public void PreviousCheckpointsRetainTheirDuelAndUpgradeOnce()
        {
            var visit = new SaveData.Visit { episode=2, scene=5 };
            visit.UpgradeSceneOrder(1,224);
            visit.UpgradeSceneOrder(1,224);
            Assert.AreEqual(4,visit.scene);
            var other = new SaveData.Visit { episode=1, scene=3 };
            other.UpgradeSceneOrder(2,180);
            Assert.AreEqual(2,other.scene);
            var last = new SaveData.Visit { episode=180, scene=3 };
            last.UpgradeSceneOrder(2,180);
            Assert.AreEqual(3,last.scene);
        }

        [Test] public void OutsideDuelsAreOrderedAndCannotBeSkippedOrFarmed()
        {
            var save = new SaveData();
            int stage = 0;
            foreach (int m in new[] { 3, 7, 1, 0, 6, 4, 5, 2 })
            {
                Assert.IsFalse(Simulation.OutsideDue(save));
                for (int n=0; n<Simulation.Length(m); n++) save.SetFlag(Simulation.Key(m,n));
                Assert.IsTrue(Simulation.OutsideDue(save));
                Assert.IsFalse(Simulation.ResolveOutside(save,stage,false));
                Assert.IsFalse(Simulation.ResolveOutside(save,stage+1,true));
                Assert.IsTrue(Simulation.ResolveOutside(save,stage,true));
                Assert.IsFalse(Simulation.ResolveOutside(save,stage,true));
                save = SaveData.FromJson(JsonConvert.SerializeObject(save));
                Assert.AreEqual(++stage,Simulation.OutsideStage(save));
            }
            Assert.IsFalse(save.HasFlag("park.sorn"));
            Assert.IsFalse(Simulation.ResolveOutside(save,10,true));
            for (int n=8;n<=10;n++) Assert.IsTrue(Simulation.ResolveOutside(save,n,true));
            Assert.IsTrue(save.HasFlag("park.sorn"));
            Assert.IsTrue(Simulation.ResolveOutside(save,11,true));
            Assert.IsFalse(Simulation.OutsideDue(save));
        }

        [Test] public void ScriptProgressAndVisitsSurviveMigration()
        {
            var save = new SaveData();
            save.SetFlag("series.2.1");
            save.visits[3] = new SaveData.Visit { map="world3_1", episode=3, scene=2, x=7, y=8 };
            save = SaveData.FromJson(JsonConvert.SerializeObject(save));
            Assert.AreEqual(2,save.visits[3].scene);
            Assert.IsTrue(Simulation.Migrate(save));
            Assert.AreEqual(1,Simulation.Progress(save,1));
            Assert.IsFalse(Simulation.Migrate(save));
        }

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
