using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SNCharMaterials2
{
    const string Root = "Assets/SpiralNightmares";
    public static void Run()
    {
        var sb = new StringBuilder();
        Fix("Timmy_Archer", "Timmy_Archer.fbm/Ch09_1001_Diffuse.png", "Timmy_Archer.fbm/Ch09_1001_Normal.png", sb);
        Fix("Kaya_Tinkerer", "Kaya_Tinkerer.fbm/OccupyGuy_diffuse.jpg", "Kaya_Tinkerer.fbm/OccupyGuy_normal.jpg", sb);
        AssetDatabase.SaveAssets();
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/char_materials2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static void Fix(string ch, string diffuse, string normal, StringBuilder sb)
    {
        var fbx = Root + "/Models/Characters/" + ch + ".fbx";
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/Characters/" + diffuse);
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/Characters/" + normal);
        var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        var names = AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct().ToList();
        foreach (var kv in imp.GetExternalObjectMap().ToList())
        {
            var target = kv.Value as Material;
            if (target == null) continue;
            if (diff) { target.SetTexture("_BaseMap", diff); target.SetTexture("_MainTex", diff); }
            if (nrm) { target.SetTexture("_BumpMap", nrm); target.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(target);
            foreach (var n in names) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), target);
            sb.AppendLine(ch + " remap names [" + string.Join(",", names) + "] -> " + target.name);
        }
        // Kaya face materials: map face renderers to body texture too (done via names above, all names -> body mat if single remap)
        imp.SaveAndReimport();
        foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                sb.AppendLine("  check " + r.name + " mat=" + (m ? m.name : "null") + " base=" + (m && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none"));
    }
}
