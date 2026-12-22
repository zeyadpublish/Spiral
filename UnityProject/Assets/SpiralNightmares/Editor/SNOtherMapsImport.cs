// Imports the free packs used by the Chapter 2 / Chapter 3 / Chapter 6 test scenes and builds URP materials.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class SNOtherMapsImport
{
    public const string O = "Assets/SpiralNightmares/Models/OtherMaps";

    public static void Run()
    {
        AssetDatabase.Refresh();
        var log = new System.Text.StringBuilder();
        foreach (var dir in Directory.GetDirectories(O))
        {
            string pack = Path.GetFileName(dir);
            string matDir = dir + "/Materials";
            Directory.CreateDirectory(matDir);
            var texes = Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).ToList();
            foreach (var f in Directory.GetFiles(dir, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(f);
                if (!go) { log.AppendLine("LOADFAIL " + f); continue; }
                var rends = go.GetComponentsInChildren<Renderer>(true);
                var b = new Bounds(); bool first = true;
                foreach (var r in rends) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                var mats = rends.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
                var info = new List<string>();
                foreach (var m in mats)
                {
                    string mn = m.name;
                    Texture srcTex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                    string texPath = srcTex ? AssetDatabase.GetAssetPath(srcTex) : null;
                    if (string.IsNullOrEmpty(texPath) || !texPath.EndsWith(".png"))
                    {
                        string key = mn.ToLower().Replace(" (instance)", "");
                        texPath = texes.FirstOrDefault(t => Path.GetFileNameWithoutExtension(t).ToLower() == key);
                        if (texPath == null && pack == "KenneyCastle") texPath = texes.FirstOrDefault(t => t.Contains("colormap"));
                        if (texPath == null && pack == "MillFloor")
                        {
                            var parts = mn.Split('_');
                            if (parts.Length >= 4) texPath = texes.FirstOrDefault(t => Path.GetFileName(t).StartsWith("B07-" + parts[3] + "_" + parts[2] + "_basecolor"));
                        }
                        if (texPath == null && (pack == "Candy" || pack == "CartoonFactory" || pack == "Park")) texPath = texes.FirstOrDefault(t => t.Contains("palette"));
                    }
                    string mp = matDir + "/" + mn.Replace('/', '_') + ".mat";
                    var um = AssetDatabase.LoadAssetAtPath<Material>(mp);
                    if (!um) { um = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(um, mp); }
                    if (texPath != null) um.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
                    um.SetColor("_BaseColor", texPath != null ? Color.white : col);
                    um.SetFloat("_Smoothness", 0.15f);
                    EditorUtility.SetDirty(um);
                    info.Add(mn + "->" + (texPath != null ? Path.GetFileName(texPath) : "color" + col));
                }
                log.AppendLine($"MODEL {pack}/{Path.GetFileName(f)} size={b.size} min={b.min} mats=[{string.Join("; ", info)}]");
            }
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/import.txt", log.ToString());
        Debug.Log("SNOtherMapsImport done");
        EditorApplication.Exit(0);
    }
}
