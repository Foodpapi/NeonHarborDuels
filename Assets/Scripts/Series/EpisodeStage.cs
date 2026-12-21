using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonHarbor.Series
{
    // The track addresses the imported script, including its obsolete travel cues.
    public sealed class EpisodeTrack
    {
        public sealed class Speech { public string speaker,text; }
        public HashSet<int> skip;
        public Dictionary<int,Speech> overrides;
        public int count;
        public Dictionary<string,string> speakers;
        public EpisodeStage[] stages;
        static Dictionary<int,EpisodeTrack> tracks;

        public static EpisodeTrack Get(int number)
        {
            tracks ??= Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<int,EpisodeTrack>>(
                Resources.Load<TextAsset>("Series/Blocking").text);
            return tracks.TryGetValue(number,out var value) ? value : null;
        }
    }

    public sealed class EpisodeStage
    {
        public int at;
        public string place, theme, title, goal, hero;
        public bool flash;
        public Dictionary<string,string> cast;
        public Dictionary<int,string> tasks;
        public string Id(int n) => $"yugi_take_{n}_{at}";

        public static int Seed(string value)
        {
            int h=17;
            foreach (char c in value) h=unchecked(h*31+c);
            return h & int.MaxValue;
        }

        public static RpgMap Load(string id)
        {
            var parts=id.Split('_');
            int n=int.Parse(parts[2]), cue=int.Parse(parts[3]);
            var track=EpisodeTrack.Get(n);
            var stage=Array.Find(track.stages,x=>x.at==cue);
            return stage?.Build(n);
        }

        // Full-bleed 40 x 23 tile sheets, coordinates measured from the lower left.
        // The pier, promenade and passenger rooms have different silhouettes.
        RpgMap Liner(int episode)
        {
            const int w=40,h=23;
            string sheet=place switch { "pier"=>"Pier","ship"=>"Deck","sea"=>"Sea",_=>"Cabin" };
            var m=new RpgMap { id=Id(episode),displayName=title,tileset="Liner"+sheet,
                width=w,height=h,startX=3,startY=4,tiles=new int[h][],solid=new int[h][],
                exits=Array.Empty<RpgExit>(),stage=this };
            for(int y=0;y<h;y++)
            {
                m.tiles[y]=new int[w];m.solid[y]=new int[w];
                for(int x=0;x<w;x++)
                {
                    m.tiles[y][x]=1+(h-1-y)*w+x;
                    m.solid[y][x]=1;
                }
            }
            void Open(int left,int bottom,int right,int top)
            {
                for(int y=bottom;y<=top;y++)
                    for(int x=left;x<=right;x++) m.solid[y][x]=0;
            }
            var people=new List<RpgNpc>();
            void Add(string id,string label,string art,int x,int y) =>
                people.Add(new RpgNpc{id=id,name=label,sprite=art,x=x,y=y});
            var positions=new Dictionary<string,(int x,int y)>();
            int ex,ey;
            if(place=="pier")
            {
                Open(1,1,38,4); Open(5,5,34,5);
                // Follow the red carpet diagonally up to the illuminated door.
                Open(27,6,29,6);Open(28,7,30,7);Open(29,8,31,8);Open(30,9,31,9);
                positions["Kemo"]=(26,5); positions["Guard"]=(31,5);
                positions["Joey"]=(13,3);positions["Tea"]=(18,5);positions["Tristan"]=(21,3);
                ex=31;ey=9;
            }
            else if(place=="ship")
            {
                Open(1,7,36,12);Open(6,13,32,13);Open(35,12,38,13);Open(36,14,37,14);
                m.startX=at==51||episode==4?4:36;m.startY=11;
                positions["Mai"]=(19,11);positions["Joey"]=(11,9);
                positions["Tea"]=(17,10);positions["Tristan"]=(22,12);
                positions["Weevil"]=(24,8);positions["Adimral Ackbar"]=(9,11);
                if(episode==4) Add("inspect",goal,"#Deck rail",18,7);
                ex=at==70?26:36;ey=at==70?7:14;
            }
            else if(place=="sea")
            {
                Open(1,1,38,13);Open(1,14,4,16);Open(7,14,38,16);
                m.startX=7;m.startY=12;
                Add("inspect",goal,"#Life ring",16,10);
                positions["Joey"]=(29,6);
                ex=5;ey=13;
            }
            else
            {
                Open(1,4,38,14);Open(2,15,4,15);
                m.startX=4;m.startY=12;
                positions["Tristan"]=(18,10);positions["Tea"]=(12,12);
                positions["Rex"]=(25,12);positions["Mai"]=(19,13);
                ex=3;ey=15;
            }
            Add("exit","Exit","#Exit",ex,ey);
            foreach(var actor in cast)
            {
                if(!positions.TryGetValue(actor.Value,out var spot))
                    throw new InvalidOperationException($"Missing liner position {actor.Key} in {m.id}");
                Add("actor"+people.Count,actor.Key,actor.Value,spot.x,spot.y);
            }
            m.npcs=people.ToArray();
            return m;
        }

        // Keep two continuous crossing lanes through every set. Props and actors
        // use different sockets, with one clear tile in front of each.
        public RpgMap Build(int n)
        {
            if ((n==3 && place is "pier" or "ship" or "sea" or "hold" or "cabin") ||
                (n==4 && place=="ship")) return Liner(n);
            const int w=26,h=17;
            int seed=Seed(place);
            var m=new RpgMap { id=Id(n),displayName=(flash?"Flashback  /  ":"")+title,
                tileset="Domino",width=w,height=h,startX=3,startY=8,tiles=new int[h][],
                solid=new int[h][],exits=Array.Empty<RpgExit>(),stage=this };
            int floor=theme switch { "green"=>101,"sand"=>102,"water"=>17,"road"=>5,
                "metal"=>103,"dark"=>104,"hospital"=>105,_=>1 };
            int edge=theme switch { "green"=>106,"sand"=>107,"water"=>108,"road"=>26,
                "metal"=>16,"dark"=>109,"hospital"=>12,_=>2 };
            int furniture=place switch {
                "grave"=>110,"school"=>3,"shop" or "museum" or "gallery"=>21,
                "hospital" or "ward" or "cabin" or "joey" or "room"=>111,
                "church" or "court" or "dining" or "diner"=>18,
                "train" or "chopper" or "limo" or "jet" or "blimp"=>18,
                "warehouse" or "gas" or "hangar"=>7,
                "lab" or "office" or "control" or "cockpit"=>112,
                "park" or "island" or "shore"=>106,
                "ship" or "boat" or "pier"=>7,
                _=>theme switch {"dark"=>109,"green"=>106,"water"=>108,"sand"=>107,
                    "road"=>9,"metal"=>112,_=>6}
            };
            for (int y=0;y<h;y++)
            {
                m.tiles[y]=new int[w];m.solid[y]=new int[w];
                for (int x=0;x<w;x++)
                {
                    bool wall=x<2||x>=w-2||y<2||y>=h-2;
                    int t=wall?edge:floor;
                    if (!wall && (x==12||x==13||y==8||y==9))
                        t=theme switch {"green"=>102,"road"=>4,"sand"=>5,"water"=>17,
                            "dark"=>103,"metal"=>5,_=>20};
                    if (wall && y==15 && x%4==1 && theme=="wood") t=12;
                    bool prop=(y==4||y==12) && (x+seed%4)%6<3 && x>3 && x<22 && x!=12 && x!=13;
                    if (place=="maze" || place=="forest" || place=="cave")
                        prop|=(x==6||x==18) && (y==5||y==6||y==10||y==11);
                    if (place=="sea" && !wall) t=108;
                    if (place=="ice" && !wall) t=105;
                    if (place=="ship" || place=="train" || place=="rail" || place=="bridge")
                        if (y==3||y==13) {t=22;wall=true;}
                    if (prop) t=furniture;
                    m.tiles[y][x]=t;m.solid[y][x]=wall||prop?1:0;
                }
            }
            var people=new List<RpgNpc>();
            void Add(string key,string name,string sprite,int x,int y)
            {
                people.Add(new RpgNpc{id=key,name=name,sprite=sprite,x=x,y=y});
            }
            Add("inspect",goal,"#"+goal,12,11);
            if(!flash) Add("exit","Exit","#Exit",23,8);
            int[] xs={8,17,13,5,20,8,17}, ys={10,7,5,7,10,6,11};
            int index=seed%xs.Length;
            foreach (var actor in cast)
            {
                Add("actor"+index,actor.Key,actor.Value,xs[index],ys[index]);
                index=(index+1)%xs.Length;
            }
            m.npcs=people.ToArray();
            return m;
        }

        // Pixel tiles supplement the Domino sheet for outdoor and historical sets.
        public static Color[] Tile(int id,int size)
        {
            int[] tones={0x438454,0xdeb773,0x546984,0x29263f,0xbcdde1,0x254936,0x99633e,
                0x23759b,0x433457,0x426044,0x755440,0x263849};
            Color baseColor=Ink(tones[id-101]);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int u=x*24/size,v=y*24/size;
                Color c=baseColor*(1f+((u*19+v*37+u*v)%11)*.009f);
                if (id==101 && (u+v*11)%17<2 && v%5<3)c*=.74f;
                if (id==102 && (u+3*v)%19<5 && v%7==0)c*=.89f;
                if (id==103||id==104||id==105)
                {
                    if(u==0||v==0)c*=.7f;
                    if(u==1||v==1)c*=1.14f;
                }
                if(id==108 && (v+(u/5)%2)%7==1 && (u+v)%11<7)c=Ink(0x65c0cc);
                if(id==106)
                {
                    if(u>=10&&u<=13&&v<8)c=Ink(0x785339);
                    int d=(u-12)*(u-12)+(v-13)*(v-13);
                    if(d<103)c=Ink(d>78?0x163933:v>14?0x69a64e:0x397044);
                }
                if(id==107||id==109)
                {
                    if (u<4||u>19||v%7==0)c*=.62f;
                    if (u==5||v%7==1)c*=1.32f;
                }
                if(id==110 && u>=6&&u<=17&&v>=3&&v<19)c=Ink(u==6||v==3?0x343549:0xa1a7ab);
                if(id==111 && u>2&&u<21&&v>2&&v<22)c=Ink(v>15?0xf0f1dd:0x67a4b6);
                if(id==112 && u>3&&u<20&&v>7&&v<21)c=Ink(v%3==0?0x49a1b6:0x2a687a);
                c.a=1; pixels[y*size+x]=c;
            }
            return pixels;
        }
        static Color Ink(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        // Original small-format sprites for roles without a supplied sheet.
        public static Texture2D Sprite(string name,int facing)
        {
            var tex=new Texture2D(32,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var px=new Color[1024];
            void Box(int x,int y,int w,int h,int rgb)
            {
                for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)
                    if(i>=0&&i<32&&j>=0&&j<32)px[j*32+i]=Ink(rgb);
            }
            const int line=0x181729,gold=0xffcf57,white=0xfff6df;
            int seed=Seed(name);
            if(name.StartsWith("#"))
            {
                if(name=="#Exit")
                {
                    Box(5,13,17,6,gold);
                    for(int j=0;j<10;j++)Box(17+j,6+j,1,20-2*j,gold);
                }
                else if(name is "#Rooftop stairs" or "#Staircase" or "#Boarding ramp" or "#Drawbridge")
                {
                    for(int i=0;i<5;i++){Box(4+i*3,4+i*4,24-i*3,5,line);Box(5+i*3,6+i*4,22-i*3,2,white);}
                }
                else if(name is "#Stone tablet" or "#Headstone" or "#Photograph" or "#Patient chart" or "#Carving" or "#Painting" or "#Portrait" or "#Sketchbook" or "#Research notes" or "#Boarding pass" or "#Exhibit")
                {
                    Box(6,3,20,26,line); Box(7,4,18,24,gold);Box(9,6,14,20,white);
                    for(int i=0;i<4;i++)Box(11,9+i*4,7+(seed+i)%4,2,0x966744);
                }
                else if(name.Contains("gate")||name.Contains("door")||name=="#Inner door")
                {
                    Box(5,2,22,28,line);Box(7,3,18,25,0x754133);Box(9,4,14,22,0xb47039);
                    Box(15,3,2,25,line);Box(11,13,3,3,gold);Box(18,13,3,3,gold);
                }
                else if(name is "#Campfire" or "#Lantern" or "#Seal" or "#Starlight" or "#Ice crystal")
                {
                    for(int j=0;j<12;j++){
                        Box(5+j,15+j,22-j*2,1,gold);Box(5+j,15-j,22-j*2,1,0xf38e36);
                    }
                    Box(14,9,4,14,white);Box(10,14,12,4,white);
                }
                else if(name is "#Deck rail" or "#Railing" or "#Guardrail" or "#Footbridge")
                {
                    for(int i=0;i<3;i++)Box(5+i*10,4,3,20,0x6a4b39);
                    Box(2,18,28,4,white);Box(2,9,28,3,white);
                }
                else if(name is "#Duel disk" or "#Duel platform" or "#Dice table" or "#Scoreboard")
                {
                    Box(2,7,28,18,line);Box(3,8,26,16,0x407396);
                    for(int j=0;j<2;j++)for(int i=0;i<4;i++)Box(5+i*6,10+j*7,4,5,j==0?gold:white);
                }
                else if(name=="#Life ring"||name=="#Puzzle piece"||name=="#Chessboard")
                {
                    for(int i=0;i<20;i++)
                    {
                        if(name=="#Puzzle piece") Box(6+i/2,24-i,20-i,1,gold);
                        else if(name=="#Chessboard")for(int j=0;j<20;j++)Box(6+i,6+j,1,1,((i/5+j/5)%2==0)?white:line);
                        else for(int j=0;j<20;j++)
                        {
                            int d=(i-10)*(i-10)+(j-10)*(j-10);
                            if(d>=30&&d<100)Box(i+6,j+6,1,1,Math.Abs(i-j)<5||Math.Abs(i+j-20)<5?white:0xd84b41);
                        }
                    }
                }
                else
                {
                    Box(4,5,24,18,line);Box(6,7,20,14,0x96603f);Box(6,10,20,2,gold);
                    Box(13,8,6,6,line);Box(15,10,2,3,gold);
                    if(name=="#Videotape"||name=="#Television"||name=="#Monitor"||name=="#Computer"||name=="#Terminal")
                    {
                        Box(4,5,24,18,line);Box(6,8,20,13,0x3b98b9);
                        if(name=="#Videotape"){Box(6,8,20,13,0x49495a);Box(8,11,5,5,white);Box(19,11,5,5,white);}
                    }
                }
            }
            else
            {
                int[] hair={0x38273a,0x834630,0xe6b248,0x414862,0x9f4542,0x66516d};
                int[] clothes={0x2e6385,0xad394c,0x386c52,0x644594,0x35539a,0xb47738};
                var (h,c,style)=name switch {
                    "Tristan"=>(0x774031,0x394e95,1),"Serenity"=>(0xa44c34,0xf08b85,2),
                    "Pegasus"=>(0xe6e1d9,0xa42b45,2),"Weevil"=>(0x479f9c,0xa7bf3c,3),
                    "Rex"=>(0x774546,0x5660ab,4),"Duke"=>(0x282236,0x252a44,5),
                    "Rebecca"=>(0xf3ce64,0xe15880,3),"Ishizu"=>(0x232138,0xe8dcbc,2),
                    "Mako"=>(0x1c3549,0x307699,1),"Keith"=>(0xd7af56,0x302a3b,5),
                    "Rafael"=>(0xcfc49a,0x433843,1),"Alister"=>(0xc04235,0x292537,2),
                    "Valon"=>(0x693737,0x5671a4,1),"Dartz"=>(0x87ccce,0xe8ddc9,2),
                    "Zigfried"=>(0xed96b4,0xc36097,2),"Leon"=>(0xb8443d,0x526cb3,0),
                    "Kemo" or "Guard"=>(0x242234,0x282837,5),"Odion"=>(0x734838,0xb99152,0),
                    _=>(hair[seed%6],clothes[seed/7%6],seed/43%6)
                };
                int skin=name=="Odion"||name=="Ishizu"||name=="Mako"?0xb97a52:0xffc492;
                Box(9,1,6,6,line);Box(17,1,6,6,line);Box(7,5,18,10,line);
                Box(8,7,16,7,c);Box(10,5,12,7,c);Box(8,6,3,3,skin);Box(21,6,3,3,skin);
                Box(15,5,2,8,white);Box(12,11,8,2,gold);
                Box(6,13,20,12,line);Box(8,23,16,5,line);Box(7,15,18,10,h);Box(9,13,14,9,skin);
                if(style==2){Box(6,8,3,15,h);Box(23,8,3,15,h);}
                Box(9,23,14,4,h);Box(11,25,8,1,white);
                if(style==1)for(int j=0;j<5;j++)Box(9+j*2,26+j,12-j*2,1,h);
                if(style==4){Box(6,23,20,4,0xb13b39);Box(4,22,24,2,white);}
                if(style==5)Box(6,21,20,2,0xb13547);
                if(facing==3)Box(8,13,16,11,h);
                else
                {
                    int shift=facing==1?2:facing==2?-2:0;
                    foreach(int x in new[]{10+shift,18+shift})
                    {
                        Box(x,16,4,4,white);Box(x+1,16,2,4,line);Box(x,20,4,1,line);
                        if(style==3){Box(x-1,15,6,1,line);Box(x-1,16,1,4,line);Box(x+4,16,1,4,line);}
                        if(style==5)Box(x-1,16,6,4,line);
                    }
                    if(style==3)Box(14+shift,18,4,1,line);
                    if(name=="Pegasus")Box(8,15,7,9,h);
                    Box(15+shift,14,2,1,0xa54543);
                }
            }
            tex.SetPixels(px);tex.Apply();return tex;
        }
    }
}
