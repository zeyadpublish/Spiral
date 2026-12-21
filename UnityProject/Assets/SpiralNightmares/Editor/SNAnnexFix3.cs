using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SNAnnexFix3
{
    const string MatDir = "Assets/SpiralNightmares/Materials";
    public static void Run()
    {
        var sb = new StringBuilder();
        AssetDatabase.Refresh();
        Directory.CreateDirectory(MatDir);
        var alb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SpiralNightmares/Models/Textures/MR_MossGrown_Albedo.png");
        foreach (var path in new[] { "Assets/SpiralNightmares/Models/Maps/Modular/MR_Column_Whole.fbx", "Assets/SpiralNightmares/Models/Maps/Modular/MR_Temple_Stair.fbx" })
        {
            var stem = Path.GetFileNameWithoutExtension(path);
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            var mats = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
            foreach (var src in mats)
            {
                if (src.name != "MR_MossGrown" && src.name != "MR_HangingMoss") continue;
                var matPath = MatDir + "/" + stem + "_" + src.name + ".mat";
                var ext = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (ext == null) { ext = new Material(src); AssetDatabase.CreateAsset(ext, matPath); }
                if (src.name == "MR_MossGrown" && alb) { ext.SetTexture("_BaseMap", alb); ext.SetTexture("_MainTex", alb); }
                if (src.name == "MR_HangingMoss")
                {
                    ext.SetFloat("_AlphaClip", 1f); ext.EnableKeyword("_ALPHATEST_ON"); ext.SetFloat("_Cutoff", 0.5f);
                    ext.SetFloat("_Cull", 0f); ext.renderQueue = 2450;
                }
                EditorUtility.SetDirty(ext);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), ext);
                sb.AppendLine(stem + " " + src.name + " -> " + matPath);
            }
            AssetDatabase.SaveAssets();
            imp.SaveAndReimport();
        }
        foreach (var path in new[] { "Assets/SpiralNightmares/Models/Maps/Modular/MR_Column_Whole.fbx", "Assets/SpiralNightmares/Models/Maps/Modular/MR_Temple_Stair.fbx" })
            foreach (var m in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct())
                sb.AppendLine("  check " + Path.GetFileName(path) + " " + m.name + " asset=" + AssetDatabase.GetAssetPath(m) + " base=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + " clip=" + m.GetFloat("_AlphaClip"));
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/annex_fix3.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
