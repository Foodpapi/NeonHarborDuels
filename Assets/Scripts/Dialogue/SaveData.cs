using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace NeonHarbor
{
    /// <summary>Everything persisted between sessions: money, card collection, deck, story flags.</summary>
    public class SaveData
    {
        public static SaveData Current { get; private set; } = Load();

        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        [JsonIgnore] public bool ReadOnly { get; private set; }
        public int crownStep; // Legacy save compatibility.
        public int invitationLine;
        public int parkX, parkY;
        public string machineMap = "yugi_classroom";
        public int machineX = 20, machineY = 19;
        public class Visit
        {
            public string map;
            public int x, y, episode, scene;
            public int sceneOrder;
            public string beforeFlashback;
            public int beforeX,beforeY;

            // Earlier visits counted a removed line immediately after the walk objective.
            public void UpgradeSceneOrder(int machine, int length)
            {
                if (sceneOrder != 0) return;
                sceneOrder = 1;
                if (scene <= 1 || episode >= length) return;
                for (int i=0; i<7; i++)
                {
                    int at = i == 0 ? (machine == 1 ? 2 : 1) : length*i/7;
                    if (episode == at) { scene--; break; }
                }
            }
        }
        public Dictionary<int,Visit> visits = new();
        public int seriesMachine;
        public string seriesMap = "";
        public int seriesX, seriesY;
        public int simMachine, simPoints;
        public int money = 500;
        public Dictionary<uint, int> collection = new();
        public List<uint> deck = new();
        public HashSet<string> flags = new();

        // Overworld position, so a reload drops the player back where they were.
        public string mapId = "";
        public int posX;
        public int posY;

        /// <summary>Test hook: when set, Save() writes here instead of the player's real save file.</summary>
        public static string PathOverride;

        static string PathOnDisk => string.IsNullOrEmpty(PathOverride)
            ? System.IO.Path.Combine(Application.persistentDataPath, "save.json")
            : PathOverride;

        /// <summary>True when a save file exists on disk (Continue is available).</summary>
        [JsonIgnore] public static bool Exists => File.Exists(PathOnDisk);

        /// <summary>Wipes all progress for a new game and writes it to disk (old file kept as .bak).</summary>
        public void ResetForNewGame()
        {
            version = CurrentVersion;
            ReadOnly = false;
            crownStep = invitationLine = parkX = parkY = 0;
            machineMap = "yugi_classroom";
            machineX = 20;
            machineY = 19;
            visits = new();
            seriesMachine = 0;
            seriesMap = "";
            seriesX = seriesY = 0;
            simMachine = 0;
            simPoints = 0;
            money = 500;
            collection = new Dictionary<uint, int>();
            deck = new List<uint>();
            flags = new HashSet<string>();
            mapId = "";
            posX = 0;
            posY = 0;
            Save();
        }

        public bool HasFlag(string f) => flags.Contains(f);
        public void SetFlag(string f) => flags.Add(f);
        public void ClearFlag(string f) => flags.Remove(f);

        public void AddCard(uint code, int n)
        {
            collection.TryGetValue(code, out var have);
            collection[code] = have + n;
        }

        public bool TrySpend(int amount)
        {
            if (money < amount) return false;
            money -= amount;
            return true;
        }

        public void Save()
        {
            if (ReadOnly) { Debug.LogWarning("Save protected: unsupported or damaged data."); return; }
            string path=PathOnDisk;
            File.WriteAllText(path+".tmp",JsonConvert.SerializeObject(this));
            if (File.Exists(path)) File.Replace(path+".tmp",path,path+".bak");
            else File.Move(path+".tmp",path);
        }

        public static SaveData FromJson(string json)
        {
            var obj=Newtonsoft.Json.Linq.JObject.Parse(json);
            int v=(int?)obj["version"] ?? 0;
            if (v<0 || v>CurrentVersion) throw new InvalidDataException("Unsupported save version "+v);
            var data=obj.ToObject<SaveData>();
            data.collection ??= new Dictionary<uint,int>();
            data.deck ??= new List<uint>();
            data.visits ??= new();
            data.flags ??= new HashSet<string>();
            data.version=CurrentVersion;
            return data;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Keep the normal save object and path intact even when domain reload is off.
        internal static System.Action BeginPlaytest()
        {
            var previous=Current;
            string oldPath=PathOverride;
            bool seed=Exists && !previous.ReadOnly;
            PathOverride=Path.Combine(Application.persistentDataPath,"playtest.json");
            Current=File.Exists(PathOnDisk) ? Load() :
                previous.ReadOnly ? new SaveData() : FromJson(JsonConvert.SerializeObject(previous));
            if(seed && !Exists) Current.Save();
            return () => { Current=previous; PathOverride=oldPath; };
        }
#endif

        static SaveData Load()
        {
            try { if (File.Exists(PathOnDisk)) return FromJson(File.ReadAllText(PathOnDisk)); }
            catch (System.Exception ex) { Debug.LogWarning(ex.Message); return new SaveData { ReadOnly=true }; }
            return new SaveData();
        }
    }
}

