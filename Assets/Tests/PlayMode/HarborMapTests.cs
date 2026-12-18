using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using NeonHarbor.Overworld;

namespace NeonHarbor.Tests
{
    /// <summary>
    /// Checks the four ASCII districts against the rules the overworld relies on:
    /// a full grid, a walkable start, and every NPC and exit reachable on foot.
    /// </summary>
    public class HarborMapTests
    {
        public static readonly string[] Districts = { "ferry_landing", "cranes_row", "market", "beacon" };

        static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        };

        [Test]
        public void EveryDistrictIsA40By24Grid([ValueSource(nameof(Districts))] string id)
        {
            var map = HarborMap.Get(id);
            Assert.AreEqual(id, map.id);
            Assert.AreEqual(40, map.width, id);
            Assert.AreEqual(24, map.height, id);
        }

        [Test]
        public void TheStartTileIsWalkable([ValueSource(nameof(Districts))] string id)
        {
            var map = HarborMap.Get(id);
            Assert.IsTrue(map.Walkable(map.startX, map.startY),
                $"{id}: start {map.startX},{map.startY} is not walkable");
        }

        [Test]
        public void EveryNpcCanBeReachedAndHasDialogue([ValueSource(nameof(Districts))] string id)
        {
            var map = HarborMap.Get(id);
            var reachable = Flood(map);

            foreach (var npc in map.npcs)
            {
                Assert.IsTrue(map.Walkable(npc.x, npc.y), $"{id}: NPC {npc.id} stands on an unwalkable tile");

                bool adjacent = false;
                foreach (var d in Directions)
                    if (reachable.Contains(new Vector2Int(npc.x, npc.y) + d)) adjacent = true;
                Assert.IsTrue(adjacent, $"{id}: NPC {npc.id} at {npc.x},{npc.y} cannot be reached on foot");

                Assert.IsFalse(string.IsNullOrEmpty(npc.dialogue), $"{id}: NPC {npc.id} has no dialogue file");
                string path = Path.Combine(Application.streamingAssetsPath, "Dialogue", npc.dialogue + ".json");
                Assert.IsTrue(File.Exists(path), $"{id}: missing dialogue file {npc.dialogue}.json for {npc.id}");
            }
        }

        [Test]
        public void EveryExitIsReachable([ValueSource(nameof(Districts))] string id)
        {
            var map = HarborMap.Get(id);
            var reachable = Flood(map);
            foreach (var exit in map.exits)
                Assert.IsTrue(reachable.Contains(new Vector2Int(exit.x, exit.y)),
                    $"{id}: exit {exit.x},{exit.y} -> {exit.targetMap} is unreachable");
        }

        [Test]
        public void EveryExitPointsAtAWalkableSpawn()
        {
            foreach (var id in Districts)
            {
                foreach (var exit in HarborMap.Get(id).exits)
                {
                    Assert.IsTrue(HarborMap.TryGet(exit.targetMap, out _),
                        $"{id}: exit points at unknown map {exit.targetMap}");
                    var target = HarborMap.Get(exit.targetMap);
                    Assert.IsTrue(target.Walkable(exit.spawnX, exit.spawnY),
                        $"{id} -> {exit.targetMap}: spawn {exit.spawnX},{exit.spawnY} is not walkable");
                }
            }
        }

        /// <summary>Breadth-first flood over walkable tiles, treating NPCs as solid like the game does.</summary>
        static HashSet<Vector2Int> Flood(HarborMap map)
        {
            var blocked = new HashSet<Vector2Int>();
            foreach (var n in map.npcs) blocked.Add(new Vector2Int(n.x, n.y));

            var seen = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            var start = new Vector2Int(map.startX, map.startY);
            seen.Add(start);
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in Directions)
                {
                    var q = p + d;
                    if (seen.Contains(q) || blocked.Contains(q)) continue;
                    if (!map.Walkable(q.x, q.y)) continue;
                    seen.Add(q);
                    queue.Enqueue(q);
                }
            }
            return seen;
        }
    }
}
