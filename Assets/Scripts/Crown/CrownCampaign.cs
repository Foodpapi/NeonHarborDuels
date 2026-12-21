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
        enum Mode { Intro, Field, Menu, Episode, Exchange, Message, Final }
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
        string message;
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
            LoadMachines();
        }

        void Advance()
        {
            if (mode == Mode.Intro)
            {
                if (++Save.invitationLine == Opening.Length) mode = Mode.Field;
                Save.Save();
            }
            else if (mode == Mode.Field) Interact();
            else if (mode == Mode.Message) mode = Mode.Field;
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
            int i = Nearby();
            if (i < 0) return;
            walking = false;
            Checkpoint();
            if (i == 8) mode = Mode.Exchange;
            else if (i == 0 && !Save.HasFlag("yugi.grandpa")) game.ShowYugiWorld();
            else if (i == 1) game.ShowSeriesWorld(2);   // machine 2: Jaden's walkable GX world
            else SelectMachine(i);
        }

        void Pause()
        {
            walking = false;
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
            GUI.DrawTexture(new Rect(0,0,1280,720), home ? bakery : park);
            Panel(0,0,1280,82);
            Text(home ? "BELLANDI BAKERY" : "DUEL WORLD",32,8,375,62,28,gold);
            Text(home ? "Opening day" : $"Nico     /     {Simulation.Clears(Save)} of 8 clear     /     {Save.simPoints} DP",
                405,8,480,62,21,ice,true);
            if ((mode == Mode.Intro || mode == Mode.Field) && Btn("Menu   Esc",1050,18,200)) Pause();

            switch (mode)
            {
                case Mode.Intro: Introduction(); break;
                case Mode.Field: Park(); break;
                case Mode.Exchange: ExchangeUI(); break;
                case Mode.Episode: EpisodeUI(); break;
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
                case Mode.Message:
                    Panel(160,212,960,300);
                    Text(message,200,225,880,186,22,Color.white,true);
                    if (Btn("Continue   E",490,436,300)) Advance();
                    break;
                case Mode.Final:
                    Panel(220,180,840,360);
                    Figure("sorn", new Vector2(378,445),210);
                    Text("Dr. Sorn",516,222,485,48,28,gold);
                    Text("Eight lives, Nico. Now show me how you play when the only name on the pass is yours.",
                        516,277,480,142,22,Color.white);
                    if (Btn("Duel",516,450,222)) StartFinal();
                    if (Btn("Later",760,450,222)) Pause();
                    break;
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
                    hosts[i] + "   " + Simulation.Progress(Save,i) + "/" + Simulation.Length(i);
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
            if (Simulation.Ready(Save) && Btn(Save.HasFlag("park.sorn") ? "Rematch Sorn" : "Face Sorn",980,655,270))
            {
                walking = false;
                mode = Mode.Final;
            }
            if (Event.current.type == EventType.MouseDown && Event.current.mousePosition.y > 82 &&
                Event.current.mousePosition.y < 636)
            {
                target = Bounds(Event.current.mousePosition);
                walking = true;
            }
        }

        void StartFinal()
        {
            if (!Simulation.Ready(Save)) return;
            Checkpoint();
            var boss = rivals["boss"];
            var opponent = new SacredOpponent {
                id = "park_sorn", displayName = "Dr. Sorn", mainDeck = boss.mainDeck,
                extraDeck = boss.extraDeck, nativeDeck = boss.nativeDeck, winFlag = "park.sorn"
            };
            game.StartCampaignDuel(opponent, won => {
                report = won ? "Sorn lowers her cards. Your guest pass now reads Champion. Time to get home for that rematch with Gia."
                             : "Sorn offers you another round. Your eight clears are safe.";
                game.ShowDuelWorld();
            }, "sorn");
        }

        public void Shutdown() { enabled = false; }
    }
}
