// Hospital F07 (CGTrader free pack picked by Zeyad) - import and URP material setup for the Chapter 4 test scene.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class SNHospitalImport
{
    public const string Dir = "Assets/SpiralNightmares/Models/HospitalF07";
    public const string MeshDir = Dir + "/Meshes";
    public const string TexDir = Dir + "/textures";
    public const string MatDir = Dir + "/Materials";
    const string LogPath = "/workspace/spiral-nightmares/_hosp/import.txt";
    static StringBuilder log;

    public static void Run()
    {
        log = new StringBuilder();
        Directory.CreateDirectory(MatDir);
        AssetDatabase.Refresh();
        var paths = Directory.GetFiles(MeshDir, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToList();
        foreach (var p in paths)
        {
            var mi = AssetImporter.GetAtPath(p) as ModelImporter;
            if (mi == null) continue;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.isReadable = true;
            mi.SaveAndReimport();
        }
        foreach (var t in Directory.GetFiles(TexDir).Where(f => f.EndsWith(".png") || f.EndsWith(".jpg")))
        {
            var tp = t.Replace('\\', '/');
            var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
            if (ti == null) continue;
            bool d = false;
            if (tp.Contains("_Normal") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; d = true; }
            if (tp.Contains("_ORM") && ti.sRGBTexture) { ti.sRGBTexture = false; d = true; }
            if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; d = true; }
            if (d) ti.SaveAndReimport();
        }
        foreach (var p in paths) Setup(p);
        AssetDatabase.SaveAssets();
        File.WriteAllText(LogPath, log.ToString());
        Debug.Log("[SNHospitalImport] done " + paths.Count);
        EditorApplication.Exit(0);
    }

    static Texture2D Tex(string name)
    {
        foreach (var ext in new[] { ".png", ".jpg" })
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + name + ext);
            if (t) return t;
        }
        return null;
    }

    static void Setup(string path)
    {
        string model = Path.GetFileNameWithoutExtension(path);
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!go) { log.AppendLine("no go " + path); return; }
        var rends = go.GetComponentsInChildren<Renderer>(true);
        var b = new Bounds(); bool first = true;
        foreach (var r in rends) { if (r.name.StartsWith("UCX_")) continue; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        var sb = new StringBuilder();
        sb.Append(model).Append(" size=").Append(b.size.ToString("F2")).Append(" min=").Append(b.min.ToString("F2")).Append(" max=").Append(b.max.ToString("F2")).Append(" rot=").Append(go.transform.localEulerAngles.ToString("F0")).Append(" scale=").Append(go.transform.localScale.ToString("F3"));
        foreach (var r in rends)
        {
            foreach (var m in r.sharedMaterials)
            {
                if (!m) { sb.Append(" | NULLMAT"); continue; }
                string mn = m.name;
                string key = mn.Replace("MI_", "T_SM_").Replace(" (Instance)", "");
                var bc = Tex(key + "_BaseColor");
                if (!bc && mn.Contains("Glass")) bc = Tex("T_F07_Glass_Dirty_BaseColor");
                string ext = MatDir + "/" + mn.Replace(" (Instance)", "") + ".mat";
                var target = AssetDatabase.LoadAssetAtPath<Material>(ext);
                if (target == null)
                {
                    target = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    if (bc) { target.SetTexture("_BaseMap", bc); target.SetColor("_BaseColor", Color.white); }
                    var nm = Tex(key + "_Normal");
                    if (nm) { target.SetTexture("_BumpMap", nm); target.EnableKeyword("_NORMALMAP"); }
                    target.SetFloat("_Smoothness", 0.25f);
                    bool glass = mn.Contains("Glass");
                    bool decal = model.Contains("Decal") || mn.Contains("Decal");
                    if (glass || decal) SNCh1Import.MakeTransparent(target, glass ? new Color(0.55f, 0.65f, 0.65f, 0.45f) : Color.white);
                    AssetDatabase.CreateAsset(target, ext);
                }
                sb.Append(" | ").Append(mn).Append(bc ? "[tex]" : "[NOTEX]");
            }
        }
        log.AppendLine(sb.ToString());
    }
}
