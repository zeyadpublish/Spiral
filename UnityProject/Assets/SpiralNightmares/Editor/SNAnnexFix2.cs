using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SNAnnexFix2
{
    public static void Run()
    {
        var sb = new StringBuilder();
        AssetDatabase.Refresh();
        var alb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SpiralNightmares/Models/Textures/MR_MossGrown_Albedo.png");
        foreach (var path in new[] { "Assets/SpiralNightmares/Models/Maps/Modular/MR_Column_Whole.fbx", "Assets/SpiralNightmares/Models/Maps/Modular/MR_Temple_Stair.fbx" })
        {
            var mats = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
            foreach (var m in mats)
            {
                var mp = AssetDatabase.GetAssetPath(m);
                sb.Append(path).Append(" ").Append(m.name).Append(" asset=").Append(mp);
                if (m.name == "MR_MossGrown" && alb) { m.SetTexture("_BaseMap", alb); m.SetTexture("_MainTex", alb); }
                if (m.name == "MR_HangingMoss")
                {
                    m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.5f);
                    m.SetFloat("_Cull", 0f); m.renderQueue = 2450;
                }
                EditorUtility.SetDirty(m);
                sb.Append(" base=").Append(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none").Append(" clip=").Append(m.HasProperty("_AlphaClip") ? m.GetFloat("_AlphaClip") : -1).Append("\n");
            }
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/annex_fix2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
