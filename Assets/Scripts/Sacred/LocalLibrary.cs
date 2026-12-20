using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using NeonHarbor.DebugTools;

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
            if(order.Count>=32)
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
                    if (row.card != null && (row.card.id < 1000000001 || !row.card.IsNormalMonster ||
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
            mode=0; query=""; error=""; Filter(); Open=true;
        }
        void OnDisable() { Open=false; }
        int Count(CardDef c) => draft.FindAll(i=>i==(uint)c.id).Count;
        void Filter()
        {
            matches.Clear();
            foreach(var e in pool)
            {
                if(mode==1 && (e.card==null || (SacredRpg.Owned(e.card.id)==0 && !DeckDebugAccess.Enabled))) continue; // DEBUG: debug scene treats every card as owned
                if(mode==2 && (e.card==null || Count(e.card)==0)) continue;
                string search=e.name+" "+e.number+" "+e.category+" "+e.stats+" "+e.description;
                if(query.Length==0 || search.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0) matches.Add(e);
            }
            page=0; selected=null;
        }
        public static string Validate(List<uint> cards, CardCodex db, Func<int,int> owned)
        {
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
        void OnGUI()
        {
            if(!Open) return;
            GUI.depth=-1000;
            GUI.color=new Color(0.035f,0.065f,0.12f,1);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUILayout.BeginArea(new Rect(22,18,Screen.width-44,Screen.height-36));
            var db=SacredRpg.Codex;
            int extra=draft.FindAll(x=>db.Get((int)x)?.IsExtraDeck==true).Count;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"DECK    Main {draft.Count-extra}   Extra {extra}"+(DeckDebugAccess.Enabled?"    [DEBUG] grant any card":"")); // DEBUG
            if(GUILayout.Button("Save deck"))
            {
                error=SaveData.Current.ReadOnly ? "Save is protected. Check your save version." : Validate(draft,db,SacredRpg.Owned);
                if(error=="")
                {
                    SaveData.Current.deck.Clear();
                    SaveData.Current.deck.AddRange(draft);
                    SaveData.Current.Save();
                    Open=false;
                }
            }
            if(GUILayout.Button("Cancel   F8")) Open=false;
            GUILayout.EndHorizontal();
            if(draft.Exists(x=>db.Get((int)x)==null) && GUILayout.Button("Remove missing cards from draft"))
                draft.RemoveAll(x=>db.Get((int)x)==null);
            GUILayout.Label(error);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search",GUILayout.Width(55));
            string q=GUILayout.TextField(query,100,GUILayout.Width(Screen.width*0.34f));
            int next=GUILayout.Toolbar(mode,new[]{"All","Owned","In deck"});
            if(q!=query || next!=mode){query=q;mode=next;Filter();}
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(Screen.width*0.44f));
            int size=Math.Max(1,(Screen.height-225)/30);
            if(page*size>=matches.Count) page=0;
            for(int i=page*size;i<Math.Min(matches.Count,(page+1)*size);i++)
            {
                var e=matches[i];
                if(GUILayout.Button((e.card==null?"[View] ":"["+Count(e.card)+"] ")+e.name,GUILayout.Height(24)))
                { selected=e;scroll=Vector2.zero; }
            }
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Previous") && page>0)page--;
            GUILayout.Label($"{matches.Count} results   {page+1}/{Math.Max(1,(matches.Count+size-1)/size)}");
            if(GUILayout.Button("Next") && (page+1)*size<matches.Count)page++;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            scroll=GUILayout.BeginScrollView(scroll);
            if(selected!=null)
            {
                var c=selected.card;
                GUILayout.Label(selected.name+"   #"+selected.number);
                GUILayout.Label(selected.category+"   "+selected.stats);
                var picture=(c==null || Available(c.id)) ? Picture(selected.number) : null;
                if(picture!=null)
                    GUILayout.Label(picture,GUILayout.Width(200),GUILayout.Height(200f*picture.height/picture.width));
                GUILayout.Label(selected.description??"");
                if(selected.scriptFound) GUILayout.Label("Local Lua file found. Script execution unavailable.");
                if(c==null) GUILayout.Label("Catalogue only. This card's rules are unavailable.");
                else
                {
                    int count=Count(c),owned=SacredRpg.Owned(c.id);
                    GUILayout.Label(DeckDebugAccess.Enabled?$"In deck {count}   Available {owned}   (debug: unlimited)":$"In deck {count}   Available {owned}"); // DEBUG
                    GUI.enabled=DeckDebugAccess.Enabled?count<3:count<Math.Min(3,owned); // DEBUG: no ownership limit in the debug scene
                    if(GUILayout.Button("Add copy"))
                    {
                        if(DeckDebugAccess.Enabled) DeckDebugAccess.Grant(c.id,count+1-owned); // DEBUG: own what you add
                        draft.Add((uint)c.id);error="";
                    }
                    GUI.enabled=count>0;
                    if(GUILayout.Button("Remove copy"))
                    {
                        draft.Remove((uint)c.id);error="";
                        if(mode==2 && count==1) Filter();
                    }
                    GUI.enabled=true;
                    if(DeckDebugAccess.Enabled && GUILayout.Button("Grant 3 copies to collection (debug)")) // DEBUG
                    {
                        DeckDebugAccess.Grant(c.id,3);error="";
                    }
                }
            }
            else GUILayout.Label("Select a card to inspect it. Changes apply only when saved.");
            GUILayout.EndScrollView();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
