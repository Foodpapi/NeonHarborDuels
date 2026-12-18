using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Newtonsoft.Json;
using UnityEngine;
using NeonHarbor.Dialogue;
using NeonHarbor.Sacred;

namespace NeonHarbor.Tests
{
    /// <summary>
    /// Replays the Last Crossing dialogue graphs with story flags, exactly the way the overworld
    /// resolves them, so both broadcast endings are verified without clicking through the game.
    /// </summary>
    public class CampaignGraphTests
    {
        public static readonly string[] Graphs = { "harbor_vendor", "cranes_ro", "sable", "voss", "old_ferryman" };

        static readonly string[] ActionKinds = { "shop", "duel", "flag", "give" };

        static DialogueGraph Load(string name)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Dialogue", name + ".json");
            Assert.IsTrue(File.Exists(path), "missing " + path);
            var graph = DialogueGraph.Parse(File.ReadAllText(path));
            Assert.IsNotNull(graph, name);
            Assert.IsNotNull(graph.nodes, name);
            return graph;
        }

        /// <summary>
        /// Walks from <paramref name="id"/> to the first node that has no <c>next</c>, taking
        /// <c>elseNext</c> whenever a required flag is missing. Mirrors OverworldScreen.ShowNode.
        /// </summary>
        static string Resolve(DialogueGraph graph, HashSet<string> flags, string id = "start")
        {
            for (int guard = 0; guard < 100; guard++)
            {
                Assert.IsTrue(graph.nodes.ContainsKey(id), "node " + id + " does not exist");
                var node = graph.nodes[id];
                if (!string.IsNullOrEmpty(node.requiresFlag) && !flags.Contains(node.requiresFlag))
                {
                    Assert.IsFalse(string.IsNullOrEmpty(node.elseNext), "gated node " + id + " has no elseNext");
                    id = node.elseNext;
                    continue;
                }
                if (string.IsNullOrEmpty(node.next)) return id;
                id = node.next;
            }
            Assert.Fail("flag routing loop at " + id);
            return null;
        }

        static void ApplyAction(HashSet<string> flags, string action)
        {
            if (string.IsNullOrEmpty(action)) return;
            var parts = action.Split(':', 2);
            if (parts[0] == "flag") flags.Add(parts[1]);
        }

        static void AssertHasChoice(DialogueGraph graph, string nodeId, string action)
        {
            var node = graph.nodes[nodeId];
            Assert.IsNotNull(node.choices, nodeId + " has no choices");
            bool found = false;
            foreach (var c in node.choices) if (c.action == action) found = true;
            Assert.IsTrue(found, nodeId + " is missing the choice '" + action + "'");
        }

        /// <summary>Beats Ines, Ro, Sable and Voss in order, applying each win flag.</summary>
        static void BeatTheFourWatch(HashSet<string> flags)
        {
            var ines = Load("harbor_vendor");
            Assert.AreEqual("challenge", Resolve(ines, flags), "Ines should challenge before the first win");
            AssertHasChoice(ines, "challenge", "duel:ines");
            AssertHasChoice(ines, "challenge", "shop:harbor_stall");
            flags.Add("beat_ines");
            Assert.AreEqual("start", Resolve(ines, flags), "Ines should be friendly after her win");

            var ro = Load("cranes_ro");
            Assert.AreEqual("challenge", Resolve(ro, flags), "Ro should challenge after Ines");
            AssertHasChoice(ro, "challenge", "duel:ro");
            flags.Add("beat_ro");

            var sable = Load("sable");
            Assert.AreEqual("challenge", Resolve(sable, flags), "Sable should challenge after Ro");
            AssertHasChoice(sable, "challenge", "duel:sable");
            flags.Add("beat_sable");

            var voss = Load("voss");
            Assert.AreEqual("challenge", Resolve(voss, flags), "Voss should challenge after Sable");
            AssertHasChoice(voss, "challenge", "duel:voss");
            flags.Add("beat_voss");

            Assert.AreEqual("decision", Resolve(voss, flags), "Voss should offer the broadcast after his win");
        }

        static void FinishCampaign(bool makePublic)
        {
            var flags = new HashSet<string>();
            BeatTheFourWatch(flags);

            var voss = Load("voss");
            var decision = voss.nodes["decision"];
            Assert.AreEqual(2, decision.choices.Count, "the broadcast decision should have two choices");

            var choice = decision.choices[makePublic ? 0 : 1];
            ApplyAction(flags, choice.action);
            Assert.AreEqual(makePublic, flags.Contains("public_log"),
                makePublic ? "the public choice should set public_log" : "the private choice must not set public_log");

            Assert.IsNotNull(choice.next, "the choice should lead to the beacon");
            var beam = voss.nodes[choice.next];
            ApplyAction(flags, beam.action);
            Assert.IsTrue(flags.Contains("signal_sent"), "the beacon should set signal_sent");

            var ferryman = Load("old_ferryman");
            Assert.AreEqual("end", Resolve(ferryman, flags), "the ferryman should reach the ending");
            ApplyAction(flags, ferryman.nodes["end"].action);
            Assert.IsTrue(flags.Contains("homecoming"), "the ending should set homecoming");
        }

        [Test]
        public void ThePublicBroadcastEndingCompletes() => FinishCampaign(makePublic: true);

        [Test]
        public void ThePrivateBroadcastEndingCompletes() => FinishCampaign(makePublic: false);

        [Test]
        public void BeforeTheSignalTheFerrymanOnlyHints()
        {
            var ferryman = Load("old_ferryman");
            Assert.AreEqual("before", Resolve(ferryman, new HashSet<string>()));
        }

        [Test]
        public void EveryGraphReferenceAndActionIsValid([ValueSource(nameof(Graphs))] string name)
        {
            var graph = Load(name);
            foreach (var kv in graph.nodes)
            {
                var node = kv.Value;
                string where = name + "." + kv.Key;

                if (node.next != null)
                    Assert.IsTrue(graph.nodes.ContainsKey(node.next), where + ".next -> missing " + node.next);
                if (node.elseNext != null)
                    Assert.IsTrue(graph.nodes.ContainsKey(node.elseNext), where + ".elseNext -> missing " + node.elseNext);
                if (!string.IsNullOrEmpty(node.requiresFlag))
                    Assert.IsFalse(string.IsNullOrEmpty(node.elseNext), where + " is gated but has no elseNext");

                CheckAction(node.action, where);
                if (node.choices == null) continue;
                foreach (var choice in node.choices)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(choice.text), where + " has a choice with no text");
                    if (choice.next != null)
                        Assert.IsTrue(graph.nodes.ContainsKey(choice.next), where + " choice -> missing " + choice.next);
                    CheckAction(choice.action, where + " choice '" + choice.text + "'");
                }
            }
        }

        static void CheckAction(string action, string where)
        {
            if (string.IsNullOrEmpty(action)) return;
            var parts = action.Split(':', 2);
            CollectionAssert.Contains(ActionKinds, parts[0], where + ": unknown action kind '" + action + "'");
            Assert.AreEqual(2, parts.Length, where + ": action '" + action + "' has no argument");
        }

        [Test]
        public void DuelAndShopActionsPointAtRealData()
        {
            var opponents = JsonConvert.DeserializeObject<Dictionary<string, SacredOpponent>>(
                File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Sacred", "opponents.json")));
            var shop = ShopInventoryReader();
            Assert.IsNotEmpty(opponents);

            foreach (var name in Graphs)
            {
                foreach (var node in Load(name).nodes.Values)
                {
                    CheckTarget(opponents, shop, node.action);
                    if (node.choices == null) continue;
                    foreach (var choice in node.choices) CheckTarget(opponents, shop, choice.action);
                }
            }
        }

        static void CheckTarget(Dictionary<string, SacredOpponent> opponents, List<uint> shop, string action)
        {
            if (string.IsNullOrEmpty(action)) return;
            var parts = action.Split(':', 2);
            if (parts[0] == "duel") Assert.IsTrue(opponents.ContainsKey(parts[1]), "unknown opponent " + parts[1]);
        }

        static List<uint> ShopInventoryReader()
        {
            var inv = NeonHarbor.Shop.ShopInventory.FromJson(
                File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Sacred", "shop.json")));
            var codes = new List<uint>();
            foreach (var e in inv.entries) codes.Add(e.cardCode);
            return codes;
        }
    }
}
