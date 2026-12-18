using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using NeonHarbor.Overworld;
using UnityEngine;

namespace NeonHarbor.Dialogue
{
    /// <summary>
    /// Dialogue file format (JSON):
    /// { "nodes": { "start": { "speaker": "Ines", "text": "...", "next": "n2",
    ///               "choices": [ { "text": "Browse", "next": "n3", "action": "shop:harbor_stall" } ] } } }
    /// Actions: "shop:&lt;id&gt;", "duel:&lt;opponentId&gt;", "flag:&lt;name&gt;", "give:&lt;cardCode&gt;".
    /// </summary>
    public class DialogueGraph
    {
        public Dictionary<string, Node> nodes = new();
        public static DialogueGraph Parse(string json) => JsonConvert.DeserializeObject<DialogueGraph>(json);

        public class Node
        {
            public string speaker, text, next, action;
            public string requiresFlag;      // node is skipped to "elseNext" if this flag is unset
            public string elseNext;
            public List<Choice> choices;
        }
        public class Choice { public string text, next, action; }
    }

    public class DialogueRunner : MonoBehaviour
    {
        public static DialogueRunner Instance { get; private set; }

        /// <summary>UI subscribes: (speaker, text, choices or null). Call Advance()/Choose(i) in response.</summary>
        public event Action<string, string, IReadOnlyList<string>> Line;
        public event Action Ended;
        public event Action<string> ActionRequested; // e.g. "shop:harbor_stall"

        DialogueGraph _graph;
        DialogueGraph.Node _node;

        void Awake() => Instance = this;

        public void Begin(DialogueGraph g, string start)
        {
            _graph = g;
            GridPlayerController.InputLocked = true;
            Show(start);
        }

        Action _resume; // set while a shop/duel action has the dialogue paused

        void Show(string id)
        {
            if (string.IsNullOrEmpty(id) || !_graph.nodes.TryGetValue(id, out _node)) { End(); return; }
            if (!string.IsNullOrEmpty(_node.requiresFlag) && !SaveData.Current.HasFlag(_node.requiresFlag)) { Show(_node.elseNext); return; }
            if (!string.IsNullOrEmpty(_node.action) && Run(_node.action)) { _resume = EmitLine; return; }
            EmitLine();
        }

        void EmitLine()
        {
            var labels = _node.choices?.ConvertAll(c => c.text);
            Line?.Invoke(_node.speaker, _node.text, labels);
        }

        public void Advance() { if (_resume == null && (_node.choices == null || _node.choices.Count == 0)) Show(_node.next); }

        public void Choose(int i)
        {
            if (_resume != null) return;
            var c = _node.choices[i];
            if (!string.IsNullOrEmpty(c.action) && Run(c.action)) { _resume = () => Show(c.next); return; }
            Show(c.next);
        }

        /// <summary>Call when a shop or duel opened by ActionRequested has finished; the dialogue continues.</summary>
        public void Resume()
        {
            var r = _resume; _resume = null;
            r?.Invoke();
        }

        /// <returns>true if the action opened something that pauses the dialogue (shop, duel).</returns>
        bool Run(string action)
        {
            var parts = action.Split(':', 2);
            switch (parts[0])
            {
                case "flag": SaveData.Current.SetFlag(parts[1]); return false;
                case "give": SaveData.Current.AddCard(uint.Parse(parts[1]), 1); SaveData.Current.Save(); return false;
                default: ActionRequested?.Invoke(action); return true;
            }
        }

        void End()
        {
            GridPlayerController.InputLocked = false;
            Ended?.Invoke();
        }
    }
}
