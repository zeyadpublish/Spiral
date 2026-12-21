using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SNAnnexFix
{
    public static void Run()
    {
        var sb = new StringBuilder();
        AssetDatabase.Refresh();
        var alb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SpiralNightmares/Models/Textures/MR_MossGrown_Albedo.png");
        sb.AppendLine("albedo=" + (alb ? alb.name : "missing"));
        foreach (var path in new[] { "Assets/SpiralNightmares/Models/Maps/Modular/MR_Column_Whole.fbx", "Assets/SpiralNightmares/Models/Maps/Modular/MR_Temple_Stair.fbx" })
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
        {
            if (m.name == "MR_MossGrown" && alb) { m.SetTexture("_BaseMap", alb); m.SetTexture("_MainTex", alb); EditorUtility.SetDirty(m); }
            if (m.name == "MR_HangingMoss")
            {
                m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.5f);
                m.SetFloat("_Cull", 0f); m.renderQueue = 2450; EditorUtility.SetDirty(m);
            }
            sb.AppendLine(path + " " + m.name + " base=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + " clip=" + (m.HasProperty("_AlphaClip") ? m.GetFloat("_AlphaClip") : -1));
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/annex_fix.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
