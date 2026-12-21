using System;
using System.IO;
using NeonHarbor.DebugTools;
using NeonHarbor.Sacred;
using NUnit.Framework;
using UnityEngine;

namespace NeonHarbor.Tests
{
    public class BinderTests
    {
        [Test]
        public void ImportedIdCannotOverwriteOriginal()
        {
            var original = new LocalLibrary.Entry { number=2, card=new CardDef { id=2 } };
            var viewOnly = new LocalLibrary.Entry { number=2 };
            var playable = new LocalLibrary.Entry { number=2, card=new CardDef { id=1000000002 } };
            Assert.AreNotEqual(original.InventoryId,viewOnly.InventoryId);
            Assert.AreEqual(playable.InventoryId,viewOnly.InventoryId);
            var s=new SaveData();
            s.AddCard((uint)viewOnly.InventoryId,3);
            var reloaded=SaveData.FromJson(Newtonsoft.Json.JsonConvert.SerializeObject(s));
            Assert.AreEqual(0,original.Saved(reloaded));
            Assert.AreEqual(3,viewOnly.Saved(reloaded));
            Assert.AreEqual(3,playable.Saved(reloaded));
        }

        [Test]
        public void GrantsAreGatedPersistAndRollBackOnFailure()
        {
            if(DeckDebugAccess.Enabled) Assert.Ignore("Run in an empty PlayMode test scene.");
            const int id=1999999998;
            var save=SaveData.Current;
            var original=SaveData.PathOverride;
            var path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N")+".json");
            bool existed=save.collection.TryGetValue(id,out int previous);
            var host=new GameObject("Temporary debug gate");
            try
            {
                SaveData.PathOverride=path;
                save.collection.Remove(id);
                Assert.IsNotNull(DeckDebugAccess.Grant(id,1));
                Assert.IsFalse(File.Exists(path));
                var gate=host.AddComponent<DeckDebugMode>();
                Assert.IsNull(DeckDebugAccess.Grant(id,1));
                Assert.IsNull(DeckDebugAccess.Grant(id,3));
                Assert.AreEqual(4,SaveData.FromJson(File.ReadAllText(path)).collection[id]);
                SaveData.PathOverride=Path.Combine(path,"unwritable.json");
                Assert.IsNotNull(DeckDebugAccess.Grant(id,1));
                Assert.AreEqual(4,save.collection[id]);
                gate.enabled=false;
                Assert.IsFalse(DeckDebugAccess.Enabled);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                SaveData.PathOverride=original;
                if(existed)save.collection[id]=previous;else save.collection.Remove(id);
                foreach(var suffix in new[]{"",".tmp",".bak"}) File.Delete(path+suffix);
            }
        }
    }
}
