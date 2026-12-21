using NUnit.Framework;
using UnityEngine;
using NeonHarbor.Series;

namespace NeonHarbor.Tests
{
    /// <summary>Guards the RPG Maker export/import path and the machine-1 RPG.</summary>
    public class YugiWorldTests
    {
        [Test] public void LinerUsesBoardingRampAndSeparateRescueWater()
        {
            foreach(string sheet in new[]{"LinerPier","LinerDeck","LinerSea","LinerCabin"})
                Assert.IsNotNull(Resources.Load<Texture2D>("Series/Art/"+sheet),sheet);
            var pier=RpgMap.Load("yugi_take_3_42");
            Assert.AreEqual("LinerPier",pier.tileset);
            Assert.IsFalse(pier.Walkable(17,8));
            Assert.IsTrue(pier.Walkable(28,6));
            Assert.IsTrue(pier.Walkable(30,8));
            Assert.AreEqual("LinerDeck",RpgMap.Load("yugi_take_3_70").tileset);
            Assert.IsFalse(RpgMap.Load("yugi_take_3_70").Walkable(26,5));
            Assert.AreEqual("LinerSea",RpgMap.Load("yugi_take_3_75").tileset);
            Assert.AreEqual("LinerCabin",RpgMap.Load("yugi_take_3_81").tileset);
            Assert.AreEqual("LinerDeck",RpgMap.Load("yugi_take_4_0").tileset);
        }

        [Test] public void ImportedScenesHaveReachableObjectivesAndMatchingScripts()
        {
            var tracks=Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<int,EpisodeTrack>>(
                Resources.Load<TextAsset>("Series/Blocking").text);
            Assert.IsTrue(System.Array.Exists(tracks[3].stages,s=>s.flash && s.place=="pool"));
            foreach(var pair in tracks)
            {
                var src=Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Series/Scripts/1_"+pair.Key).text);
                Assert.AreEqual(((Newtonsoft.Json.Linq.JArray)src["scenes"]).Count,pair.Value.count);
                foreach(var stage in pair.Value.stages)
                {
                    var m=stage.Build(pair.Key);
                    var reachable=new System.Collections.Generic.HashSet<int>();
                    var queue=new System.Collections.Generic.Queue<int>();
                    queue.Enqueue(m.startY*m.width+m.startX);
                    while(queue.Count>0)
                    {
                        int pos=queue.Dequeue();
                        if(!m.Walkable(pos%m.width,pos/m.width) ||
                            System.Array.Exists(m.npcs,a=>a.y*m.width+a.x==pos) || !reachable.Add(pos)) continue;
                        queue.Enqueue(pos-1); queue.Enqueue(pos+1);
                        queue.Enqueue(pos-m.width); queue.Enqueue(pos+m.width);
                    }
                    foreach(var actor in m.npcs)
                    {
                        int pos=actor.y*m.width+actor.x;
                        Assert.IsTrue(m.Walkable(actor.x,actor.y) && (reachable.Contains(pos-1) ||
                            reachable.Contains(pos+1) || reachable.Contains(pos-m.width) ||
                            reachable.Contains(pos+m.width)),m.id+" "+actor.name);
                    }
                    foreach(var target in stage.tasks.Values)
                        Assert.IsTrue(System.Array.Exists(m.npcs,a=>a.name==target),m.id+" "+target);
                }
            }
        }

        [Test] public void EpisodeTwoHasTwoMemoriesAndOneOutcomeIndependentStoryDuel()
        {
            var script = Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Series/Scripts/1_2").text);
            var events = new System.Collections.Generic.List<string>();
            foreach (var scene in script["scenes"])
            {
                if ((string)scene["type"] == "memory") events.Add((string)scene["memoryId"]);
                if ((string)scene["type"] == "duel")
                {
                    Assert.IsTrue((bool)scene["advanceOnLoss"]);
                    events.Add((string)scene["opponent"]);
                }
                if ((string)scene["text"] == "Nooo, Grandpa!") events.Add("aftermath");
            }
            CollectionAssert.AreEqual(new[]{"class","regional","Maximillion Pegasus","aftermath"},events);
            Assert.IsTrue(HasNpc(RpgMap.Load("yugi_room"),"joey"));
        }

        [Test] public void RpgMakerMapsExportIntoUnity()
        {
            var classroom = RpgMap.Load("yugi_classroom");
            var street = RpgMap.Load("yugi_street");
            var shop = RpgMap.Load("yugi_shop");
            Assert.IsNotNull(classroom);
            Assert.IsNotNull(street);
            Assert.IsNotNull(shop);
            Assert.AreEqual(20, classroom.width);
            Assert.AreEqual(15, classroom.height);
            Assert.AreEqual("DuelWorld_A2", classroom.tileset);
            Assert.IsTrue(HasNpc(classroom, "joey"));
            Assert.IsTrue(HasNpc(classroom, "kaiba"));
            Assert.IsTrue(HasNpc(classroom, "tea"));
            Assert.IsTrue(HasNpc(shop, "grandpa"));
            Assert.AreEqual("yugi_street", classroom.ExitAt(19, 7).target);
            Assert.AreEqual("yugi_shop", street.ExitAt(19, 7).target);
            Assert.AreEqual("yugi_street", shop.ExitAt(0, 7).target);
        }

        [Test] public void RpgMakerTilesAndSpritesRender()
        {
            var sheet = RpgArt.Tileset();
            Assert.IsNotNull(sheet);
            Assert.AreEqual(768, sheet.width);
            Assert.AreEqual(384, sheet.height);

            var yugi = RpgArt.Character("Yugi");
            Assert.IsNotNull(yugi);
            Assert.AreEqual(192, yugi.width);
            Assert.AreEqual(192, yugi.height);
            foreach (string actor in new[] { "Yugi", "Joey", "Kaiba", "Tea" })
                for (int facing = 0; facing < 4; facing++)
                {
                    var frame = RpgArt.Character(actor, facing);
                    Assert.AreEqual(0f, frame.GetPixel(0, 0).a);
                    Assert.Greater(frame.GetPixel(96, 96).a, 0f);
                    Assert.AreSame(frame, RpgArt.Character(actor, facing));
                }

            var map = RpgMap.Load("yugi_classroom");
            var rendered = RpgArt.Render(map);
            Assert.IsNotNull(rendered);
            Assert.AreEqual(20 * 48, rendered.width);
            Assert.AreEqual(15 * 48, rendered.height);
        }

        [Test] public void YugiStartsOnWalkableTileAndWallsBlock()
        {
            var map = RpgMap.Load("yugi_classroom");
            Assert.IsTrue(map.Walkable(map.startX, map.startY));
            Assert.IsFalse(map.Walkable(0, 0));
            Assert.IsFalse(map.Walkable(3, 4));   // a desk tile
        }

        [Test] public void EveryEpisodeHasAnRpgScript()
        {
            var index = Resources.Load<TextAsset>("Series/Scripts/index");
            Assert.IsNotNull(index);
            int count = (int)Newtonsoft.Json.Linq.JObject.Parse(index.text)["count"];
            Assert.AreEqual(1215, count);

            var first = Resources.Load<TextAsset>("Series/Scripts/1_1");
            Assert.IsNotNull(first);
            var script = Newtonsoft.Json.Linq.JObject.Parse(first.text);
            Assert.AreEqual("Yugi Muto", (string)script["protagonist"]);
            Assert.AreEqual("The Heart of the Cards", (string)script["title"]);
            var scenes = (Newtonsoft.Json.Linq.JArray)script["scenes"];
            Assert.GreaterOrEqual(scenes.Count, 5);
            Assert.AreEqual("duel", (string)scenes[2]["type"]);
            bool walk = false;
            foreach (var scene in scenes) walk |= (string)scene["type"] == "walk";
            Assert.IsTrue(walk, "episode 1 must walk to a character");
        }

        [Test] public void RebeccaDebutsInEpisode41AndTheGiftIsExplainedIn42()
        {
            var first = Resources.Load<TextAsset>("Series/Scripts/1_1").text;
            var scenes = (Newtonsoft.Json.Linq.JArray)Newtonsoft.Json.Linq.JObject.Parse(first)["scenes"];
            var opponents = new System.Collections.Generic.List<string>();
            foreach (var scene in scenes)
                if ((string)scene["type"] == "duel") opponents.Add((string)scene["opponent"]);
            CollectionAssert.AreEqual(new[] {"Joey Wheeler","Seto Kaiba"},opponents);
            Assert.AreEqual("hospital",(string)scenes[scenes.Count-1]["beat"]);
            StringAssert.Contains("Blue-Eyes White Dragon",first);
            StringAssert.DoesNotContain("Hawkins",first);
            StringAssert.DoesNotContain("Egypt",first);
            const string early = @"(?i)\b(Rebecc?a|Hawkins)\b";
            for (int n=1; n<41; n++)
                StringAssert.DoesNotMatch(early, Resources.Load<TextAsset>("Series/Scripts/1_"+n).text);
            foreach (var name in new[] {"Matches","Interludes"})
                foreach (var line in Resources.Load<TextAsset>("Series/"+name).text.Split('\n'))
                    if (int.TryParse(line.Split('|')[0],out int n) && n < 41)
                        StringAssert.DoesNotMatch(early,line);
            foreach (var map in Resources.LoadAll<TextAsset>("Series/Maps"))
                if (map.name.StartsWith("yugi_")) StringAssert.DoesNotMatch(early,map.text);
            StringAssert.Contains("Rebecca Hawkins",Resources.Load<TextAsset>("Series/Scripts/1_41").text);
            StringAssert.Contains("I gave Solomon that Blue-Eyes in Egypt",Resources.Load<TextAsset>("Series/Scripts/1_42").text);
            Assert.IsNotNull(Resources.Load<Texture2D>("Series/Art/ShopDragon"));
        }

        [Test] public void GxWorldIsBuiltFromItsScript()
        {
            var campus = RpgMap.Load("gx_campus");
            Assert.IsNotNull(campus);
            Assert.IsTrue(HasNpc(campus, "alexis"));
            Assert.IsTrue(HasNpc(campus, "chazz"));
            Assert.AreEqual("gx_arena", campus.ExitAt(19, 7).target);
            Assert.IsNotNull(RpgArt.Character("Jaden"));

            var script = Resources.Load<TextAsset>("Series/Scripts/2_1");
            Assert.IsNotNull(script);
            var body = script.text;
            StringAssert.Contains("Jaden Yuki", body);
            StringAssert.Contains("The Next King of Games", body);
            StringAssert.Contains("Walk to Chazz Princeton", body);
        }

        [Test] public void EveryMachineHasOpenExits()
        {
            var ids = Newtonsoft.Json.JsonConvert.DeserializeObject<string[]>(
                Resources.Load<TextAsset>("Series/Maps/index").text);
            Assert.AreEqual(27,ids.Length);
            foreach (var id in ids)
            {
                var map = RpgMap.Load(id);
                foreach (var gate in map.exits)
                {
                    Assert.IsTrue(map.Walkable(gate.x,gate.y),id);
                    Assert.IsTrue(RpgMap.Load(gate.target).Walkable(gate.spawnX,gate.spawnY),gate.target);
                }
            }
        }

        [Test] public void MachineStoryHasNoOutsideOverlays()
        {
            Assert.IsNull(Resources.Load<TextAsset>("Series/Echoes"));
            Assert.IsNull(Resources.Load<TextAsset>("Series/Traces"));
            var shop = RpgMap.Load("yugi_shop");
            Assert.IsTrue(System.Array.Exists(shop.npcs,n => n.id == "grandpa" && n.name == "Solomon Moto"));
            Assert.IsNotNull(RpgArt.Character("Grandpa"));
            foreach (var asset in Resources.LoadAll<TextAsset>("Series"))
                StringAssert.DoesNotMatch(@"\b(Nico|Bellandi|Sorn|Ferryman|Sugoroku|Mutou|Gia)\b",asset.text);
        }

        [Test] public void EveryBroadcastEpisodeHasContent()
        {
            var covered = new System.Collections.Generic.HashSet<int>();
            int last = 0;
            foreach (var row in Resources.Load<TextAsset>("Series/Matches").text.Split('\n'))
            {
                if (row.Trim().Length == 0 || row.StartsWith("#")) continue;
                var parts = row.Split('|');
                Assert.AreEqual(NeonHarbor.Crown.MemoryMatch.IsLead(1,parts[1]) ? 5 : 6,parts.Length);
                if (parts.Length == 6) new NeonHarbor.Crown.MemoryMatch(1,parts);
                int n = int.Parse(parts[0]);
                Assert.GreaterOrEqual(n,last);
                last = n;
                covered.Add(n);
            }
            foreach (var row in Resources.Load<TextAsset>("Series/Interludes").text.Split('\n'))
                if (row.Trim().Length > 0) covered.Add(int.Parse(row.Split('|')[0]));
            for (int n=1; n<=224; n++) Assert.IsTrue(covered.Contains(n),n.ToString());
        }

        static bool HasNpc(RpgMap map, string id)
        {
            if (map.npcs == null) return false;
            foreach (var npc in map.npcs) if (npc.id == id) return true;
            return false;
        }
    }
}
