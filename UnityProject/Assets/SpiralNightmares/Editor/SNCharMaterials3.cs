using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SNCharMaterials3
{
    const string Root = "Assets/SpiralNightmares";
    public static void Run()
    {
        var sb = new StringBuilder();
        Tex("Models/Characters/Materials/Ch09_1001_Diffuse.mat", "Timmy_Archer.fbm/Ch09_1001_Diffuse.png", "Timmy_Archer.fbm/Ch09_1001_Normal.png", sb);
        Tex("Models/Characters/Materials/OccupyGuy_diffuse.mat", "Kaya_Tinkerer.fbm/OccupyGuy_diffuse.jpg", "Kaya_Tinkerer.fbm/OccupyGuy_normal.jpg", sb);
        Tex("Models/Characters/Materials/OccupyGuy_FaceAnimMap.mat", "Kaya_Tinkerer.fbm/OccupyGuy_diffuse.jpg", "Kaya_Tinkerer.fbm/OccupyGuy_normal.jpg", sb);
        AssetDatabase.SaveAssets();
        foreach (var pf in new[] { "Timmy_Archer", "Kaya_Tinkerer" })
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Root + "/Models/Characters/" + pf + ".fbx");
            sb.AppendLine(pf + " materialName=" + imp.materialName + " search=" + imp.materialSearch + " location=" + imp.materialLocation);
            foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + pf + ".prefab").GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    sb.AppendLine("  prefab " + r.name + " mat=" + (m ? m.name : "null") + " base=" + (m && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none"));
        }
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/char_materials3.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static void Tex(string mat, string diffuse, string normal, StringBuilder sb)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Root + "/" + mat);
        var d = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/Characters/" + diffuse);
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/Characters/" + normal);
        if (!m) { sb.AppendLine("missing " + mat); return; }
        if (d) { m.SetTexture("_BaseMap", d); m.SetTexture("_MainTex", d); }
        if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m);
        sb.AppendLine(mat + " base=" + (m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + " shader=" + m.shader.name);
    }
}
