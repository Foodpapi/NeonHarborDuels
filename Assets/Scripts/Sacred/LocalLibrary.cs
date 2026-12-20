using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using NeonHarbor.DebugTools; // DEBUG: scene access
using NeonHarborDuels.UI;

namespace NeonHarbor.Sacred
{
    public sealed class LocalLibrary : MonoBehaviour
    {
        public class Entry
        {
            public int number;
            public string name, category, description, stats, image;
            public bool scriptFound;
            public CardDef card;
            [JsonIgnore] public int InventoryId => card!=null ? card.id :
                (number>0 && number<1000000000 ? 1000000000+number : 0);
            [JsonIgnore] public string search;
            public int Saved(SaveData save) => save.collection.TryGetValue((uint)InventoryId,out int n)?n:0;
        }
        class Data { public List<Entry> entries; }
        static List<Entry> entries;
        static readonly Dictionary<int,string> paths=new Dictionary<int,string>();
        static readonly Dictionary<int,Texture2D> art=new Dictionary<int,Texture2D>();
        static readonly Queue<int> order=new Queue<int>();
        static string CollectionFolder()
        {
            string root=Path.GetDirectoryName(Application.dataPath);
            foreach(string name in new[] { "Assets", "Assests" })
            {
                string dir=Path.Combine(root,name,"Cards");
                if(Directory.Exists(dir)) return dir;
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads","yugioh-cards-staging");
        }

        public static Texture2D Picture(int number)
        {
            if (!paths.TryGetValue(number,out var file)) return null;
            if (art.TryGetValue(number,out var cached)) return cached;
            Texture2D tex=null;
            try
            {
                var info=new FileInfo(file);
                if(info.Exists && info.Length>0 && info.Length<=16000000)
                {
                    tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(file),true))
                    { Destroy(tex); tex=null; }
                }
            }
            catch(Exception ex) { if(tex!=null) Destroy(tex); tex=null; Debug.LogWarning(ex.Message); }
            if(order.Count>=48)
            {
                int old=order.Dequeue();
                if(art[old]!=null) Destroy(art[old]);
                art.Remove(old);
            }
            order.Enqueue(number);
            art[number]=tex;
            return tex;
        }
        static readonly HashSet<int> playable = new HashSet<int>();
        public static bool Available(int id) => playable.Contains(id);
        public static List<Entry> Read()
        {
            if (entries != null) return entries;
            entries = new List<Entry>();
            string path = Path.Combine(Application.streamingAssetsPath,"Sacred","local-library.json");
            string folder=CollectionFolder();
            string external=Path.Combine(folder,"local-library.json");
            if(File.Exists(external)) path=external;
            if (!File.Exists(path)) return entries;
            try
            {
                var data = JsonConvert.DeserializeObject<Data>(File.ReadAllText(path));
                foreach (var row in data.entries)
                {
                    if (row == null || string.IsNullOrWhiteSpace(row.name)) continue;
                    if (row.card != null && (row.number<=0 || row.number>=1000000000 || row.card.id!=1000000000+row.number || !row.card.IsNormalMonster ||
                        row.card.effect != null || row.card.IsPendulum || !playable.Add(row.card.id))) row.card = null;
                    if(path==external && !string.IsNullOrEmpty(row.image))
                    {
                        string full=Path.GetFullPath(Path.Combine(folder,row.image));
                        if(full.StartsWith(Path.GetFullPath(folder)+Path.DirectorySeparatorChar,StringComparison.Ordinal) &&
                           int.TryParse(Path.GetFileNameWithoutExtension(full),out int imageId) && imageId==row.number)
                            paths[row.number]=full;
                    }
                    entries.Add(row);
                }
            }
            catch (Exception ex) { entries.Clear(); playable.Clear(); paths.Clear(); Debug.LogError(ex.Message); }
            return entries;
        }

        public static bool Open { get; private set; }
        readonly List<Entry> pool = new List<Entry>(), matches = new List<Entry>();
        readonly List<uint> draft = new List<uint>();
        Entry selected;
        string query = "", error = "";
        int page, mode;
        Vector2 scroll;
        public void Toggle()
        {
            if (Open) { Open=false; return; }
            draft.Clear();
            draft.AddRange(SaveData.Current.deck);
            pool.Clear();
            foreach(var c in SacredRpg.Codex.All)
            {
                if(Available(c.id)) continue;
                pool.Add(new Entry {number=c.id, name=c.name, card=c, category=c.RawKind,
                    description=c.text, stats=c.IsMonster ? $"{c.race} {c.attribute} Lv {c.level} • {c.atk} / {c.def}" : ""});
            }
            pool.AddRange(Read());
            foreach (uint id in NicoStarter.Cards)
            {
                int number = (int)id-1000000000;
                if (!pool.Exists(e=>e.InventoryId==(int)id))
                    pool.Add(new Entry {number=number, name="Pegasus #"+number, category="Starter Deck: Pegasus",
                        description="Restore the local card import for artwork and card details."});
            }
            mode=0; query=""; error=""; Filter(); Open=true;
            if(matches.Count>0) selected=matches[0];
        }
        void OnDisable() { Open=false; }
        int Count(Entry entry)
        {
            int n=0;
            foreach(uint id in draft) if(id==(uint)entry.InventoryId)n++;
            return n;
        }
        const int Spread=32;
        int Pages => Math.Max(1,(matches.Count+Spread-1)/Spread);
        void Filter(bool keep=false)
        {
            matches.Clear();
            string needle=query.Trim();
            foreach(var e in pool)
            {
                if(mode==1 && e.Saved(SaveData.Current)<=0) continue;
                if(mode==2 && Count(e)==0) continue;
                if(mode==3 && e.card==null && !NicoStarter.Contains((uint)e.InventoryId)) continue;
                if(needle.Length>0)
                {
                    e.search ??= e.name+" "+e.number+" "+e.category+" "+e.stats+" "+e.description;
                    if(e.search.IndexOf(needle,StringComparison.OrdinalIgnoreCase)<0)continue;
                }
                matches.Add(e);
            }
            page=keep?Math.Min(page,Pages-1):0;
            if(!keep || !matches.Contains(selected)) Select(matches.Count==0?null:matches[page*Spread]);
        }
        void Select(Entry e){selected=e;scroll=Vector2.zero;error="";}
        void Turn(int dir)
        {
            int next=Mathf.Clamp(page+dir,0,Pages-1);
            if(next==page)return;
            page=next; Select(matches[page*Spread]);
        }
        public static string Validate(List<uint> cards, CardCodex db, Func<int,int> owned)
        {
            if (cards.Exists(id => NicoStarter.Contains(id) && !Available((int)id)))
            {
                if (!NicoStarter.TryNative(cards,out _))
                    return "Pegasus needs 40–60 local cards. Remove original Harbor cards or switch decks.";
                var used = new Dictionary<uint,int>();
                foreach (uint id in cards)
                {
                    used.TryGetValue(id,out int copies);
                    if (copies >= 3 || copies >= owned((int)id)) return "Too many copies of #"+(id-1000000000u);
                    used[id] = copies+1;
                }
                return "";
            }
            int main=0, extra=0;
            var counts=new Dictionary<uint,int>();
            foreach(uint id in cards)
            {
                var c=db.Get((int)id);
                if(c==null) return "Missing card "+id+". Restore the import or remove missing cards.";
                counts.TryGetValue(id,out int copies);
                if(copies>=3 || copies>=owned((int)id)) return "Too many copies of "+c.name;
                counts[id]=copies+1;
                if(c.IsExtraDeck) extra++; else main++;
            }
            if(main<40 || main>60) return "Use 40–60 Main Deck cards.";
            return extra>15 ? "Extra Deck limit is 15." : "";
        }
        static Color32 Hex(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static void Fill(Rect r,Color c)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        static Rect Inset(Rect r,float n) => new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        GUIStyle font,small;
        void Print(Rect r,string text,int size,int color,bool center=false,bool bold=false)
        {
            font.fontSize=size;font.normal.textColor=Hex(color);
            font.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            font.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            GUI.Label(r,text??"",font);
        }
        bool Button(Rect r,string title,bool enabled=true,bool active=false)
        {
            bool hover=enabled && r.Contains(Event.current.mousePosition);
            Fill(r,Hex(!enabled?0x19222c:active?0xf2c36e:hover?0x43586a:0x273646));
            Print(r,title,17,!enabled?0x82909e:active?0x18171a:0xf5f5f0,true,true);
            bool old=GUI.enabled;GUI.enabled=enabled;
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            GUI.enabled=old;
            return enabled && clicked;
        }
        int loadedFrame=-1,loads;
        Texture2D Art(Entry e)
        {
            if(e.card!=null && !Available(e.card.id)) return SpriteLibrary.Card(e.card.id);
            if(art.TryGetValue(e.number,out var tex))return tex;
            if(!paths.ContainsKey(e.number))return null;
            if(loadedFrame!=Time.frameCount){loads=0;loadedFrame=Time.frameCount;}
            if(loads>=2)return null;
            loads++;
            return Picture(e.number);
        }
        void CardFace(Entry e,Rect r)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var picture=Art(e);
            bool full=picture!=null && picture.height>picture.width*1.18f;
            Fill(r,Hex(0x08090e));
            r=Inset(r,2);
            if(full){GUI.DrawTexture(r,picture,ScaleMode.ScaleToFit);return;}
            string kind=e.category??"";
            int frame=kind.Contains("Spell")?0x238978:kind.Contains("Trap")?0xa04476:
                kind.Contains("Fusion")?0x75459e:kind.Contains("Link")?0x3159a3:
                kind.Contains("Xyz")?0x393b46:kind.Contains("Synchro")?0xbcc8cd:0xc98145;
            Fill(r,Hex(frame));
            var title=new Rect(r.x+4,r.y+3,r.width-8,r.height*.15f);
            Fill(title,new Color(0,0,0,.62f));
            small.fontSize=r.width>160?16:11;small.normal.textColor=Color.white;
            GUI.Label(title,e.name,small);
            var image=new Rect(r.x+r.width*.08f,r.y+r.height*.19f,r.width*.84f,r.height*.59f);
            Fill(Inset(image,-2),Hex(0x22202a));
            if(picture!=null)GUI.DrawTexture(image,picture,ScaleMode.ScaleAndCrop);
            else Print(image,"#"+e.number,12,0xf1dcc0,true);
            var foot=new Rect(r.x+4,r.y+r.height*.81f,r.width-8,r.height*.16f);
            Fill(foot,Hex(0xf5e6c8));small.normal.textColor=Hex(0x211923);
            GUI.Label(foot,kind,small);
        }
        void Binder()
        {
            Fill(new Rect(23,120,1016,700),Hex(0x03050a));
            Fill(new Rect(28,125,1006,690),Hex(0x263142));
            Fill(new Rect(32,129,998,682),Hex(0x10151d));
            for(int side=0;side<2;side++)
            {
                int x=44+side*498;
                Fill(new Rect(x-3,139,480,662),Hex(0x485260));
                Fill(new Rect(x,142,474,656),Hex(0x202733));
                for(int slot=0;slot<16;slot++)
                {
                    int i=page*Spread+side*16+slot;
                    var cell=new Rect(x+3+117*(slot%4),146+162*(slot/4),116,161);
                    var e=i<matches.Count?matches[i]:null;
                    bool hover=e!=null && cell.Contains(Event.current.mousePosition);
                    Fill(cell,Hex(e!=null && e==selected?0xffce75:hover?0x9ed8ed:0x48505d));
                    Fill(Inset(cell,e!=null && e==selected?3:1),Hex(0x101622));
                    if(e==null)continue;
                    CardFace(e,Inset(cell,6));
                    Fill(new Rect(cell.x+3,cell.y+3,110,2),new Color(1,1,1,.24f));
                    Fill(new Rect(cell.x+4,cell.y+5,2,149),new Color(1,1,1,.12f));
                    int n=e.Saved(SaveData.Current);
                    int used=Count(e);
                    if(n>0 || used>0)
                    {
                        var badge=new Rect(cell.xMax-48,cell.yMax-25,45,22);
                        Fill(badge,Hex(used>0?0x174b53:0x111926));
                        Print(badge,used>0?"D "+used:"×"+n,14,0xffffff,true,true);
                    }
                    if(GUI.Button(cell,GUIContent.none,GUIStyle.none))Select(e);
                }
            }
            Fill(new Rect(524,133,12,674),Hex(0x080b10));
            foreach(int y in new[]{192,307,451,482,626,741})
            {
                Fill(new Rect(511,y,38,11),Hex(0x040609));
                Fill(new Rect(513,y+1,34,7),Hex(0x75818c));
                Fill(new Rect(515,y+2,30,3),Hex(0xe0e6ed));
            }
            if(matches.Count==0){
                Fill(new Rect(245,425,572,85),Hex(0x151f2c));
                Print(new Rect(245,425,572,85),"No matches. Try All or clear your search.",20,0xffffff,true);
            }
            if(Button(new Rect(30,835,156,43),"Previous",page>0))Turn(-1);
            Print(new Rect(197,835,410,43),$"Spread {page+1} / {Pages}     •     {matches.Count:N0} cards",18,0xbac7d7,true);
            if(DeckDebugAccess.Enabled && Button(new Rect(614,835,252,43),"Debug .ydk: "+DeckDebugAccess.SelectedDeckName)) DeckDebugAccess.CycleDeck(); // DEBUG: cycles Assets/Decks/*.ydk for the next native duel
            if(Button(new Rect(873,835,156,43),"Next",page+1<Pages))Turn(1);
            var ev=Event.current;
            if(ev.type==EventType.ScrollWheel && ev.mousePosition.x<1042 && ev.delta.y!=0)
            {Turn(ev.delta.y>0?1:-1);ev.Use();}
        }
        // DEBUG: grants commit immediately. A cancelled draft never rolls back inventory.
        void Grant(Entry e,int copies)
        {
            var failure=DeckDebugAccess.Grant(e.InventoryId,copies);
            if(failure!=null){error=failure;return;}
            error=$"Saved +{copies}. Collection now has {e.Saved(SaveData.Current)}.";
        }
        void Inspector(int main,int extra)
        {
            Fill(new Rect(1052,120,364,700),Hex(0x182333));
            var e=selected;
            if(e==null)return;
            var c=e.card;
            CardFace(e,new Rect(1131,132,206,290));
            Print(new Rect(1064,425,340,52),e.name,19,0xffda93,true,true);
            Print(new Rect(1064,477,340,28),$"#{e.number}   •   {e.category}",15,0xcbdae9,true);
            string desc=(e.stats+"\n"+e.description).Trim();
            float h=Mathf.Max(108,fontWithSize().CalcHeight(new GUIContent(desc),298)+10);
            scroll=GUI.BeginScrollView(new Rect(1072,512,325,108),scroll,new Rect(0,0,300,h));
            Print(new Rect(0,0,298,h),desc,16,0xe3e8ef);
            GUI.EndScrollView();
            int saved=e.Saved(SaveData.Current), count=Count(e);
            bool writable=!SaveData.Current.ReadOnly;
            bool starter=NicoStarter.Contains((uint)e.InventoryId);
            string info=starter ? "Pegasus   •   In deck "+count+"/3" : c==null?"Collection only • no duel rules":(Available(c.id)?"Loan 3   •   ":"")+"In deck "+count+"/3";
            Print(new Rect(1061,622,346,38),"Owned "+saved+"   •   "+info,15,0x9ce5de,true);
            bool debug=DeckDebugAccess.Enabled; // DEBUG
            bool room=starter ? main<60 : c!=null && (c.IsExtraDeck?extra<15:main<60);
            if(Button(new Rect(1066,664,160,43),"Add to deck",writable && room && count<3 && (debug || count<SacredRpg.Owned(e.InventoryId)),true))
            {
                error="";
                if(debug && count>=saved) Grant(e,count+1-saved); // DEBUG
                if(count<e.Saved(SaveData.Current) || (!debug && count<SacredRpg.Owned(e.InventoryId)))draft.Add((uint)e.InventoryId);
            }
            if(Button(new Rect(1238,664,164,43),"Remove",count>0)){
                draft.Remove((uint)e.InventoryId);error="";
                if(mode==2 && count==1)Filter(true);
            }
            if(debug) // DEBUG
            {
                if(Button(new Rect(1066,718,160,42),"Grant +1",writable && e.InventoryId>0))Grant(e,1);
                if(Button(new Rect(1238,718,164,42),"Grant +3",writable && e.InventoryId>0))Grant(e,3);
                Print(new Rect(1065,763,338,50),"Grants save immediately, even if you cancel.",15,0xffda93,true);
            }
        }
        GUIStyle fontWithSize(){font.fontSize=16;font.fontStyle=FontStyle.Normal;return font;}
        void SaveDeck()
        {
            var save=SaveData.Current;
            error=save.ReadOnly?"Save is protected.":Validate(draft,SacredRpg.Codex,SacredRpg.Owned);
            if(!string.IsNullOrEmpty(error))return;
            var previous=save.deck;
            save.deck=new List<uint>(draft);
            try {save.Save();Open=false;}
            catch(Exception ex){save.deck=previous;error="Deck save failed.";Debug.LogWarning(ex.Message);}
        }
        void OnGUI()
        {
            if(!Open)return;
            if(font==null)
            {
                font=new GUIStyle(GUI.skin.label){richText=false,wordWrap=true,clipping=TextClipping.Clip};
                small=new GUIStyle(font){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,
                    padding=new RectOffset(1,1,0,0)};
            }
            GUI.depth=-1000;
            var matrix=GUI.matrix;
            var tint=GUI.color;
            GUI.color=Color.white;
            Fill(new Rect(0,0,Screen.width,Screen.height),Hex(0x0b111b));
            float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*scale)/2,(Screen.height-900*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            var ev=Event.current;
            if(ev.type==EventType.KeyDown && (ev.keyCode==KeyCode.PageUp || ev.keyCode==KeyCode.PageDown))
            {Turn(ev.keyCode==KeyCode.PageUp?-1:1);ev.Use();}
            int extra=0,missing=0;
            foreach(uint id in draft){
                var c=SacredRpg.Codex.Get((int)id);
                if(c==null) { if(!NicoStarter.Contains(id)) missing++; } else if(c.IsExtraDeck)extra++;
            }
            int main=draft.Count-extra-missing;
            Print(new Rect(31,9,455,51),"Card binder"+(DeckDebugAccess.Enabled?"   /   DEBUG":""),29,0xffda93,false,true); // DEBUG
            Print(new Rect(515,12,498,46),$"Main  {main} / 60        Extra  {extra} / 15",19,0xe8edf6,true);
            if(Button(new Rect(1052,14,174,43),"Save deck",!SaveData.Current.ReadOnly,true))SaveDeck();
            if(Button(new Rect(1236,14,180,43),"Cancel   F8"))Open=false;
            Print(new Rect(32,65,80,42),"Search",17,0xc4d3e3);
            var q=GUI.TextField(new Rect(112,66,413,41),query,100,new GUIStyle(GUI.skin.textField){fontSize=18,alignment=TextAnchor.MiddleLeft});
            if(Button(new Rect(532,66,74,41),"Clear"))q="";
            var tabs=new[]{"All","Owned","In deck","Playable"};
            int next=mode;
            for(int i=0;i<4;i++)
                if(Button(new Rect(622+103*i,66,99,41),tabs[i],true,mode==i))next=i;
            if(q!=query || next!=mode){query=q;mode=next;Filter();}
            if(missing>0 && Button(new Rect(1052,65,364,41),"Remove "+missing+" missing from draft"))
                draft.RemoveAll(x=>!NicoStarter.Contains(x) && SacredRpg.Codex.Get((int)x)==null);
            if(missing==0 && Button(new Rect(1052,65,364,41),"Load Pegasus into draft",!SaveData.Current.ReadOnly))
            {
                draft.Clear(); draft.AddRange(NicoStarter.Cards);
                error="Review the draft, then save to equip it."; Filter();
            }
            Binder();
            Inspector(main,extra);
            var status=SaveData.Current.ReadOnly?"Protected save. Changes disabled.":error;
            Print(new Rect(1052,824,364,70),string.IsNullOrEmpty(status)?"D = in deck     × = owned":status,16,0xffda93,true);
            GUI.matrix=matrix;GUI.color=tint;
        }
    }
}
