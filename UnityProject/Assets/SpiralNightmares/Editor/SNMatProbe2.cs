using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SNMatProbe2
{
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (var pf in new[] { "Assets/SpiralNightmares/Models/Characters/Timmy_Archer.fbx", "Assets/SpiralNightmares/Models/Characters/Kaya_Tinkerer.fbx", "Assets/SpiralNightmares/Prefabs/Timmy_Archer.prefab", "Assets/SpiralNightmares/Prefabs/Kaya_Tinkerer.prefab" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(pf);
            var imp = AssetImporter.GetAtPath(pf) as ModelImporter;
            if (imp != null) foreach (var kv in imp.GetExternalObjectMap()) sb.Append("  remap ").Append(kv.Key.name).Append(" -> ").Append(kv.Value ? kv.Value.name : "null").Append("\n");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    sb.Append(pf).Append(" | ").Append(r.name).Append(" | ").Append(m ? m.name + " base=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + " path=" + AssetDatabase.GetAssetPath(m) : "null").Append("\n");
        }
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath("Assets/SpiralNightmares/Models/Characters/Timmy_Archer.fbx")) sb.Append("sub ").Append(m.GetType().Name).Append(" ").Append(m.name).Append("\n");
        // annex materials
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/SpiralNightmares/Models/Maps" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            sb.Append("mapmat ").Append(p).Append(" base=").Append(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none").Append("\n");
        }
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/mat2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
