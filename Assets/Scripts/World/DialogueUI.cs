using System.Collections.Generic;
using NeonHarbor.Dialogue;
using UnityEngine;

namespace NeonHarbor.World
{
    /// <summary>Bottom-of-screen dialogue box (immediate-mode GUI). Replace with uGUI/UI Toolkit when art exists.</summary>
    public class DialogueUI : MonoBehaviour
    {
        DialogueRunner _runner;
        string _speaker, _text; IReadOnlyList<string> _choices;
        bool _visible;

        void Start()
        {
            _runner = GetComponent<DialogueRunner>();
            _runner.Line += (speaker, text, choices) => { _speaker = speaker; _text = text; _choices = choices; _visible = true; };
            _runner.Ended += () => _visible = false;
            _runner.ActionRequested += _ => _visible = false;   // shop/duel screens take over
        }

        void OnGUI()
        {
            if (!_visible) return;
            float h = 140 + (_choices?.Count ?? 0) * 30;
            GUILayout.BeginArea(new Rect(40, Screen.height - h - 20, Screen.width - 80, h), GUI.skin.box);
            GUILayout.Label($"<b>{_speaker}</b>");
            GUILayout.Label(_text);
            GUILayout.FlexibleSpace();
            if (_choices != null && _choices.Count > 0)
            {
                for (int i = 0; i < _choices.Count; i++)
                    if (GUILayout.Button(_choices[i])) { _visible = false; _runner.Choose(i); break; }
            }
            else if (GUILayout.Button("Next")) { _visible = false; _runner.Advance(); }
            GUILayout.EndArea();
        }
    }
}
