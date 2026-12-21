using System;
using System.Collections.Generic;
using UnityEngine;
using NeonHarbor.Sacred;

namespace NeonHarbor.Crown
{
    // Catalog numbers are one-based. Only Simulation uses zero-based indexes.
    public sealed class MemoryMatch
    {
        public readonly int machine, episode;
        public readonly string player, rival, playerDeck, rivalDeck, id;
        string Key => $"memory.{machine}.{episode}.{id}";

        public static bool IsLead(int machine, string side)
        {
            string[] leads = { "Yugi", "Jaden", "Yusei", "Yuma", "Yuya", "Yusaku", "Yuga", "Yudias" };
            foreach (string word in (side ?? "").Split(' ', ',', '&'))
                if (word == leads[machine-1] || (machine == 1 && (word == "Pharaoh" || word == "Atem"))
                    || (machine == 6 && word == "Playmaker")) return true;
            return false;
        }

        public MemoryMatch(int machine, string[] row)
        {
            this.machine = machine;
            episode = int.Parse(row[0]);
            player = row[1]; rival = row[2];
            rivalDeck = row[3]; playerDeck = row[4]; id = row[5];
            if (id.Length == 0 || IsLead(machine,player) || IsLead(machine,rival))
                throw new ArgumentException("Invalid memory matchup " + Key);
        }

        public bool Available(SaveData save) => save.HasFlag(Key + ".seen")
            || save.HasFlag(Simulation.Key(machine-1,episode-1))
            || (machine == 1 && episode == 1 && id == "shop" && save.HasFlag("yugi.called"));
        public void Reveal(SaveData save) => save.SetFlag(Key + ".seen");
        public bool Reverse(SaveData save) => Available(save) && save.HasFlag(Key + ".won");
        public void Record(SaveData save, bool reverse, bool won)
        {
            if (won && !reverse && Available(save)) save.SetFlag(Key + ".won");
        }
    }

    /// <summary>
    /// The eight Duel World machines. Each machine replays one anime series and has its own
    /// episode count, so progress is keyed by (machine, episode) rather than a flat index.
    /// </summary>
    public static class Simulation
    {
        // Episode totals for: Yu-Gi-Oh!, GX, 5D's, ZEXAL, ARC-V, VRAINS, SEVENS, GO RUSH!!
        public static readonly int[] Counts = { 224, 180, 154, 146, 148, 120, 92, 151 };
        public const int Machines = 8;

        // null means the player left before a result or the duel could not start.
        public static bool AdvancesStory(bool? victory, bool advanceOnLoss) =>
            victory.HasValue && (victory.Value || advanceOnLoss);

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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool SeekEpisode(SaveData save,int machine,int episode)
        {
            if(save.ReadOnly || machine<1 || machine>Machines ||
                episode<1 || episode>Length(machine-1)) return false;
            // Reconstruct the contiguous prefix without granting points or outside wins.
            for(int i=0;i<Length(machine-1);i++)
            {
                save.ClearFlag("series."+machine+"."+(i+1));
                string flag=Key(machine-1,i);
                if(i<episode-1) save.SetFlag(flag);
                else save.ClearFlag(flag);
            }
            save.visits.Remove(machine);
            save.seriesMachine=machine;
            save.seriesMap="";
            save.seriesX=save.seriesY=0;
            if(machine==1)
            {
                save.flags.RemoveWhere(f=>f.StartsWith("yugi.",StringComparison.Ordinal));
                if(episode>1) save.SetFlag("yugi.grandpa");
                save.machineMap="yugi_classroom";
                save.machineX=10; save.machineY=11;
            }
            return true;
        }
#endif

        public static int Clears(SaveData save)
        {
            int count = 0;
            for (int m = 0; m < Machines; m++) if (Progress(save, m) == Length(m)) count++;
            return count;
        }

        public static bool Ready(SaveData save) => Clears(save) == Machines;

        // Each machine can contribute once, regardless of the order in which it is cleared.
        public const int Championship = Machines + 2;
        public const int Homecoming = Championship + 1;
        public static int OutsideStage(SaveData save)
        {
            int n = 0;
            while (n <= Homecoming && save.HasFlag("outside.done." + n)) n++;
            return n;
        }

        public static bool OutsideDue(SaveData save)
        {
            int n = OutsideStage(save);
            return n <= Homecoming && Clears(save) >= Math.Min(n + 1, Machines);
        }

        public static bool ResolveOutside(SaveData save, int stage, bool won)
        {
            if (!won || stage != OutsideStage(save) || !OutsideDue(save)) return false;
            save.SetFlag("outside.done." + stage);
            if (stage == Championship) save.SetFlag("park.sorn");
            if (stage != Homecoming) save.simPoints += 150;
            return true;
        }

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
            for (int m = 0; m < Machines; m++)
                for (int n = 1; n <= Length(m) && save.HasFlag("series." + (m+1) + "." + n); n++)
                    if (!save.HasFlag(Key(m,n-1))) { save.SetFlag(Key(m,n-1)); changed = true; }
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
        List<CardDef> stock => SacredRpg.Codex.All;
        int shopPage;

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
