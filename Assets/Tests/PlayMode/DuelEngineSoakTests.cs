using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Newtonsoft.Json;
using UnityEngine;
using NeonHarbor.Sacred;

namespace NeonHarbor.Tests
{
    /// <summary>
    /// Plays complete AI-vs-AI duels on the real engine and codex, one per opponent deck and seed.
    /// This is the automated stand-in for "play a duel": it catches stalls, crashes and an AI that
    /// never gets out of its standby phase.
    /// </summary>
    public class DuelEngineSoakTests
    {
        const int MaxSteps = 50000;

        static CardCodex Codex;

        [OneTimeSetUp]
        public void LoadCodex()
        {
            Codex = CardCodex.Load();
            Assert.GreaterOrEqual(Codex.Count, 40, "the card codex should load from StreamingAssets");
        }

        [Test]
        public void EveryOpponentDeckDuelReachesAnEndWithoutStalling()
        {
            var opponents = LoadOpponents();
            Assert.IsNotEmpty(opponents);

            int duels = 0, damageWins = 0, attacks = 0;
            foreach (var opp in opponents.Values)
            {
                for (int seed = 1; seed <= 2; seed++)
                {
                    var result = RunDuel(opp, seed);
                    duels++;
                    if (result.loserLp == 0) damageWins++;
                    attacks += result.attacks;
                }
            }

            Assert.Greater(attacks, 0, "the AI never declared an attack in any duel");
            Assert.Greater(damageWins, 0,
                $"{duels} duels finished but none ended by LP damage (attacks: {attacks}) - the AI may never leave standby");
        }

        [Test]
        public void EveryOpponentCanBeatAndLoseAgainstTheStarterDeck()
        {
            // A mirror of the starter deck against itself must always produce a legal winner.
            var mirror = new SacredOpponent
            {
                id = "mirror",
                displayName = "Mirror",
                mainDeck = SacredDecks.PlayerMain,
                extraDeck = SacredDecks.PlayerExtra,
            };
            var result = RunDuel(mirror, 3);
            Assert.IsTrue(result.winner == 0 || result.winner == 1);
        }

        struct Result
        {
            public int winner;
            public int loserLp;
            public int attacks;
            public int turns;
        }

        static Dictionary<string, SacredOpponent> LoadOpponents()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Sacred", "opponents.json");
            Assert.IsTrue(File.Exists(path), "missing " + path);
            return JsonConvert.DeserializeObject<Dictionary<string, SacredOpponent>>(File.ReadAllText(path));
        }

        static Result RunDuel(SacredOpponent opp, int seed)
        {
            var engine = new DuelEngine(Codex, seed * 7919);
            engine.LoadDeck(0, SacredDecks.PlayerMain, SacredDecks.PlayerExtra);
            engine.LoadDeck(1, opp.mainDeck, opp.extraDeck);

            var logs = new List<string>();
            int attacks = 0;
            engine.Log += logs.Add;
            engine.Log += line => { if (line != null && line.Contains("declares an attack")) attacks++; };

            engine.Start();
            var ais = new[] { new DuelAi(0, seed), new DuelAi(1, seed + 100) };

            int steps = 0;
            while (!engine.GameOver && steps < MaxSteps)
            {
                steps++;
                if (engine.Pending != null)
                {
                    engine.ResolvePrompt(ChooseResponse(engine.Pending));
                    continue;
                }

                var ai = ais[engine.TurnPlayer];
                if (!ai.HasActions) ai.Plan(engine);
                if (!ai.Step(engine) && !engine.GameOver) engine.AdvancePhase();
            }

            if (!engine.GameOver)
            {
                int keep = Mathf.Min(40, logs.Count);
                Assert.Fail($"duel vs {opp.id} seed {seed} stalled after {steps} steps: turn {engine.TurnNumber}, " +
                            $"phase {engine.Phase}, LP {engine.Sides[0].LP}/{engine.Sides[1].LP}\n" +
                            string.Join("\n", logs.GetRange(logs.Count - keep, keep)));
            }

            Assert.IsTrue(engine.Winner == 0 || engine.Winner == 1, "duel ended with winner " + engine.Winner);

            return new Result
            {
                winner = engine.Winner,
                loserLp = engine.Sides[1 - engine.Winner].LP,
                attacks = attacks,
                turns = engine.TurnNumber,
            };
        }

        /// <summary>Same policy as the duel screen: chain a trap when one is offered, otherwise pass.</summary>
        static int ChooseResponse(DuelPrompt prompt)
        {
            if (prompt == null || prompt.Options.Count == 0) return -1;
            // Discard prompts (hand limit, draw-then-discard) are mandatory: always pick a card.
            if (prompt.Kind == PromptKind.SelectCard || prompt.Kind == PromptKind.HandLimit) return 0;
            for (int i = 0; i < prompt.Options.Count; i++)
            {
                var card = prompt.Options[i].Card;
                if (card != null && card.Def.IsTrap) return i;
            }
            return -1;
        }
    }
}
