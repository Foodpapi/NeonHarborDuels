using System;
using System.Collections.Generic;
using UnityEngine;
using NeonHarbor.Sacred;

namespace NeonHarbor.Crown
{
    /// <summary>
    /// The eight Duel World machines. Each machine replays one anime series and has its own
    /// episode count, so progress is keyed by (machine, episode) rather than a flat index.
    /// </summary>
    public static class Simulation
    {
        // Episode totals for: Yu-Gi-Oh!, GX, 5D's, ZEXAL, ARC-V, VRAINS, SEVENS, GO RUSH!!
        public static readonly int[] Counts = { 224, 180, 154, 146, 148, 120, 92, 151 };
        public const int Machines = 8;

        public static int Length(int machine) => Counts[machine];
        public static int Total { get { int n = 0; foreach (int c in Counts) n += c; return n; } }

        public static string Key(int machine, int episode) => "crown.sim." + machine + "." + episode;
        static string OldKey(int flat) => "crown.sim." + flat;

        public static int Progress(SaveData save, int machine)
        {
            int n = 0;
            while (n < Length(machine) && save.HasFlag(Key(machine, n))) n++;
            return n;
        }

        public static int Clears(SaveData save)
        {
            int count = 0;
            for (int m = 0; m < Machines; m++) if (Progress(save, m) == Length(m)) count++;
            return count;
        }

        public static bool Ready(SaveData save) => Clears(save) == Machines;

        public static int Award(SaveData save, int machine, int episode)
        {
            if (machine < 0 || machine >= Machines || episode < 0 || episode >= Length(machine)
                || episode > Progress(save, machine)) return 0;
            int amount = save.HasFlag(Key(machine, episode)) ? 25 : (episode == Length(machine) - 1 ? 250 : 100);
            save.SetFlag(Key(machine, episode));
            save.simPoints += amount;
            return amount;
        }

        /// <summary>
        /// Bring saves from the six-machine, five-episode layout into the eight-machine layout.
        /// A machine that was fully cleared stays fully cleared, so postgame saves keep Sorn open.
        /// </summary>
        public static bool Migrate(SaveData save)
        {
            bool changed = false;
            if (save.HasFlag("yugi.grandpa") && !save.HasFlag(Key(0, 0)))
            {
                save.SetFlag(Key(0, 0));
                changed = true;
            }
            for (int m = 0; m < 6; m++)
            {
                int n = 0;
                while (n < 5 && save.HasFlag(OldKey(m * 5 + n))) n++;
                if (n == 0) continue;
                int mark = n == 5 ? Length(m) : n;
                for (int j = 0; j < mark; j++)
                    if (!save.HasFlag(Key(m, j))) { save.SetFlag(Key(m, j)); changed = true; }
                for (int j = 0; j < 5; j++)
                    if (save.HasFlag(OldKey(m * 5 + j))) { save.ClearFlag(OldKey(m * 5 + j)); changed = true; }
            }
            return changed;
        }
    }

    public sealed partial class CrownCampaign
    {
        readonly string[] names = {
            "Yu-Gi-Oh!", "Yu-Gi-Oh! GX", "Yu-Gi-Oh! 5D's", "Yu-Gi-Oh! ZEXAL",
            "Yu-Gi-Oh! ARC-V", "Yu-Gi-Oh! VRAINS", "Yu-Gi-Oh! SEVENS", "Yu-Gi-Oh! GO RUSH!!"
        };
        // The duelist you inhabit inside each machine (Desmond -> Altair / Ezio).
        readonly string[] hosts = {
            "Yugi Muto", "Jaden Yuki", "Yusei Fudo", "Yuma Tsukumo",
            "Yuya Sakaki", "Yusaku Fujiki", "Yuga Ohdo", "Yudias Velgear"
        };
        // Story-deck loan for the player in each machine. These are approximations from our codex.
        readonly string[] presets = { "king", "academy", "mechanic", "menkheru", "performer", "synthetic", "host", "gia" };
        readonly List<string[]>[] episodes = new List<string[]>[Simulation.Machines];
        List<CardDef> stock => SacredRpg.Codex.All;
        int machine, slot, shopPage;
        static string report;

        void LoadMachines()
        {
            var all = Resources.Load<TextAsset>("Crown/Episodes").text.Split(new[]{'\n','\r'}, StringSplitOptions.RemoveEmptyEntries);
            int at = 0;
            for (int m = 0; m < Simulation.Machines; m++)
            {
                var list = new List<string[]>();
                for (int n = 0; n < Simulation.Length(m) && at < all.Length; n++) list.Add(all[at++].Split('|'));
                episodes[m] = list;
            }
            if (Simulation.Migrate(Save)) Save.Save();
            machine = Mathf.Clamp(Save.simMachine, 0, Simulation.Machines - 1);
            if (report != null)
            {
                message = report;
                report = null;
                mode = Mode.Message;
            }
        }

        void SelectMachine(int m)
        {
            Save.simMachine = m;
            machine = m;
            slot = Mathf.Min(Simulation.Progress(Save, m), Simulation.Length(m) - 1);
            Save.Save(); mode = Mode.Episode;
        }

        void StartEpisode(bool personal)
        {
            if (slot > Simulation.Progress(Save, machine)) return;
            if (personal)
            {
                var reason = LocalLibrary.Validate(Save.deck, SacredRpg.Codex, SacredRpg.Owned);
                if (reason != "") { message = reason; mode = Mode.Message; return; }
            }
            var row = episodes[machine][slot];
            var template = rivals[row[1]];
            var enemy = new SacredOpponent {
                id = "simulation_" + machine + "_" + slot, displayName = row[2],
                mainDeck = template.mainDeck, extraDeck = template.extraDeck, nativeDeck = template.nativeDeck
            };
            var preset = personal ? null : rivals[presets[machine]];
            game.StartCampaignDuel(enemy, won => {
                if (won)
                {
                    int earned = Simulation.Award(Save, machine, slot);
                    Save.Save();
                    report = "+" + earned + " DP   /   " + names[machine]
                        + (slot == Simulation.Length(machine) - 1 ? " complete" : "") + "\n" + row[4];
                }
                else report = "Connection interrupted. No points lost. Retry or switch decks.";
                game.ShowDuelWorld();
            }, row[1], false, preset, row[0]);
        }

        // Temporary duel entry for machines awaiting their walkable maps.
        void EpisodeUI()
        {
            if (machine == 0 && Btn("Revisit the first afternoon",460,585,360))
            {
                game.ShowYugiWorld();
                return;
            }
            var row = episodes[machine][slot];
            Panel(140, 150, 1000, 420);
            Text(names[machine], 180, 174, 920, 44, 26, gold, true);
            Text(row[2], 180, 220, 920, 54, 23, ice, true);
            Text(row[3], 195, 280, 890, 160, 21, Color.white, true);
            if (Btn("Story deck", 190, 477, 280)) StartEpisode(false);
            if (Btn("My deck", 500, 477, 280)) StartEpisode(true);
            if (Btn("Back to park", 810, 477, 280)) mode = Mode.Field;
        }

        void ExchangeUI()
        {
            Panel(85,100,1110,580);
            Text("DUEL POINTS   /   "+Save.simPoints+" DP",119,120,720,47,25,gold);
            Text("50 DP per copy   •   Added to your permanent collection",120,169,1030,42,19,ice);
            for(int j=0;j<12 && shopPage*12+j<stock.Count;j++)
            {
                var card=stock[shopPage*12+j];
                int count=SacredRpg.Owned(card.id);
                GUI.enabled=Save.simPoints>=50 && count<3 && !Save.ReadOnly;
                if(Btn(card.name+"   •   "+count+"/3",120+525*(j%2),226+58*(j/2),506))
                {
                    Save.simPoints-=50; Save.AddCard((uint)card.id,1); Save.Save();
                }
                GUI.enabled=true;
            }
            if(Btn("Previous",120,592,214)&&shopPage>0)shopPage--;
            Text((shopPage+1)+" / "+((stock.Count+11)/12),337,592,125,44,18,Color.white,true);
            if(Btn("Next",468,592,192)&&(shopPage+1)*12<stock.Count)shopPage++;
            if(Btn("Back to park",702,592,447))mode=Mode.Field;
        }
    }
}
