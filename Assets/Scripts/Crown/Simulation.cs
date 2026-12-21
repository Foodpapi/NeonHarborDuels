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
        // Existing original portraits stand in for the eight protagonists until real art exists.
        readonly string[] actorKeys = { "puzzle", "academy", "mechanic", "twins", "performer", "synthetic", "host", "king" };
        readonly List<string[]>[] episodes = new List<string[]>[Simulation.Machines];
        readonly List<CardDef> stock = new List<CardDef>();
        const int PageSize = 9;
        int machine, slot, page, shopPage;
        static int returningMachine = -1, returningSlot = -1;
        static string report;
        bool Connected => Save.crownStep >= 8;
        bool Locked => !Simulation.Ready(Save);
        int Machine => machine;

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
            if (returningMachine >= 0)
            {
                machine = returningMachine; slot = returningSlot; returningMachine = -1;
                Save.simMachine = machine; Save.Save();
                page = slot / PageSize;
                Say(report, Mode.Episode);
            }
        }

        void SelectMachine(int m)
        {
            Save.simMachine = m;
            machine = m;
            slot = Mathf.Min(Simulation.Progress(Save, m), Simulation.Length(m) - 1);
            page = slot / PageSize;
            Save.Save(); mode = Mode.Episode;
        }

        void StartEpisode(bool personal)
        {
            if (slot > Simulation.Progress(Save, machine)) return;
            if (personal)
            {
                var reason = LocalLibrary.Validate(Save.deck, SacredRpg.Codex, SacredRpg.Owned);
                if (reason != "") { Say(reason, Mode.Episode); return; }
            }
            var row = episodes[machine][slot];
            var template = rivals[row[1]];
            var enemy = new SacredOpponent {
                id = "simulation_" + machine + "_" + slot, displayName = row[2],
                mainDeck = template.mainDeck, extraDeck = template.extraDeck, nativeDeck = template.nativeDeck
            };
            var preset = personal ? null : rivals[presets[machine]];
            game.StartCampaignDuel(enemy, won => {
                returningMachine = machine; returningSlot = slot;
                if (won)
                {
                    int earned = Simulation.Award(Save, machine, slot);
                    Save.Save();
                    report = "+" + earned + " DP   /   " + names[machine]
                        + (slot == Simulation.Length(machine) - 1 ? " complete" : "") + "\n" + row[4];
                    if (slot + 1 < Simulation.Length(machine)) returningSlot = slot + 1;
                }
                else report = "Connection interrupted. No points lost. Retry or switch decks.";
                game.ShowCrown();
            }, row[1], false, preset, row[0]);
        }

        void MachinesUI()
        {
            Panel(68, 95, 1144, 594);
            Text("DUEL WORLD    /    " + Simulation.Clears(Save) + " of 8 clear", 104, 112, 700, 46, 25, ice);
            Text(Save.simPoints + " DP", 850, 112, 310, 46, 23, gold, true);
            for (int m = 0; m < Simulation.Machines; m++)
            {
                int x = 106 + m % 4 * 276, y = 164 + m / 4 * 196;
                int cleared = Simulation.Progress(Save, m);
                Figure(actorKeys[m], new Vector2(x + 50, y + 129), 92);
                Text(names[m], x + 100, y + 10, 172, 32, 18, gold);
                Text(hosts[m] + "\n" + (cleared == Simulation.Length(m) ? "Complete" : cleared + " / " + Simulation.Length(m) + " duels"),
                     x + 100, y + 44, 172, 74, 15, Color.white);
                if (Btn(m == Save.simMachine ? "Resume" : "Connect", x, y + 132, 250))
                {
                    if (m == 0) game.ShowYugiWorld();   // machine 1 is a whole RPG, not an episode list
                    else SelectMachine(m);
                }
            }
            Text(Locked ? "Clear all eight machines to face Sorn." : "All eight seals open. Sorn is vulnerable.",
                 110, 552, 1010, 42, 20, ice);
            if (Btn("DP exchange", 110, 608, 322)) mode = Mode.Exchange;
            if (Btn("Edit my deck   F8", 472, 608, 322)) library.Toggle();
            if (Btn("Return to story", 833, 608, 322)) { Enter(Current.room); }
        }

        void EpisodeUI()
        {
            Panel(58, 97, 1164, 590);
            int n = Simulation.Progress(Save, machine);
            Text(names[machine] + "   /   " + hosts[machine], 92, 110, 700, 50, 24, ice);
            Text(Save.simPoints + " DP", 786, 110, 359, 50, 23, gold, true);
            for (int j = 0; j < PageSize; j++)
            {
                int index = page * PageSize + j;
                if (index >= Simulation.Length(machine)) break;
                GUI.enabled = index <= n;
                if (Btn((index < n ? "Cleared  •  " : "") + episodes[machine][index][2],
                        91, 170 + 46 * j, 390, 42)) slot = index;
                GUI.enabled = true;
            }
            GUI.enabled = page > 0;
            if (Btn("Previous", 91, 586, 190, 40)) page--;
            GUI.enabled = true;
            Text((page + 1) + " / " + ((Simulation.Length(machine) + PageSize - 1) / PageSize),
                 290, 586, 100, 40, 17, Color.white, true);
            GUI.enabled = (page + 1) * PageSize < Simulation.Length(machine);
            if (Btn("Next", 400, 586, 190, 40)) page++;
            GUI.enabled = true;

            var row = episodes[machine][slot];
            Figure(row[0], new Vector2(625, 330), 150);
            Figure(row[1], new Vector2(1050, 330), 150);
            Text("VS", 749, 218, 177, 72, 27, gold, true);
            Text(row[2], 502, 346, 665, 50, 24, gold, true);
            Text(row[3], 518, 395, 642, 100, 19, Color.white, true);
            if (Btn("Story deck", 690, 586, 250, 40)) StartEpisode(false);
            if (Btn("My deck", 952, 586, 250, 40)) StartEpisode(true);
            if (Btn("Switch machine", 91, 640, 280, 40)) mode = Mode.Machines;
            if (Btn("DP exchange", 380, 640, 230, 40)) mode = Mode.Exchange;
            if (Btn("Edit my deck   F8", 620, 640, 230, 40)) library.Toggle();
            if (Btn("Back to Nico", 860, 640, 342, 40)) Enter(Current.room);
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
            if(Btn("Machines",702,592,447))mode=Mode.Machines;
        }
    }
}
