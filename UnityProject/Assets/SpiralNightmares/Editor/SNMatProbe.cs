using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SNMatProbe
{
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (var pf in new[] { "Assets/SpiralNightmares/Models/Characters/Timmy_Archer.fbx", "Assets/SpiralNightmares/Models/Characters/Kaya_Tinkerer.fbx", "Assets/SpiralNightmares/Prefabs/Timmy_Archer.prefab", "Assets/SpiralNightmares/Prefabs/Kaya_Tinkerer.prefab" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(pf);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    sb.Append(pf).Append(" | ").Append(r.name).Append(" | ").Append(m ? m.name + " shader=" + m.shader.name + " base=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + " color=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-") + " path=" + AssetDatabase.GetAssetPath(m) : "null").Append("\n");
        }
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/mat.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
