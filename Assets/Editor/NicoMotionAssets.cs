using NeonHarbor.Crown;
using UnityEditor;
using UnityEngine;

public static class NicoMotionAssets
{
    // Optional editable copies. The runtime creates identical clips when absent.
    [MenuItem("Neon Harbor/Create Nico Animation Clips")]
    static void Create()
    {
        const string root="Assets/Resources/Crown";
        if (!AssetDatabase.IsValidFolder(root+"/NicoMotion"))
            AssetDatabase.CreateFolder(root,"NicoMotion");
        for (int i=0;i<8;i++)
        {
            string path=root+"/NicoMotion/"+NicoWalk.ClipName(i)+".anim";
            if (!AssetDatabase.LoadMainAssetAtPath(path))
                AssetDatabase.CreateAsset(NicoWalk.MakeClip(i),path);
        }
        AssetDatabase.SaveAssets();
        Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(root+"/NicoMotion");
    }
}
