// Persist character textures: extract embedded FBX materials to .mat assets, assign the downloaded Mixamo textures, remap the FBX.
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class SNCharMaterials
{
    const string Root = "Assets/SpiralNightmares";

    [MenuItem("Spiral Nightmares/Phase1/Extract Character Materials")]
    public static void Run()
    {
        var sb = new StringBuilder();
        Directory.CreateDirectory(Root + "/Materials");
        Do("Timmy_Archer", "Timmy_Archer.fbm/Ch09_1001_Diffuse.png", "Timmy_Archer.fbm/Ch09_1001_Normal.png", sb);
        Do("Kaya_Tinkerer", "Kaya_Tinkerer.fbm/OccupyGuy_diffuse.jpg", "Kaya_Tinkerer.fbm/OccupyGuy_normal.jpg", sb);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/char_materials.txt", sb.ToString());
        Debug.Log("[SNCharMaterials]\n" + sb);
    }

    static void Do(string ch, string diffuse, string normal, StringBuilder sb)
    {
        var fbx = Root + "/Models/Characters/" + ch + ".fbx";
        var dir = Root + "/Models/Characters/";
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + diffuse);
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + normal);
        var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().ToList())
        {
            var matPath = Root + "/Materials/" + ch + "_" + m.name + ".mat";
            var ext = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (ext == null)
            {
                ext = new Material(m);
                AssetDatabase.CreateAsset(ext, matPath);
            }
            if (diff) { ext.SetTexture("_BaseMap", diff); ext.SetTexture("_MainTex", diff); }
            if (nrm) { ext.SetTexture("_BumpMap", nrm); ext.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(ext);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), ext);
            sb.AppendLine(ch + " " + m.name + " -> " + matPath);
        }
        imp.materialLocation = ModelImporterMaterialLocation.External;
        imp.SaveAndReimport();
        foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                sb.AppendLine("  check " + r.name + " mat=" + (m ? m.name : "null") + " base=" + (m && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + " asset=" + (m ? AssetDatabase.GetAssetPath(m) : "-"));
    }
}
