using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using NeonHarbor.Duel;
using NeonHarbor.DebugTools;

namespace NeonHarbor.Tests
{
    /// <summary>
    /// End-to-end smoke test of the ocgcore bridge against the real WindBot.
    /// Skipped unless the local (never committed) native pieces are present:
    ///   Assets/Plugins/x86_64/ocgcore.dll
    ///   Assets/StreamingAssets/WindBot/  (WindBot.exe, cards.cdb, Decks/, ...)
    ///   Assets/StreamingAssets/CardScripts/
    /// </summary>
    public class OcgBridgeTests
    {
        const string BotDeck = "BE2025";        // executor name WindBot registers for its deck

        volatile int _winner = -2;
        volatile bool _promptSeen;
        volatile int _retries;
        volatile int _turn;
        Exception _error;

        [UnityTest, Timeout(150000)]
        public IEnumerator DuelAgainstWindBotReachesAnEnd() => RunSession(true,false);

        [UnityTest, Timeout(150000)]
        public IEnumerator HumanGoingSecondReachesAnEnd() => RunSession(false,false);

        [UnityTest, Timeout(150000)]
        public IEnumerator StopWhileWaitingForHuman() => RunSession(true,true);

        IEnumerator RunSession(bool humanFirst,bool stopOnPrompt)
        {
            string windbot = LocalDuelPaths.WindBotDir;
            string scripts = LocalDuelPaths.ScriptsDir;
            string cdb = LocalDuelPaths.CardsCdb;
            if (!File.Exists(Path.Combine(Application.dataPath, "Plugins/x86_64/ocgcore.dll")) || !File.Exists(cdb) ||
                !Directory.Exists(scripts) || !File.Exists(Path.Combine(windbot, "WindBot.exe")))
                Assert.Ignore("Local ocgcore/WindBot pieces are not installed (see CONTEXT_LOG section 4).");

            _winner = -2; _promptSeen = false; _retries = 0; _error = null; _turn = 0;
            // The human plays the same Starter Deck: Pegasus preset Nico uses.
            Assert.IsTrue(DeckListFile.TryLoadStarterDeckPegasus(out var mainArray, out var extraArray), "the Pegasus preset should load");
            var main = new List<uint>(mainArray); var extra = new List<uint>(extraArray);
            Assert.GreaterOrEqual(main.Count, 40, "player deck should be legal");

            var cards = new CdbCardSource(cdb);
            var session = new DuelSession(cards, new FolderScriptSource(scripts), (main.ToArray(), extra.ToArray()),humanFirst);
            session.Prompt += p =>
            {
                if (p[1] != (humanFirst ? 0 : 1))
                {
                    _error = new InvalidOperationException("Prompt routed to wrong seat");
                    return;
                }
                _promptSeen = true;
                if (stopOnPrompt) return;
                if (p[0] == 1) _retries++;
                session.Respond(Respond(p));
            };
            session.Message += m =>
            {
                if (m[0] == 1) _retries++;
                if (m[0] == 5) Debug.Log($"[OcgBridgeTests] WIN winner={m[1]} reason={(m.Length > 2 ? m[2] : 0)} turns={_turn}");
                if (m[0] == 40) _turn++;
            };
            session.Finished += w => _winner = w;
            session.Failed += e => _error = e;

            try
            {
                session.Start("Harbor Bot", BotDeck);
                float deadline = Time.realtimeSinceStartup + 120f;
                while (_winner == -2 && _error == null && !(stopOnPrompt && _promptSeen) &&
                    Time.realtimeSinceStartup < deadline) yield return null;
            }
            finally
            {
                session.Dispose();
                cards.Dispose();
            }

            Assert.IsNull(_error, "duel failed: " + _error);
            if (stopOnPrompt)
            {
                Assert.IsTrue(_promptSeen);
                Assert.DoesNotThrow(()=>session.Respond(Prompt.Cancel));
                yield break;
            }
            Assert.AreNotEqual(-2, _winner, "the duel did not finish (retries: " + _retries + ")");
            Assert.IsTrue(_promptSeen, "the human side never received a prompt");
            Assert.IsTrue(_winner == 0 || _winner == 1 || _winner == 2, "winner out of range: " + _winner);
            Debug.Log($"[OcgBridgeTests] duel finished. winner={_winner} retries={_retries}");
        }

        [Test]
        public void AllOpeningThrows()
        {
            int[,] expected={{-1,1,0},{0,-1,1},{1,0,-1}};
            for (int i=0;i<3;i++)
                for (int j=0;j<3;j++)
                    Assert.AreEqual(expected[i,j],OpeningThrow.Decide(i,j));
        }

        [Test]
        public void MenuDistinguishesCopiesAndSeats()
        {
            var card=new CardRef(100,1,2,0);
            Assert.True(DuelDebugView.SameSlot(card,card));
            Assert.False(DuelDebugView.SameSlot(card,new CardRef(100,1,2,1)));
            Assert.False(DuelDebugView.SameSlot(card,new CardRef(100,0,2,0)));
            Assert.False(DuelDebugView.SameSlot(card,new CardRef(100,1,4,0)));
        }

        [Test]
        public void ClosingBeforeBotJoinsDoesNotReportFailure()
        {
            Exception failure=null;
            var host=new YgoProLoopbackHost(null,null,null);
            host.Failed += error=>failure=error;
            host.Listen();
            host.RunAsync();
            host.Dispose();
            Assert.IsNull(failure);
            Assert.DoesNotThrow(()=>host.SubmitHumanResponse(Prompt.Cancel));
        }

        [Test]
        public void StarterDeckPegasusPresetIsComplete()
        {
            string cdb = LocalDuelPaths.CardsCdb;
            if (!File.Exists(cdb)) Assert.Ignore("local cards.cdb is not installed");
            Assert.IsTrue(DeckListFile.TryLoadStarterDeckPegasus(out var main, out var extra), "the preset deck should load");
            Assert.GreaterOrEqual(main.Length, 40, "the starter deck must be a legal main deck size");
            Assert.LessOrEqual(main.Length, 60);
            using (var cards = new CdbCardSource(cdb))
                foreach (var code in main)
                    Assert.IsTrue(cards.TryGet(code, out _, out _), "cards.cdb should know " + code);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ToonWorldActivatesOnTurnOne(bool setFirst)
        {
            const uint toon = 15259703, vanilla = 89631139;
            string scripts = LocalDuelPaths.ScriptsDir;
            if (!File.Exists(Path.Combine(Application.dataPath,"Plugins/x86_64/ocgcore.dll")) ||
                !File.Exists(LocalDuelPaths.CardsCdb) || !Directory.Exists(scripts))
                Assert.Ignore("Requires the local ocgcore, cards.cdb and CardScripts installation.");

            var source = new FolderScriptSource(scripts);
            Assert.IsNotNull(source.Load("c15259703.lua"),"Missing Toon World script in CardScripts/official.");
            using var cards = new CdbCardSource(LocalDuelPaths.CardsCdb);
            using var duel = new OcgDuel(cards,source);
            var state = new DuelState();
            duel.Create(OcgDuel.DuelModeMr5,seed:23UL);
            // Deliberately fixed five-card hands. No bot, shuffle or unrelated quick effects.
            duel.AddCard(0,toon,OcgDuel.LocDeck);
            for (int i=0;i<4;i++) duel.AddCard(0,vanilla,OcgDuel.LocDeck);
            for (int i=0;i<5;i++) duel.AddCard(1,vanilla,OcgDuel.LocDeck);
            duel.Start();
            bool set=false, activated=false;
            for (int step=0;step<32;step++)
            {
                var messages=new List<byte[]>();
                duel.Process(messages);
                byte[] reply=null;
                foreach (var m in messages)
                {
                    Assert.AreNotEqual(1,m[0],"ocgcore requested a retry");
                    state.Apply(m);
                    if (m[0]==Msg.SelectIdleCmd)
                    {
                        var options=IdleCommand.Parse(m,out var player);
                        Assert.AreEqual(0,player);
                        Assert.AreEqual(1,state.TurnCount);
                        if (activated)
                        {
                            Assert.AreEqual(7000,state.LifePoints[0],"Pay the activation cost exactly once");
                            for (int z=0;z<5;z++)
                            {
                                var card=state.Spell(0,z);
                                if (card.Code==toon && !card.FaceDown) return;
                            }
                            Assert.Fail("Toon World should remain face-up.");
                        }
                        uint location=set ? OcgDuel.LocSzone : OcgDuel.LocHand;
                        int activate=options.FindIndex(o=>o.Kind==IdleKind.Activate &&
                            o.Card.Code==toon && o.Card.Location==location);
                        Assert.GreaterOrEqual(activate,0,"Missing Activate for Toon World");
                        if (setFirst && !set)
                        {
                            int index=options.FindIndex(o=>o.Kind==IdleKind.SetSpellTrap && o.Card.Code==toon);
                            Assert.GreaterOrEqual(index,0);
                            Assert.True(DuelDebugView.SameSlot(options[index].Card,options[activate].Card));
                            reply=options[index].ToResponse();
                            set=true;
                        }
                        else
                        {
                            reply=options[activate].ToResponse();
                            activated=true;
                        }
                    }
                    else if (m[0]==18 || m[0]==16 || m[0]==12 || m[0]==13)
                        reply=Respond(m);
                }
                Assert.IsNotNull(reply,"Unexpected prompt or premature duel end");
                duel.SetResponse(reply);
            }
            Assert.Fail("Activation did not resolve within 32 prompts.");
        }

        [Test]
        public void ScriptSourceFindsSharedAndOfficialScripts()
        {
            var root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root,"official"));
            try
            {
                File.WriteAllBytes(Path.Combine(root,"constant.lua"),new byte[]{1});
                File.WriteAllBytes(Path.Combine(root,"official","c15259703.lua"),new byte[]{2});
                var source=new FolderScriptSource(root);
                CollectionAssert.AreEqual(new byte[]{1},source.Load("constant.lua"));
                CollectionAssert.AreEqual(new byte[]{2},source.Load("c15259703.lua"));
                Assert.IsNull(source.Load("absent.lua"));
            }
            finally { Directory.Delete(root,true); }
        }

        [Test]
        public void FlipSummonMessageTurnsTheCardFaceUp()
        {
            var state = new DuelState();
            state.Apply(Message(w =>
            {
                w.Write((byte)Msg.Move);
                w.Write(1234u);                                                 // code
                w.Write((byte)0); w.Write((byte)OcgDuel.LocHand); w.Write(0u); w.Write(0u);   // from hand
                w.Write((byte)0); w.Write((byte)OcgDuel.LocMzone); w.Write(0u); w.Write(8u);  // set in MZONE 0
            }));
            Assert.IsTrue(state.Monster(0,0).FaceDown, "a set monster should start face-down");

            state.Apply(Message(w =>
            {
                w.Write((byte)Msg.FlipSummoning);
                w.Write(1234u);
                w.Write((byte)0); w.Write((byte)OcgDuel.LocMzone); w.Write(0u); w.Write(1u); // face-up attack
            }));
            Assert.IsFalse(state.Monster(0,0).FaceDown, "a flip summon must turn the card face-up in the mirror");
            Assert.AreEqual(1u,state.Monster(0,0).Position);
        }

        [Test]
        public void OptionalChainWithNoCardsAutoPasses()
        {
            var empty = Message(w =>
            {
                w.Write((byte)16);        // MSG_SELECT_CHAIN
                w.Write((byte)0);         // player
                w.Write((byte)0);         // spe_count
                w.Write((byte)0);         // forced = false
                w.Write(0u); w.Write(0u);  // timing hints
                w.Write(0u);              // zero chainable cards
            });
            var p = Prompt.Parse(empty);
            Assert.IsNotNull(p);
            Assert.IsTrue(p.CanOnlyPass, "an optional chain prompt with no cards should auto-pass");

            var forced = (byte[])empty.Clone();
            forced[3] = 1; // forced flag
            Assert.IsFalse(Prompt.Parse(forced).CanOnlyPass, "a forced chain prompt must still be answered");

            var withCard = Message(w =>
            {
                w.Write((byte)16);
                w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
                w.Write(0u); w.Write(0u);
                w.Write(1u);                 // one chainable card
                w.Write(1234u);              // code
                w.Write((byte)0); w.Write((byte)OcgDuel.LocMzone); w.Write(0u); w.Write(0u); // location
                w.Write(0ul);                // description
                w.Write((byte)0);            // client mode
            });
            Assert.IsFalse(Prompt.Parse(withCard).CanOnlyPass, "a real chain option must still be shown");
        }

        [Test]
        public void DebugDeckPickerCyclesYdkFiles()
        {
            string saved = DeckDebugAccess.SelectedDeckFile;
            try
            {
                var files = DeckDebugAccess.AvailableDecks();
                if (files.Count == 0) Assert.Ignore("no .ydk files in Assets/Decks");
                DeckDebugAccess.SelectedDeckFile = null;
                Assert.AreNotEqual("(none)", DeckDebugAccess.CycleDeck(), "the first click should pick a deck");
                for (int i = 0; i < files.Count; i++) DeckDebugAccess.CycleDeck();
                Assert.AreEqual("(none)", DeckDebugAccess.SelectedDeckName, "cycling past the last deck clears the selection");
            }
            finally { DeckDebugAccess.SelectedDeckFile = saved; }
        }

        static byte[] Message(Action<BinaryWriter> write)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            write(w);
            w.Flush();
            return ms.ToArray();
        }

        // Deliberately dumb policy: pass with the human side, accept only mandatory choices.
        static byte[] Respond(byte[] msg)
        {
            switch (msg[0])
            {
                case 11: // idle command
                {
                    var opts = IdleCommand.Parse(msg, out _);
                    int toEnd = opts.FindIndex(o => o.Kind == IdleKind.ToEnd);
                    return toEnd >= 0 ? opts[toEnd].ToResponse() : opts[opts.Count - 1].ToResponse();
                }
                case 10: // battle command
                {
                    var opts = BattleCommand.Parse(msg, out _);
                    int toEnd = opts.FindIndex(o => o.Kind == BattleKind.ToEnd);
                    return toEnd >= 0 ? opts[toEnd].ToResponse() : opts[opts.Count - 1].ToResponse();
                }
                case 21: case 25: // sort chain / sort card: keep the given order
                {
                    var r = new BinaryReader(new MemoryStream(msg));
                    r.ReadByte(); r.ReadByte();
                    uint n = r.ReadUInt32();
                    var b = new byte[4 * n];
                    for (int i = 0; i < n; i++) BitConverter.GetBytes((uint)i).CopyTo(b, 4 * i);
                    return b;
                }
                case 132: return Prompt.Int(1); // rock-paper-scissors
            }

            var p = Prompt.Parse(msg);
            if (p == null) return Prompt.Cancel;
            switch (p.Kind)
            {
                case PromptKind.YesNo:
                case PromptKind.EffectYesNo: return Prompt.Int(0);
                case PromptKind.Option: return Prompt.Int(0);
                case PromptKind.Position:
                    for (int i = 0; i < 4; i++) if ((p.Positions & (1 << i)) != 0) return Prompt.Int(1 << i);
                    return Prompt.Cancel;
                case PromptKind.SelectCard:
                case PromptKind.SelectTribute:
                {
                    var idx = new List<int>();
                    if (p.Kind == PromptKind.SelectTribute)
                    {
                        int total = 0;
                        for (int i = 0; i < p.Cards.Count && total < p.Min; i++) { idx.Add(i); total += p.ReleaseParams[i]; }
                    }
                    else for (int i = 0; i < p.Cards.Count && i < p.Min; i++) idx.Add(i);
                    return Prompt.CardIndices(idx);
                }
                case PromptKind.SelectChain: return p.Forced ? Prompt.Int(0) : Prompt.Cancel;
                case PromptKind.SelectPlace:
                {
                    var zones = new List<(byte, byte, byte)>();
                    for (byte side = 0; side < 2 && zones.Count < p.PlaceCount; side++)
                        for (int monster = 1; monster >= 0 && zones.Count < p.PlaceCount; monster--)
                            for (byte seq = 0; seq < (monster == 1 ? 7 : 8) && zones.Count < p.PlaceCount; seq++)
                            {
                                bool own = side == 0;
                                if ((p.PlaceBlocked & Prompt.ZoneBit(own, monster == 1, seq)) != 0) continue;
                                zones.Add(((byte)(p.Player ^ side), (byte)(monster == 1 ? OcgDuel.LocMzone : OcgDuel.LocSzone), seq));
                            }
                    return Prompt.Places(zones);
                }
                case PromptKind.AnnounceRace: return Prompt.Mask64(FirstBit(p.AnnounceAvailable));
                case PromptKind.AnnounceAttribute: return Prompt.Mask32((uint)FirstBit(p.AnnounceAvailable));
                case PromptKind.AnnounceNumber: return Prompt.Int(0);
                case PromptKind.SelectUnselect: return Prompt.Cancel;
            }
            return Prompt.Cancel;
        }

        static ulong FirstBit(ulong mask)
        {
            for (int i = 0; i < 64; i++) if ((mask & (1UL << i)) != 0) return 1UL << i;
            return 0;
        }
    }
}
