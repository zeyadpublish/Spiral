// Chapter 1 Act 1 - import settings and material fixups for the Chapter 1 models.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class SNCh1Import
{
    public const string Dir = "Assets/SpiralNightmares/Models/Chapter1";
    public const string MatDir = Dir + "/Materials";
    static StringBuilder log;

    [MenuItem("Spiral Nightmares/Chapter1/Import Models")]
    public static void Run()
    {
        log = new StringBuilder();
        Directory.CreateDirectory(MatDir);
        AssetDatabase.Refresh();
        var paths = Directory.GetFiles(Dir, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToList();
        foreach (var p in paths)
        {
            var mi = AssetImporter.GetAtPath(p) as ModelImporter;
            if (mi == null) continue;
            bool dirty = false;
            if (!mi.bakeAxisConversion) { mi.bakeAxisConversion = true; dirty = true; }
            if (!mi.isReadable) { mi.isReadable = true; dirty = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; dirty = true; }
            if (dirty) mi.SaveAndReimport();
        }
        foreach (var p in paths) FixMaterials(p);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("/workspace/spiral-nightmares/_ch1/logs");
        File.WriteAllText("/workspace/spiral-nightmares/_ch1/logs/import.txt", log.ToString());
        Debug.Log("[SNCh1Import] done " + paths.Count);
    }

    static Texture2D FindTex(string modelName, string matName, string kind)
    {
        // kind: BaseMap / Normal etc. Search textures named model__<mat>_<kind> or model__*.png
        var files = Directory.GetFiles(Dir + "/Textures", modelName + "__*.png").Select(f => f.Replace('\\', '/')).ToList();
        string mn = matName.ToLowerInvariant();
        var c = files.Where(f => Path.GetFileName(f).ToLowerInvariant().Contains(mn) && Path.GetFileName(f).Contains(kind)).ToList();
        if (c.Count > 0) return AssetDatabase.LoadAssetAtPath<Texture2D>(c[0]);
        return null;
    }

    static void FixMaterials(string path)
    {
        string model = Path.GetFileNameWithoutExtension(path);
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!go) { log.AppendLine("no go " + path); return; }
        var rends = go.GetComponentsInChildren<Renderer>(true);
        var b = rends.Length > 0 ? rends[0].bounds : new Bounds();
        foreach (var r in rends) b.Encapsulate(r.bounds);
        var sb = new StringBuilder();
        sb.Append(model).Append(" size=").Append(b.size.ToString("F2")).Append(" min=").Append(b.min.ToString("F2")).Append(" max=").Append(b.max.ToString("F2"));
        foreach (var r in rends)
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m) continue;
                string mn = m.name;
                Texture baseTex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                sb.Append(" | ").Append(mn).Append(baseTex ? "[tex]" : "[notex]").Append(col.ToString("F2"));
                string ext = MatDir + "/" + model + "__" + mn + ".mat";
                Material target = AssetDatabase.LoadAssetAtPath<Material>(ext);
                bool water = mn.ToLowerInvariant().Contains("water");
                bool glass = mn.ToLowerInvariant() == "glass";
                if (target == null && (baseTex == null || water || glass))
                {
                    target = new Material(m);
                    if (baseTex == null && !water)
                    {
                        var t = FindTex(model, mn, "BaseMap") ?? FindTex(model, mn, "diffuse") ?? FindTex(model, mn, "albedo");
                        if (t == null)
                        {
                            var files = Directory.GetFiles(Dir + "/Textures", model + "__*.png").Where(f => !f.Contains("Normal") && !f.Contains("normal")).ToList();
                            if (files.Count == 1 || (files.Count > 1 && !model.StartsWith("OG_") && !model.StartsWith("TQ_"))) t = AssetDatabase.LoadAssetAtPath<Texture2D>(files[0].Replace('\\', '/'));
                        }
                        if (t) { target.SetTexture("_BaseMap", t); target.SetColor("_BaseColor", Color.white); sb.Append("->assigned ").Append(t.name); }
                    }
                    if (water)
                    {
                        MakeTransparent(target, new Color(0.10f, 0.28f, 0.32f, 0.62f));
                        sb.Append("->water transparent");
                    }
                    if (glass)
                    {
                        MakeTransparent(target, new Color(0.62f, 0.80f, 0.84f, 0.28f));
                        sb.Append("->glass transparent");
                    }
                    AssetDatabase.CreateAsset(target, ext);
                }
                if (target != null) { mats[i] = target; changed = true; }
            }
            if (changed) r.sharedMaterials = mats;
        }
        log.AppendLine(sb.ToString());
    }

    public static void MakeTransparent(Material m, Color c)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.85f);
    }
}
