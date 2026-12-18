using System.IO;
using NUnit.Framework;
using Newtonsoft.Json;
using UnityEngine;
using NeonHarbor;

namespace NeonHarbor.Tests
{
    /// <summary>
    /// R-06: the save model mixes a Dictionary&lt;uint,int&gt; collection with a HashSet&lt;string&gt; of
    /// flags and a List&lt;uint&gt; deck. This pins the JSON round-trip of every field.
    /// </summary>
    public class SaveSerializationTests
    {
        [Test]
        public void SaveRoundTripsCollectionsFlagsAndPosition()
        {
            var save = new SaveData
            {
                money = 1234,
                mapId = "market",
                posX = 7,
                posY = 9,
            };
            save.collection[15] = 2;
            save.collection[24] = 1;
            save.deck.Add(15);
            save.deck.Add(16);
            save.flags.Add("beat_ines");
            save.flags.Add("public_log");

            string json = JsonConvert.SerializeObject(save);
            var back = JsonConvert.DeserializeObject<SaveData>(json);

            Assert.IsNotNull(back);
            Assert.AreEqual(1234, back.money);
            Assert.AreEqual(2, back.collection[15u], "collection entry 15");
            Assert.AreEqual(1, back.collection[24u], "collection entry 24");
            CollectionAssert.AreEqual(new[] { 15u, 16u }, back.deck, "deck");
            CollectionAssert.AreEquivalent(new[] { "beat_ines", "public_log" }, back.flags, "flags");
            Assert.AreEqual("market", back.mapId);
            Assert.AreEqual(7, back.posX);
            Assert.AreEqual(9, back.posY);
        }

        [Test]
        public void TheExistingSaveFileParsesAndRoundTrips()
        {
            string path = Path.Combine(Application.persistentDataPath, "save.json");
            if (!File.Exists(path)) Assert.Ignore("No save file on this machine yet.");

            var save = JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(path));
            Assert.IsNotNull(save, "save.json did not parse");
            Assert.IsNotNull(save.collection);
            Assert.IsNotNull(save.flags);

            var again = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(save));
            Assert.AreEqual(save.money, again.money);
            CollectionAssert.AreEquivalent(save.flags, again.flags);
            CollectionAssert.AreEquivalent(save.collection, again.collection);
            CollectionAssert.AreEqual(save.deck, again.deck);
        }
    }
}
