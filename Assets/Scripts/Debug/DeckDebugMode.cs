using UnityEngine;
using NeonHarbor.Crown;
using NeonHarbor.Duel;
using NeonHarborDuels.Bootstrap;

namespace NeonHarbor.DebugTools
{
    // MainDebug only. Start before the bootstrapper reads save availability.
    [DefaultExecutionOrder(-1000)]
    public sealed class DeckDebugMode : MonoBehaviour
    {
        void OnEnable()
        {
            DeckDebugAccess.Enabled=true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            restoreSave=SaveData.BeginPlaytest();
            ActiveDuel=null;
            autoWin=false;
            Debug.Log("MainDebug   F10 playtest panel   F9 win   F6/F7 previous/next episode");
#endif
        }

        void OnDisable()
        {
            DeckDebugAccess.Enabled=false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ActiveDuel=null;
            restoreSave?.Invoke();
            restoreSave=null;
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static Sacred.SacredDuelScreen ActiveDuel;
        System.Action restoreSave;
        DuelDebugView native;
        bool open,autoWin,winRequested;
        int machine=1,queued;
        string input="1",message="";
        int Limit => Simulation.Length(machine-1);
        bool InDuel => ActiveDuel!=null || (native!=null && native.IsRunning);

        void SyncSelection()
        {
            var save=SaveData.Current;
            machine=Mathf.Clamp(save.seriesMachine,1,Simulation.Machines);
            input=Mathf.Min(Limit,Simulation.Progress(save,machine-1)+1).ToString();
            message="";
        }

        void Toggle()
        {
            open=!open;
            if(open) SyncSelection();
        }

        void Update()
        {
            if(native==null) native=FindObjectOfType<DuelDebugView>();
            if(Input.GetKeyDown(KeyCode.F10)) Toggle();
            bool win=winRequested || Input.GetKeyDown(KeyCode.F9);
            winRequested=false;
            if(InDuel)
            {
                queued=0;
                if(autoWin || win)
                {
                    if(ActiveDuel!=null) ActiveDuel.WinForPlaytest();
                    else native.WinForPlaytest();
                }
                return;
            }
            int step=Input.GetKeyDown(KeyCode.F6)?-1:Input.GetKeyDown(KeyCode.F7)?1:0;
            if(step!=0)
            {
                SyncSelection();
                queued=int.Parse(input)+step;
                if(queued<1 || queued>Limit){queued=0;return;}
            }
            if(queued==0) return;
            int target=queued;
            queued=0;
            var game=GameBootstrapper.Instance;
            if(game!=null && game.JumpForPlaytest(machine,target))
            {
                open=false;
                input=target.ToString();
            }
            else message="Cannot load episode. Check the script and save.";
        }

        void OnGUI()
        {
            int depth=GUI.depth;
            GUI.depth=-100;
            float w=Mathf.Min(356,Screen.width-12);
            if(!open)
            {
                if(GUI.Button(new Rect(Screen.width-188,4,184,25),
                    autoWin?"F10   AUTO-WIN ON":"F10   Playtest tools")) Toggle();
                GUI.depth=depth;
                return;
            }
            GUILayout.BeginArea(new Rect(Screen.width-w-6,6,w,290),GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("PLAYTEST   /   playtest.json");
            if(GUILayout.Button("Close   F10")) open=false;
            GUILayout.EndHorizontal();
            autoWin=GUILayout.Toggle(autoWin,"Auto-win every duel");
            bool enabledBefore=GUI.enabled;
            GUI.enabled=InDuel;
            if(GUILayout.Button("Win current duel   F9",GUILayout.Height(30))) winRequested=true;
            GUI.enabled=!InDuel;
            GUILayout.Space(5);
            GUILayout.Label("Machine");
            int selected=GUILayout.SelectionGrid(machine-1,new[]{"1","2","3","4","5","6","7","8"},8)+1;
            if(machine!=selected)
            {
                machine=selected;
                input=Mathf.Min(Limit,Simulation.Progress(SaveData.Current,machine-1)+1).ToString();
                message="";
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Episode");
            input=GUILayout.TextField(input,3,GUILayout.Width(65));
            GUILayout.Label("/ "+Limit);
            bool valid=int.TryParse(input,out int ep) && ep>=1 && ep<=Limit;
            GUI.enabled=!InDuel && valid;
            if(GUILayout.Button("Start episode")) queued=ep;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUI.enabled=!InDuel && valid && ep>1;
            if(GUILayout.Button("Previous   F6")) queued=ep-1;
            GUI.enabled=!InDuel && valid && ep<Limit;
            if(GUILayout.Button("Next   F7")) queued=ep+1;
            GUI.enabled=enabledBefore;
            GUILayout.EndHorizontal();
            GUILayout.Label(InDuel?"Finish this duel before jumping.":!valid?"Choose episode 1 to "+Limit:
                message.Length>0?message:"Jump resets this machine to the selected episode.");
            GUILayout.EndArea();
            GUI.depth=depth;
        }
#endif
    }
}
