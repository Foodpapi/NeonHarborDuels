using System;
using System.Collections.Generic;
using UnityEngine;
using NeonHarbor.Sacred;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Crown
{
    public sealed partial class CrownCampaign : MonoBehaviour, IGameScreen
    {
        class Beat
        {
            public string id, action, goal;
            public int room, start, end;
            public Vector2 pos;
            public Beat(string line)
            {
                var t=line.Split('|');
                room=int.Parse(t[0]); id=t[1]; start=int.Parse(t[2])-1; end=int.Parse(t[3])-1;
                pos=new Vector2(int.Parse(t[4]),int.Parse(t[5])); action=t[6]; goal=t[7];
            }
        }
        enum Mode { Field, Talk, Task, Message, Menu, Shop, Journal, Travel, Ending, Machines, Episode, Exchange }
        readonly List<Beat> beats=new List<Beat>();
        readonly List<string[]> lines=new List<string[]>();
        readonly Dictionary<string,Texture2D> portraits=new Dictionary<string,Texture2D>();
        readonly string[] places={"Bellandi Bakery","Elysium World","The Borrowed Hand","Service Lift","Drowned Archive","The Bindery","Five Open Doors","Concordance","After Breakfast"};
        readonly string[] crossings={
            "The machine coughs back to life. Luca locks the bakery. By noon, the family is standing beneath a sign promising a thousand lifetimes.",
            "The chair clicks shut. A voice calls you by somebody else's name. Your right hand reaches for a deck you never packed.",
            "The King lets go. Behind the throne, an elevator opens onto a floor missing from the visitor map. Three knocks come from inside.",
            "Marco calls it the Crown Lattice. The five points in your hair are an antenna. Gia reads the failed prototype report twice. “They built a whole theme park because they couldn't copy your hair?”",
            "The first city to share a single mind drowned when its keeper fell asleep. A piece of book leather floats up through the floor. You recognize the stitching on Bianca's envelope.",
            "The King is gone. His chair is empty. Five lights blink on, each waiting for an answer from someone on the other side.",
            "Five doors open independently. Sorn offers to put every exit under one person's control. Your name is already in the administrator field.",
            "Gia sends the recording. Luca cuts the power. For the first time since you sat down, the only thing you can hear is your own breathing."
        };
        readonly string[] clues={"The receipt lists a second breakfast, paid for every day since Marco disappeared.","The waiver authorizes a copy even after a visitor leaves.","The Curator's ledger lists the relics as recovered six months ago.","A technician marked the emergency release as cosmetic.","The ships carried lamps before the palace forbade them.","Maria's ink is older than the official translation.","Five cables run out of the relay. A sixth runs back to Nico.","The administrator has no logout button.","On the back of the photograph, Gia has written: Still my brother."};
        readonly string[] keepsakes={"Coffee receipt","Carbon copy","Ledger page","Service tag","Brass wick","Ink sample","Loose cable","Admin key","Family photo"};
        readonly int[] goods={2,16,21,25,26,17,18,19,30,31,32,50};
        readonly Dictionary<string,string[]> tasks=new Dictionary<string,string[]> {
            {"repair",new[]{"The pressure needle is in the red. What first?","Vent the steam","Force the lid","Luca puts a towel over your hand. Try the steam valve first."}},
            {"waiver",new[]{"Which detail proves the signature was generated?","The price","Tomorrow's date","The park charges everyone too much. Check the date."}},
            {"ask",new[]{"The winning play is obvious. Whose move is it?","Take control","Ask the Keeper","The cards turn blank. The Keeper never offered you his hand."}},
            {"knock",new[]{"How many knocks did Giovanni say meant someone was trapped?","Three","Two","Two knocks stop the lift. Listen for the person inside."}},
            {"light",new[]{"The flagship is sinking. Where do the lamps go?","On the flagship","One on each boat","The last light slips below the water. Try again."}},
            {"cut",new[]{"A second sheet rustles beneath the leather.","Cut the spine","Wash the ink","Caterina grabs your wrist. The ink is the only thing we have."}},
            {"listen",new[]{"The Chorus votes one to one. Connect them?","Use my deciding vote","Wait for both voices","One voice vanishes. You rewind the recording."}},
            {"choice",new[]{"Elena's name has been overwritten with yours.","Return her card","Keep her card","Mom asks me to open the door. I say yes. She waits. I have to keep saying yes, every second, for the rest of her life.   •   Rewind"}}
        };
        static readonly HashSet<string> first=new HashSet<string>{"repair","knock","cut","choice"};
        SaveData Save => SaveData.Current;
        Beat Current => beats[Mathf.Min(Save.crownStep,beats.Count-1)];
        bool Done => Save.crownStep>=beats.Count;
        Dictionary<string,SacredOpponent> rivals;
        GameBootstrapper game;
        LocalLibrary library;
        Texture2D backdrop;
        Mode mode, resume;
        int room,line;
        Vector2 player, target;
        NicoWalk motion;
        bool walking;
        string message;
        static string arrival;
        /// <summary>Drops any message left over from a previous campaign (used by New Game).</summary>
        public static void ClearArrival() { arrival = null; }
        GUIStyle label,button;
        Vector2 clue => new Vector2(room%2==0?195:1085,540);
        string Flag(int i) => "crown.clue."+i;
        int Found {get {int n=0;for(int i=0;i<9;i++) if(Save.HasFlag(Flag(i))) n++;return n;}}
        public void Init(GameBootstrapper owner)
        {
            game=owner;
            var actor=new GameObject("Nico");
            actor.transform.SetParent(transform,false);
            motion=actor.AddComponent<NicoWalk>();
            rivals=Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string,SacredOpponent>>(
                Resources.Load<TextAsset>("Crown/Rivals").text);
            library=gameObject.AddComponent<LocalLibrary>();
            foreach(var s in Resources.Load<TextAsset>("Crown/Story").text.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries))
                lines.Add(s.Split('|'));
            foreach(var s in Resources.Load<TextAsset>("Crown/Route").text.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries))
                beats.Add(new Beat(s));
            Save.crownStep=Mathf.Clamp(Save.crownStep,0,beats.Count);
            Enter(Current.room);
            LoadMachines();
            if(mode==Mode.Message)return;
            if(!string.IsNullOrEmpty(arrival)){Say(arrival);arrival=null;}
            else if(Done) mode=Mode.Ending;
            else if(Save.crownStep==0) Say("PROVIDENCE   /   5:12 AM\nYour family won a trip to Elysium World. First, Luca needs the espresso machine working before the shop opens.");
        }
        void Enter(int i)
        {
            room=i;backdrop=Resources.Load<Texture2D>("Crown/Maps/"+i);
            player=new Vector2(640,575);motion.ResetFacing();walking=false;mode=Mode.Field;
        }
        void Say(string text, Mode back=Mode.Field){message=text;resume=back;mode=Mode.Message;}
        Texture2D Actor(string id)
        {
            if(!portraits.TryGetValue(id,out var t)) portraits[id]=t=Resources.Load<Texture2D>("Crown/Actors/"+id);
            return t;
        }
        string Name(Beat b)
        {
            for(int i=b.start;i<=b.end;i++) if(lines[i][1]==b.id) return lines[i][2].Split(',')[0];
            return b.id;
        }
        bool Visible(Beat b) => b.room==room && !(b.id=="king" && b.room==5 && Current.room>5);
        void Update()
        {
            var previous=player;
            int previousRoom=room;
            UpdateField();
            motion.Step(room==previousRoom && mode==Mode.Field && !LocalLibrary.Open ? player-previous : Vector2.zero);
        }
        void UpdateField()
        {
            if(Input.GetKeyDown(KeyCode.F8)){walking=false;library.Toggle();return;}
            if(LocalLibrary.Open) return;
            if(Connected && Input.GetKeyDown(KeyCode.M) && mode==Mode.Field){walking=false;mode=Mode.Machines;return;}
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                mode=mode==Mode.Field?Mode.Menu:Mode.Field;walking=false;return;
            }
            if(mode==Mode.Field)
            {
                if(Input.GetKeyDown(KeyCode.J)){walking=false;mode=Mode.Journal;return;}
                var d=new Vector2(Input.GetAxisRaw("Horizontal"),-Input.GetAxisRaw("Vertical"));
                if(d.sqrMagnitude>0)walking=false;
                if(walking)d=target-player;
                float step=Time.unscaledDeltaTime*285;
                if(walking && d.magnitude<step){walking=false;step=d.magnitude;}
                player+=d.normalized*step;
                player.x=Mathf.Clamp(player.x,165,1115);player.y=Mathf.Clamp(player.y,252,594);
                foreach(var b in beats) if(Visible(b) && Vector2.Distance(player,b.pos)<49)
                    {player=b.pos+(player-b.pos).normalized*49;walking=false;}
            }
            if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)) Advance();
            else if(mode==Mode.Task && Input.GetKeyDown(KeyCode.Alpha1)) Choose(true);
            else if(mode==Mode.Task && Input.GetKeyDown(KeyCode.Alpha2)) Choose(false);
        }
        void Advance()
        {
            if(mode==Mode.Message){mode=resume;return;}
            if(mode==Mode.Talk)
            {
                if(line<Current.end){line++;return;}
                if(Current.action=="-")Complete();else mode=Mode.Task;
                return;
            }
            if(mode!=Mode.Field)return;
            walking=false;
            if(!Save.HasFlag(Flag(room)) && Vector2.Distance(player,clue)<76)
            {
                Save.SetFlag(Flag(room)); Save.money+=100;Save.Save();
                Say(keepsakes[room]+"   +100 credits\n"+clues[room],Done && Found==9 ? Mode.Ending : Mode.Field);return;
            }
            Beat near=null;float dist=110;
            foreach(var b in beats)if(Visible(b)&&Vector2.Distance(player,b.pos)<dist){near=b;dist=Vector2.Distance(player,b.pos);}
            if(near==null){Say(room==0 ? "Move closer to a character. Use J for keepsake hints." : "Move closer to a character or the gold memory marker. Use J for your journal.");return;}
            if(near==Current&&!Done){
                if(Current.action=="boss" && Locked){mode=Mode.Machines;return;}
                line=near.start;mode=Mode.Talk;return;}
            if(beats.IndexOf(near)<Save.crownStep)
            {
                if(Done && near==Current) mode=Mode.Ending;
                else Say(Name(near)+"   /   Memory\n"+lines[near.start][3]);
            }
            else Say("This memory is still locked. "+Current.goal+".");
        }
        void Complete()
        {
            int old=room;Save.crownStep++;Save.Save();
            if(Done){mode=Mode.Ending;return;}
            if(Save.crownStep==8)
            {
                Enter(Current.room);
                Say("Eight machines light up. Each holds one anime's duels. Switch machines with M between duels. Clear every episode in all eight to reach Sorn.",Mode.Machines);
                return;
            }
            if(Current.room!=old){Enter(Current.room);Say(crossings[old]);}
            else mode=Mode.Field;
        }
        void Choose(bool left)
        {
            if(tasks.TryGetValue(Current.action,out var t))
            {
                if(left==first.Contains(Current.action)) Complete();
                else Say(t[3],Mode.Task);
            }
            else if(left) Duel(Current,false);
            else mode=Mode.Field;
        }
        void Duel(Beat b,bool practice)
        {
            bool boss=b.action=="boss";
            if(boss && Locked){mode=Mode.Machines;return;}
            var template=rivals[boss?"boss":b.id];
            int step=beats.IndexOf(b);
            int prize=goods[step%goods.Length];
            string key="crown.duel."+step;
            bool reward=!practice&&!Save.HasFlag(key);
            var opponent=new SacredOpponent {
                id="crown_"+b.id,displayName=Name(b),mainDeck=template.mainDeck,extraDeck=template.extraDeck,nativeDeck=template.nativeDeck,
                winFlag=key,rewardMoney=reward?(boss?800:200):0,rewardCards=reward?new[]{prize}:new int[0]
            };
            game.StartCampaignDuel(opponent,won=>{
                if(won&&!practice && Save.crownStep==step){Save.crownStep++;Save.Save();}
                arrival=won?(reward?"Victory   /   +"+opponent.rewardMoney+" credits   /   "+SacredRpg.Codex.Get(prize).name+"\n"+(b.room!=Current.room?crossings[b.room]:Current.goal+"."):"Practice complete.") :
                    "The memory rewinds. Your cards are safe. Edit your deck with F8 and try again.";
                game.ShowCrown();
            },b.id,boss);
        }
        static readonly Color ink=new Color(.035f,.052f,.115f,.96f),gold=new Color(1,.8f,.38f),ice=new Color(.44f,.94f,.96f);
        void Panel(float x,float y,float w,float h)
        {
            GUI.color=ink;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=gold;GUI.DrawTexture(new Rect(x,y,w,2),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(string s,float x,float y,float w,float h,int size,Color color,bool center=false)
        {
            label.fontSize=size;label.normal.textColor=color;label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            GUI.Label(new Rect(x,y,w,h),s,label);
        }
        bool Btn(string s,float x,float y,float w,float h=44) => GUI.Button(new Rect(x,y,w,h),s,button);
        void Figure(string id,Vector2 pos,float h)
        {
            var tex=Actor(id);
            if(tex) GUI.DrawTexture(new Rect(pos.x-h/2,pos.y-h,h,h),tex,ScaleMode.ScaleToFit);
        }
        void OnGUI()
        {
            if(LocalLibrary.Open)return;
            if(label==null){
                label=new GUIStyle(GUI.skin.label){wordWrap=true,fontStyle=FontStyle.Bold};
                button=new GUIStyle(GUI.skin.button){fontSize=18,wordWrap=true};
            }
            var matrix=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            GUI.DrawTexture(new Rect(0,0,1280,720),backdrop,ScaleMode.StretchToFill);
            foreach(var b in beats) if(Visible(b))
            {
                Figure(b.id,b.pos,115);
                bool focus=b==Current&&!Done;
                if(focus || Vector2.Distance(b.pos,player)<115){
                    Panel(b.pos.x-104,b.pos.y-149,208,34);
                    Text((focus?"!  ":"")+Name(b),b.pos.x-103,b.pos.y-148,206,31,16,focus?gold:ice,true);
                }
            }
            if(room!=0 && !Save.HasFlag(Flag(room))){
                Panel(clue.x-31,clue.y-32,62,42);
                Text("+",clue.x-30,clue.y-34,60,44,31,gold,true);
            }
            if (!motion.Draw(player)) Figure("nico",player,116);
            Panel(0,0,1280,78);
            Text("CROWN OF MEMORY",24,7,312,34,24,gold);
            Text(places[room],24,40,310,28,18,ice);
            Text(Done?"After breakfast  /  Free play":Current.action=="boss"&&Locked?"Clear the eight simulations   /   M":room==Current.room?Current.goal:"Travel to "+places[Current.room]+" via Menu",340,8,586,60,22,Color.white);
            Text(Save.money+" cr",923,8,133,60,20,gold,true);
            if(Btn("Menu   Esc",1070,16,182)){walking=false;mode=mode==Mode.Menu?Mode.Field:Mode.Menu;}
            switch(mode)
            {
                case Mode.Machines: MachinesUI();break;
                case Mode.Episode: EpisodeUI();break;
                case Mode.Exchange: ExchangeUI();break;
                case Mode.Field:
                    if(Connected && Btn("Machines   M    "+Simulation.Clears(Save)+"/8",24,90,244)) {walking=false;mode=Mode.Machines;}
                    Panel(0,634,1280,86);
                    Text("WASD / arrows   Move      E   Interact      J   Journal      F8   Deck",26,646,785,58,19,Color.white);
                    if(Btn("Journal",842,653,165))mode=Mode.Journal;
                    if(Btn("Interact",1020,653,220))Advance();
                    if(Event.current.type==EventType.MouseDown && Event.current.mousePosition.y>80 && Event.current.mousePosition.y<634)
                    {target=Event.current.mousePosition;walking=true;}
                    break;
                case Mode.Talk:
                    var row=lines[line];Panel(36,467,1208,222);
                    Figure(row[1],new Vector2(149,678),192);
                    Text(row[2],255,488,920,40,22,gold);
                    Text(row[3],255,530,933,92,22,Color.white);
                    if(Btn("Next    E",1030,627,182))Advance();
                    break;
                case Mode.Message:
                    Panel(174,245,932,230);
                    Text(message,203,256,874,140,22,Color.white,true);
                    if(Btn("Continue   E",465,402,350))Advance();
                    break;
                case Mode.Task:
                    Panel(128,370,1024,286);
                    bool puzzle=tasks.TryGetValue(Current.action,out var options);
                    Text(puzzle?options[0]:Current.action=="boss"?"Sorn holds three borrowed memories. Return one each Main Phase on separate turns before you can win.":"Duel "+Name(Current)+"? Losing costs no cards or credits.",
                        167,394,946,125,24,Color.white,true);
                    if(Btn("1    "+(puzzle?options[1]:"Duel"),170,551,455,60)) Choose(true);
                    else if(Btn("2    "+(puzzle?options[2]:"Prepare first"),655,551,455,60)) Choose(false);
                    break;
                case Mode.Menu:
                    Panel(368,100,544,562);
                    Text("CROWN OF MEMORY",399,123,482,44,26,gold,true);
                    if(Btn("Resume",413,186,454)) mode=Mode.Field;
                    if(Btn("Deck editor",413,242,454)){mode=Mode.Field;library.Toggle();}
                    if(Btn("Card exchange",413,298,454))mode=Mode.Shop;
                    if(Btn("Journal  /  "+Found+" of 9 keepsakes",413,354,454))mode=Mode.Journal;
                    if(Btn("Travel & practice",413,410,454))mode=Mode.Travel;
                    if(Connected && Btn("Simulation machines",413,466,454))mode=Mode.Machines;
                    if(!Connected && Btn("Save and return",413,466,454)){Save.Save();Say(Save.ReadOnly?"Protected save. Changes cannot be stored.":"Story checkpoint saved.");}
                    if(Btn("Last Crossing",413,522,454)) game.ShowOverworld();
                    if(Btn("Quit",413,578,454))game.Quit();
                    break;
                case Mode.Shop:
                    Panel(135,110,1010,530);
                    Text("Card exchange   /   100 credits per copy",165,131,940,48,24,gold);
                    for(int i=0;i<goods.Length;i++){
                        int id=goods[i]; int n=SacredRpg.Owned(id);
                        GUI.enabled=Save.money>=100 && n<3;
                        if(Btn(SacredRpg.Codex.Get(id).name+"   "+n+"/3",165+482*(i%2),197+58*(i/2),461)){
                            if(Save.TrySpend(100)){Save.AddCard((uint)id,1);Save.Save();}
                        }
                        GUI.enabled=true;
                    }
                    if(Btn("Back",490,567,300))mode=Mode.Menu;
                    break;
                case Mode.Journal:
                    Panel(86,100,1108,573);
                    Text("Family archive    /    "+Found+" of 9",120,115,1030,50,26,gold);
                    for(int i=0;i<9;i++) Text(Save.HasFlag(Flag(i))?keepsakes[i]+"   /   "+clues[i]:places[i]+(i==0?"   /   Search the lower left of the room":"   /   Find the gold +"),120,175+i*44,1030,43,18,Save.HasFlag(Flag(i))?Color.white:ice);
                    if(Btn("Close",470,601,340))mode=Mode.Field;
                    break;
                case Mode.Travel:
                    Panel(130,97,1020,590);
                    Text("Return to a memory    /    Practice duels give no rewards",159,110,950,48,22,gold);
                    for(int i=0;i<=Current.room;i++) if(Btn(places[i],160,167+i*53,427))Enter(i);
                    int k=0;
                    for(int i=0;i<Save.crownStep;i++){
                        var b=beats[i];if(b.action=="-"||tasks.ContainsKey(b.action)||(b.action=="boss"&&Locked))continue;
                        if(Btn(Name(b),610+250*(k%2),167+60*(k/2),236,53)){Duel(b,true);break;} k++;
                    }
                    if(Btn("Current objective",610,608,485))Enter(Current.room);
                    break;
                case Mode.Ending:
                    Panel(180,154,920,415);
                    Text("CROWN OF MEMORY",208,183,864,76,39,gold,true);
                    Text(Found==9?"Gia slides the nine keepsakes into an album. The last page is blank.\n“For tomorrow,” she says.":"The crown was a way to find other people.\n"+Found+" of 9 keepsakes recovered.",219,280,842,134,24,Color.white,true);
                    if(Btn("Explore and rematch",244,460,374))mode=Mode.Travel;
                    if(Btn("Back to the bakery",660,460,374))mode=Mode.Field;
                    break;
            }
            GUI.matrix=matrix;
        }
        public void Shutdown(){enabled=false;}
    }
}
