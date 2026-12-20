using System;
using System.Collections.Generic;
using UnityEngine;
using NeonHarbor.Sacred;

namespace NeonHarbor.Crown
{
    public static class Simulation
    {
        public const int Machines=6, Length=5;
        public static string Key(int i) => "crown.sim."+i;
        public static int Progress(SaveData save,int machine)
        {
            int n=0;
            while(n<Length && save.HasFlag(Key(machine*Length+n))) n++;
            return n;
        }
        public static int Clears(SaveData save)
        {
            int count=0;
            for(int m=0;m<Machines;m++) if(Progress(save,m)==Length) count++;
            return count;
        }
        public static bool Ready(SaveData save) => Clears(save)==Machines;
        public static int Award(SaveData save,int i)
        {
            if(i<0 || i>=Machines*Length || i%Length>Progress(save,i/Length)) return 0;
            int amount=save.HasFlag(Key(i))?25:(i%Length==Length-1?250:100);
            save.SetFlag(Key(i));
            save.simPoints+=amount;
            return amount;
        }
    }

    public sealed partial class CrownCampaign
    {
        readonly string[] names={"Duel Monsters","GX","5D's","ZEXAL","ARC-V","VRAINS"};
        readonly string[] hosts={"Puzzle Keeper","Scholar","Engineer","Chorus","Performer","Witness"};
        readonly string[] presets={"king","academy","mechanic","menkheru","performer","synthetic"};
        readonly string[] actorKeys={"puzzle","academy","mechanic","twins","performer","synthetic"};
        readonly List<string[]> episodes=new List<string[]>();
        readonly List<CardDef> stock=new List<CardDef>();
        int episode,shopPage;
        static int returning=-1;
        static string report;
        bool Connected => Save.crownStep>=8;
        bool Locked => !Simulation.Ready(Save);
        int Machine => episode/Simulation.Length;

        void LoadMachines()
        {
            foreach(string line in Resources.Load<TextAsset>("Crown/Episodes").text.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries))
                episodes.Add(line.Split('|'));
            foreach(var c in SacredRpg.Codex.All) if(!LocalLibrary.Available(c.id))stock.Add(c);
            if(returning>=0)
            {
                episode=returning; returning=-1;
                Save.simMachine=Machine;
                Say(report,Mode.Episode);
            }
        }
        void SelectMachine(int m)
        {
            Save.simMachine=m;
            episode=m*5+Math.Min(Simulation.Progress(Save,m),4);
            Save.Save(); mode=Mode.Episode;
        }
        void StartEpisode(bool personal)
        {
            int i=episode;
            if(i%5>Simulation.Progress(Save,Machine))return;
            if(personal)
            {
                var reason=LocalLibrary.Validate(Save.deck,SacredRpg.Codex,SacredRpg.Owned);
                if(reason!=""){Say(reason,Mode.Episode);return;}
            }
            var row=episodes[i];
            var template=rivals[row[1]];
            var enemy=new SacredOpponent{
                id="simulation_"+i, displayName=row[2], mainDeck=template.mainDeck, extraDeck=template.extraDeck, nativeDeck=template.nativeDeck
            };
            var preset=personal?null:rivals[presets[Machine]];
            game.StartCampaignDuel(enemy,won=>{
                returning=i;
                if(won)
                {
                    int earned=Simulation.Award(Save,i);
                    Save.Save();
                    report="+"+earned+" DP   /   "+names[Machine]+(i%5==4?" complete":"")+"\n"+row[4];
                    if(i%5<4) returning++;
                }
                else report="Connection interrupted. No points lost. Retry or switch decks.";
                game.ShowCrown();
            },row[1],false,preset,row[0]);
        }

        void MachinesUI()
        {
            Panel(68,95,1144,594);
            Text("ELYSIUM    /    "+Simulation.Clears(Save)+" of 6 clear",104,112,650,46,25,ice);
            Text(Save.simPoints+" DP",850,112,310,46,23,gold,true);
            for(int m=0;m<6;m++)
            {
                int x=106+m%3*361,y=164+m/3*196;
                int cleared=Simulation.Progress(Save,m);
                Figure(actorKeys[m],new Vector2(x+67,y+129),123);
                Text(names[m],x+132,y+13,205,34,22,gold);
                Text(hosts[m]+"\n"+(cleared==5?"Complete":cleared+" / 5 duels"),x+132,y+51,202,68,18,Color.white);
                if(Btn(m==Save.simMachine?"Resume":"Connect",x,y+132,330))SelectMachine(m);
            }
            Text(Locked?"Clear all six machines to face Sorn.":"All six seals open. Sorn is vulnerable.",110,552,1010,42,20,ice);
            if(Btn("DP exchange",110,608,322))mode=Mode.Exchange;
            if(Btn("Edit my deck   F8",472,608,322))library.Toggle();
            if(Btn("Return to story",833,608,322)){Enter(Current.room);}
        }
        void EpisodeUI()
        {
            Panel(58,97,1164,590);
            var row=episodes[episode];int m=Machine,n=Simulation.Progress(Save,m);
            Text(names[m]+"   /   "+hosts[m],92,116,590,52,25,ice);
            Text(Save.simPoints+" DP",786,116,359,52,23,gold,true);
            for(int j=0;j<5;j++)
            {
                int index=m*5+j;
                GUI.enabled=j<=n;
                if(Btn((j<n?"Cleared  •  ":"")+(j+1)+". "+episodes[index][2],91,185+66*j,390,55))episode=index;
                GUI.enabled=true;
            }
            Figure(row[0],new Vector2(625,340),156);
            Figure(row[1],new Vector2(1050,340),156);
            Text("VS",749,218,177,72,27,gold,true);
            Text(row[2],502,346,665,50,25,gold,true);
            Text(row[3],518,395,642,108,20,Color.white,true);
            if(Btn("Story deck",518,516,305,53))StartEpisode(false);
            if(Btn("My deck",852,516,305,53))StartEpisode(true);
            if(Btn("Switch machine",91,520,390,50))mode=Mode.Machines;
            if(Btn("DP exchange",91,602,308))mode=Mode.Exchange;
            if(Btn("Edit my deck   F8",428,602,340))library.Toggle();
            if(Btn("Back to Nico",794,602,363))Enter(Current.room);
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
