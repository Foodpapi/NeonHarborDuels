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
        enum Mode { Intro, Field, Menu, Exchange, Story, Challenge }
        static readonly (string actor, string name, string text)[] Opening = {
            ("bianca", "Bianca", "Nico! Before you put flour all over it, there's a letter for you. Look at the seal."),
            ("nico", "Nico", "That little silver door... That's Duel World. Gia, come here. I think I got in."),
            ("", "DUEL WORLD   /   Guest pass", "Dear Nico Bellandi,\nYou're invited to opening day! Step into any of our eight machines and live a duel from the past through the eyes of the duelist who played it."),
            ("gia", "Gia", "Wait. If you go in there, who's going to be sitting across the table from me after dinner?"),
            ("nico", "Nico", "Me. And tonight I'm finally beating you. I get to learn from the best duelists who ever lived!"),
            ("gia", "Gia", "Good. Maybe one of them will teach you to stop smiling every time you draw a trap."),
            ("luca", "Luca", "The bus leaves in six minutes. I packed you a sandwich. You had your deck in the bread bag again."),
            ("nico", "Nico", "My deck! Thanks, Luca. Gia, leave the cards out for tonight. I'm going to Duel World!")
        };

        SaveData Save => SaveData.Current;
        GameBootstrapper game;
        LocalLibrary library;
        NicoWalk motion;
        Mode mode, resume;
        Vector2 player, target;
        bool walking;
        GUIStyle label, button;
        Texture2D bakery, park;
        Dictionary<string,SacredOpponent> rivals;
        readonly Dictionary<string,Texture2D> portraits = new Dictionary<string,Texture2D>();

        public void Init(GameBootstrapper owner)
        {
            game = owner;
            var actor = new GameObject("Nico");
            actor.transform.SetParent(transform, false);
            motion = actor.AddComponent<NicoWalk>();
            library = gameObject.AddComponent<LocalLibrary>();
            rivals = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string,SacredOpponent>>(
                Resources.Load<TextAsset>("Crown/Rivals").text);
            bakery = Resources.Load<Texture2D>("Crown/Maps/0");
            park = Resources.Load<Texture2D>("Crown/Maps/1");
            Save.invitationLine = Mathf.Clamp(Save.invitationLine, 0, Opening.Length);
            mode = Save.invitationLine < Opening.Length ? Mode.Intro : Mode.Field;
            player = Save.parkX == 0 ? new Vector2(640, 560) : Bounds(new Vector2(Save.parkX, Save.parkY));
            if (Simulation.Migrate(Save)) Save.Save();
            for (int m=0; m<progress.Length; m++) progress[m] = Simulation.Progress(Save,m);
            cleared = Simulation.Clears(Save);
            foreach (var row in Resources.Load<TextAsset>("Crown/Outside").text.Split('\n'))
                if (row.Length > 0 && row[0] != '#') chapters.Add(row.Trim().Split('|'));
            RefreshStory();
        }

        void Advance()
        {
            if (mode == Mode.Intro)
            {
                if (++Save.invitationLine == Opening.Length) RefreshStory();
                Save.Save();
            }
            else if (mode == Mode.Field) Interact();
            else if (mode == Mode.Story) NextLine();
            else if (mode == Mode.Challenge) StartOutside();
        }

        static Vector2 Bounds(Vector2 p) => new Vector2(Mathf.Clamp(p.x, 320, 960), Mathf.Clamp(p.y, 230, 612));
        static Vector2 Station(int i) => i == 8 ? new Vector2(640, 225)
            : new Vector2(i < 4 ? 310 : 970, 233 + 122 * (i % 4));

        int Nearby()
        {
            int nearest = -1;
            float range = 112;
            for (int i = 0; i <= 8; i++)
            {
                float distance = Vector2.Distance(player, Station(i));
                if (distance < range) { nearest = i; range = distance; }
            }
            return nearest;
        }

        void Checkpoint()
        {
            Save.parkX = Mathf.RoundToInt(player.x);
            Save.parkY = Mathf.RoundToInt(player.y);
            Save.Save();
        }

        void Interact()
        {
            if (outside) { Investigate(); return; }
            int i = Nearby();
            if (i < 0) return;
            walking = false;
            Checkpoint();
            if (i == 8) mode = Mode.Exchange;
            else if (i == 0 && Simulation.Progress(Save,0) == 0) game.ShowYugiWorld();
            else game.ShowSeriesWorld(i+1);
        }

        void Pause()
        {
            walking = false;
            if (mode == Mode.Story) return;
            if (mode == Mode.Menu) mode = resume;
            else if (mode == Mode.Intro || mode == Mode.Field) { resume = mode; mode = Mode.Menu; }
            else mode = Mode.Field;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8) && (mode == Mode.Field || LocalLibrary.Open))
            {
                walking = false;
                library.Toggle();
                return;
            }
            if (LocalLibrary.Open) return;
            var before = player;
            if (Input.GetKeyDown(KeyCode.Escape)) Pause();
            else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                Advance();
            else if (mode == Mode.Field)
            {
                var axis = new Vector2(Input.GetAxisRaw("Horizontal"), -Input.GetAxisRaw("Vertical"));
                if (axis.sqrMagnitude > 0) walking = false;
                float step = 290 * Time.unscaledDeltaTime;
                player = Bounds(walking ? Vector2.MoveTowards(player, target, step) : player + axis.normalized * step);
                if (player == target) walking = false;
            }
            if (enabled) motion.Step(player - before);
        }
        Texture2D Actor(string id)
        {
            if(!portraits.TryGetValue(id,out var t)) portraits[id]=t=Resources.Load<Texture2D>("Crown/Actors/"+id);
            return t;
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
            if (LocalLibrary.Open || !enabled) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { wordWrap = true, fontStyle = FontStyle.Bold };
                button = new GUIStyle(GUI.skin.button) { fontSize = 18, wordWrap = true };
            }
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,
                (Screen.height-720*scale)/2,0), Quaternion.identity, Vector3.one*scale);
            bool home = Save.invitationLine < Opening.Length;
            GUI.DrawTexture(new Rect(0,0,1280,720), home ? bakery : outside ? backdrop : park);
            Panel(0,0,1280,82);
            Text(home ? "BELLANDI BAKERY" : outside ? "NICO" : "DUEL WORLD",32,8,375,62,28,gold);
            Text(home ? "Opening day" : outside ? Chapter[0] : $"Nico     /     {cleared} of 8 clear     /     {Save.simPoints} DP",
                405,8,480,62,21,ice,true);
            if ((mode == Mode.Intro || mode == Mode.Field) && Btn("Menu   Esc",1050,18,200)) Pause();

            switch (mode)
            {
                case Mode.Intro: Introduction(); break;
                case Mode.Field: if (outside) OutsideField(); else Park(); break;
                case Mode.Exchange: ExchangeUI(); break;

                case Mode.Menu:
                    Panel(390,172,500,390);
                    Text(Save.ReadOnly ? "Protected save" : "Pause",410,193,460,56,26,gold,true);
                    if (Btn("Resume",440,267,400)) Pause();
                    if (!home && Btn("Edit deck   F8",440,328,400)) { Pause(); library.Toggle(); }
                    if (Btn(Save.ReadOnly ? "Return without saving" : "Save and return to title",440,389,400))
                    {
                        if (!Save.ReadOnly) Checkpoint();
                        game.ShowMainMenu();
                    }
                    if (Btn("Quit",440,450,400)) { if (!Save.ReadOnly) Checkpoint(); game.Quit(); }
                    break;
                case Mode.Story:
                case Mode.Challenge: StoryPanel(); break;
            }
            GUI.matrix = matrix;
        }

        void Introduction()
        {
            var line = Opening[Save.invitationLine];
            string[] family = { "bianca", "nico", "gia", "luca" };
            for (int i = 0; i < family.Length; i++)
                Figure(family[i], new Vector2(354 + 190*i, 430), family[i] == line.actor ? 188 : 142);
            if (line.actor == "")
            {
                GUI.color = new Color(1,.94f,.79f);
                GUI.DrawTexture(new Rect(210,150,860,416),Texture2D.whiteTexture);
                GUI.color = Color.white;
                Text(line.name,260,195,760,60,29,ink,true);
                Text(line.text,280,275,720,210,25,ink);
            }
            else
            {
                Panel(40,445,1200,248);
                Figure(line.actor,new Vector2(160,670),192);
                Text(line.name,275,467,876,42,25,gold);
                Text(line.text,275,511,900,104,23,Color.white);
            }
            string action = Save.invitationLine == Opening.Length-1 ? "Go to Duel World" :
                Save.invitationLine == 1 ? "Open letter" : "Next";
            if (Btn(action+"   E",932,626,270)) Advance();
        }

        void Park()
        {
            int near = Nearby();
            for (int i = 0; i <= 8; i++)
            {
                bool shop = i == 8;
                int x = shop ? 500 : i < 4 ? 25 : 975;
                int y = shop ? 100 : 118 + 122*(i%4);
                Panel(x,y,280,105);
                string title = shop ? "CARD SHOP" : $"{i+1:00}    {names[i]}";
                string detail = shop ? "50 DP per card" :
                    hosts[i] + "   " + progress[i] + "/" + Simulation.Length(i);
                Text(title,x+6,y+9,268,44,19,near == i ? gold : Color.white,true);
                Text(near == i ? "E   /   Enter" : detail,x+6,y+54,268,36,17,ice,true);
                if (Event.current.type == EventType.MouseDown && new Rect(x,y,280,105).Contains(Event.current.mousePosition))
                {
                    Event.current.Use();
                    if (near == i) { Interact(); return; }
                    target = Bounds(Station(i));
                    walking = true;
                }
            }
            if (!motion.Draw(player)) Figure("nico",player,116);
            Panel(0,636,1280,84);
            Text("WASD / arrows   Move       E   Interact       F8   Deck",24,648,690,56,19,Color.white);
            if (near >= 0 && Btn(near == 8 ? "Shop" : "Enter machine "+(near+1),714,655,246)) Interact();
            if (Event.current.type == EventType.MouseDown && Event.current.mousePosition.y > 82 &&
                Event.current.mousePosition.y < 636)
            {
                target = Bounds(Event.current.mousePosition);
                walking = true;
            }
        }

        readonly List<string[]> chapters = new List<string[]>();
        readonly int[] progress = new int[Simulation.Machines];
        int cleared;
        int stage, lineIndex;
        bool outside;
        Texture2D backdrop;
        string[] Chapter => chapters[stage];
        string[] lines;
        Action afterLines;
        string Evidence => "outside.found." + stage;
        string Heard => "outside.heard." + stage;
        Vector2 EvidenceSpot => new Vector2(stage%2 == 0 ? 395 : 885, 465);
        Vector2 RivalSpot => new Vector2(stage%2 == 0 ? 855 : 425, 345);

        void RefreshStory()
        {
            walking = false;
            mode = Mode.Field;
            stage = Simulation.OutsideStage(Save);
            outside = false;
            if (Save.invitationLine < Opening.Length) { mode = Mode.Intro; return; }
            if (stage > 0 && !Save.HasFlag("outside.read." + (stage-1)))
            {
                stage--;
                outside = true;
                backdrop = Resources.Load<Texture2D>("Crown/Maps/" + Chapter[1]);
                Speak(Chapter[7], () => {
                    Save.SetFlag("outside.read." + stage);
                    Save.Save();
                    RefreshStory();
                });
                return;
            }
            outside = Simulation.OutsideDue(Save);
            if (!outside) return;
            backdrop = Resources.Load<Texture2D>("Crown/Maps/" + Chapter[1]);
            player = new Vector2(640,560);
            if (Save.HasFlag("outside.retry." + stage))
            {
                Save.ClearFlag("outside.retry." + stage);
                Speak("Nico: Give me a second. I know where I lost it. Let me look at my deck.", () => mode = Mode.Field);
            }
        }

        void OutsideField()
        {
            bool found = Save.HasFlag(Evidence);
            Vector2 spot = found ? RivalSpot : EvidenceSpot;
            Figure(Chapter[3], RivalSpot,150);
            if (!motion.Draw(player)) Figure("nico",player,116);
            Panel(spot.x-135,spot.y-198,270,42);
            Text(found ? Chapter[2] : "Inspect",spot.x-135,spot.y-198,270,42,20,gold,true);
            if (!found)
            {
                Panel(spot.x-24,spot.y-48,48,48);
                Text("?",spot.x-24,spot.y-48,48,48,28,gold,true);
            }
            Panel(0,636,1280,84);
            Text(found ? "Talk to " + Chapter[2] : "Investigate the marked object",
                30,648,520,56,22,ice);
            if (Btn("Deck   F8",615,655,160)) { walking=false; library.Toggle(); }
            if (Btn("Shop",790,655,140)) { walking=false; mode=Mode.Exchange; }
            if (Btn(Vector2.Distance(spot,player)<120 ? "Interact   E" : "Walk over",950,655,295))
            {
                if (Vector2.Distance(spot,player)<120) Investigate();
                else { target=spot+Vector2.up*65; walking=true; }
            }
            if (Event.current.type == EventType.MouseDown && Event.current.mousePosition.y > 82 &&
                Event.current.mousePosition.y < 636)
            {
                target = Bounds(Event.current.mousePosition);
                if (Mathf.Abs(target.x-spot.x)<125 && target.y<spot.y+35)
                    target = spot + new Vector2(0,65);
                walking = true;
            }
        }

        void Investigate()
        {
            walking = false;
            if (Vector2.Distance(player,EvidenceSpot)<120)
            {
                Speak(Chapter[5], () => { Save.SetFlag(Evidence); Save.Save(); mode=Mode.Field; });
                return;
            }
            if (!Save.HasFlag(Evidence) || Vector2.Distance(player,RivalSpot)>=120) return;
            if (Save.HasFlag(Heard)) { mode = Mode.Challenge; return; }
            Speak(Chapter[6], () => {
                Save.SetFlag(Heard);
                Save.Save();
                if (stage == Simulation.Homecoming) FinishOutside(stage,true);
                else mode=Mode.Challenge;
            });
        }

        void Speak(string script, Action done)
        {
            lines = script.Split(';');
            lineIndex = 0;
            afterLines = done;
            mode = Mode.Story;
        }

        void NextLine()
        {
            if (++lineIndex == lines.Length) afterLines();
        }

        void StoryPanel()
        {
            bool duel = mode == Mode.Challenge;
            string text = duel ? Chapter[2] + ": Ready?" : lines[lineIndex];
            int sep = text.IndexOf(": ",StringComparison.Ordinal);
            string who = sep < 0 ? "" : text.Substring(0,sep);
            string actor = who == "Nico" ? "nico" : who == "Mara" ? "chiara" :
                who == "Gia" ? "gia" : who == "Sorn" ? "sorn" : Chapter[3];
            Panel(40,410,1200,280);
            if (sep >= 0) Figure(actor,new Vector2(160,655),192);
            Text(sep < 0 ? Chapter[0] : who,270,431,903,44,24,gold);
            Text(sep < 0 ? text : text.Substring(sep+2),270,475,903,123,23,Color.white);
            if (duel)
            {
                if (Btn("Prepare first",500,615,250)) mode=Mode.Field;
                if (Btn("Duel as Nico",780,615,390)) StartOutside();
            }
            else if (Btn("Next   E",870,615,300)) NextLine();
        }

        void FinishOutside(int index,bool won)
        {
            if (!Simulation.ResolveOutside(Save,index,won)) return;
            Save.Save();
            RefreshStory();
        }

        void StartOutside()
        {
            if (!Simulation.OutsideDue(Save) || !Save.HasFlag(Heard) || stage >= Simulation.Homecoming) return;
            int index = stage;
            var template = rivals[Chapter[4]];
            var opponent = new SacredOpponent {
                id = "outside_" + stage, displayName = Chapter[2], mainDeck = template.mainDeck,
                extraDeck = template.extraDeck, nativeDeck = template.nativeDeck
            };
            Checkpoint();
            game.StartCampaignDuel(opponent, won => {
                if (won) Simulation.ResolveOutside(Save,index,true);
                else Save.SetFlag("outside.retry." + index);
                Save.Save();
                game.ShowDuelWorld();
            }, Chapter[3]);
        }

        public void Shutdown() { enabled = false; }
    }
}
