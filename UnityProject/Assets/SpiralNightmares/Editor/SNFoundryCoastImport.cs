// Imports the packs prepared for the Chapter 5 Foundry and Chapter 6 Coast test scenes and builds URP Lit materials.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class SNFoundryCoastImport
{
    const string O = "Assets/SpiralNightmares/Models/OtherMaps";
    static readonly string[] Packs = { "OGAIndustrial", "Facade", "Warehouse", "Village", "Pier", "KenneyCoast", "PolyHaven" };

    static string Norm(string s) => s.ToLower().Replace(" (instance)", "").Trim();

    static string pack0 = "";
    static string FindTex(List<string> texes, string mn)
    {
        string key = Norm(mn);
        if (pack0 == "KenneyCoast")
        {
            string want = key == "stones" ? "textures/cobblestone.png" : key == "bricks" ? "textures/cobblestonealternative.png" : key == "water" ? "textures/water.png" : "colormap.png";
            var kt = texes.FirstOrDefault(x => Norm(x).EndsWith(want));
            if (kt != null) return kt;
        }
        // exact stem
        var t = texes.FirstOrDefault(x => Norm(Path.GetFileNameWithoutExtension(x)) == key);
        if (t != null) return t;
        // stem without _diff
        t = texes.FirstOrDefault(x => { var s = Norm(Path.GetFileNameWithoutExtension(x)); return s == key + "_diff" || s == key + "_basecolor" || s.StartsWith(key + "_diff"); });
        if (t != null) return t;
        // MI_Plaster -> T_Plaster_BaseColor
        if (key.StartsWith("mi_"))
        {
            string k2 = key.Substring(3);
            t = texes.FirstOrDefault(x => Norm(Path.GetFileNameWithoutExtension(x)) == "t_" + k2 + "_basecolor");
            if (t != null) return t;
        }
        if (key == "colormap" || key == "stones" || key == "bricks" || key == "water" || key.StartsWith("diffuse"))
        {
            t = texes.FirstOrDefault(x => Norm(Path.GetFileName(x)).Contains("colormap"));
            if (t != null) return t;
        }
        if (key.Contains("palette")) { t = texes.FirstOrDefault(x => Norm(x).Contains("palette")); if (t != null) return t; }
        return null;
    }

    public static void Run()
    {
        AssetDatabase.Refresh();
        var log = new System.Text.StringBuilder();
        foreach (var pack in Packs)
        {
            pack0 = pack;
            string dir = O + "/" + pack;
            if (!Directory.Exists(dir)) continue;
            string matDir = dir + "/Materials";
            Directory.CreateDirectory(matDir);
            var texes = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                .Where(p => { var e = Path.GetExtension(p).ToLower(); return e == ".png" || e == ".jpg" || e == ".jpeg"; })
                .Select(p => p.Replace('\\', '/')).ToList();
            // palette textures: disable mipmaps (palette bleeding lesson from candy)
            foreach (var tp in texes.Where(x => Norm(x).Contains("palette") || Norm(x).Contains("colormap")))
            {
                var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                if (ti != null && (ti.mipmapEnabled || ti.filterMode != FilterMode.Point)) { ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point; ti.SaveAndReimport(); }
            }
            foreach (var f in Directory.GetFiles(dir, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(f);
                if (!go) { log.AppendLine("LOADFAIL " + f); continue; }
                var rends = go.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "Cube" && !r.name.StartsWith("UCX")).ToList();
                var b = new Bounds(); bool first = true;
                foreach (var r in rends) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                var mats = rends.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
                var info = new List<string>();
                foreach (var m in mats)
                {
                    string mn = m.name;
                    if (mn == "Material" || mn == "Dots Stroke") continue;
                    Texture srcTex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                    string texPath = srcTex ? AssetDatabase.GetAssetPath(srcTex) : null;
                    if (string.IsNullOrEmpty(texPath)) texPath = FindTex(texes, mn);
                    string mp = matDir + "/" + mn.Replace('/', '_') + ".mat";
                    var um = AssetDatabase.LoadAssetAtPath<Material>(mp);
                    if (!um) { um = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(um, mp); }
                    if (texPath != null) um.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
                    um.SetColor("_BaseColor", texPath != null ? Color.white : col);
                    um.SetFloat("_Smoothness", 0.12f);
                    EditorUtility.SetDirty(um);
                    info.Add(mn + "->" + (texPath != null ? Path.GetFileName(texPath) : "NOTEX" + col));
                }
                log.AppendLine($"MODEL {pack}/{Path.GetFileName(f)} size={b.size} min={b.min} mats=[{string.Join("; ", info)}]");
            }
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/fc/import_fc.txt", log.ToString());
        Debug.Log("SNFoundryCoastImport done");
        EditorApplication.Exit(0);
    }
}
