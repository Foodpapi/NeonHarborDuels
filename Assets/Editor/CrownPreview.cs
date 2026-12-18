using UnityEngine;
using UnityEditor;
using System;

public class CrownPreview : EditorWindow
{
    string[] lines;
    int index;
    bool kept;
    [MenuItem("Neon Harbor/Crown of Memory")]
    static void Open() => GetWindow<CrownPreview>("Crown of Memory");
    void OnEnable()
    {
        minSize = new Vector2(500,440);
        var data = Resources.Load<TextAsset>("Crown/Story");
        if (data != null) lines = data.text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    }
    void OnGUI()
    {
        if (lines == null || lines.Length == 0) { GUILayout.Label("Missing Crown/Story"); return; }
        index = Mathf.Clamp(index,0,lines.Length-1);
        var row = lines[index].Split('|');
        EditorGUI.DrawRect(new Rect(0,0,position.width,position.height),new Color(.04f,.075f,.14f));
        GUILayout.BeginArea(new Rect(22,16,position.width-44,position.height-32));
        var label = new GUIStyle(EditorStyles.boldLabel) {fontSize=16,wordWrap=true};
        label.normal.textColor = new Color(.45f,.92f,.94f);
        GUILayout.Label(row[0],label);
        var art=Resources.Load<Texture2D>("Crown/Actors/"+(kept?"nico":row[1]));
        var box=GUILayoutUtility.GetRect(160,176,GUILayout.ExpandWidth(true));
        if (art) GUI.DrawTexture(box,art,ScaleMode.ScaleToFit,true);
        label.normal.textColor = new Color(1,.77f,.38f);
        GUILayout.Label(kept?"Nico • Concordance administrator":row[2],label);
        label.normal.textColor=Color.white;
        label.fontStyle=FontStyle.Normal;
        GUILayout.Label(kept?"Mom asks me to open the door. I say yes. She waits. I have to keep saying yes, every second, for the rest of her life.":row[3],label);
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("Back")){if(!kept) index--; kept=false;}
        if(row.Length>4)
        {
            if(!kept && GUILayout.Button("Keep her card")) kept=true;
            if(GUILayout.Button("Return her card")){kept=false;index++;}
        }
        else if(GUILayout.Button(index==lines.Length-1?"Restart":"Next")) index=(index+1)%lines.Length;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }
}
