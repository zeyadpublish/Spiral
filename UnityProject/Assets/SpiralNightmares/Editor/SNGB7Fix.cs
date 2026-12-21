using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GB-7: textures on every untextured material (downloaded Old Graveyard Kit / KayKit textures),
// cross removal on OG_Mausoleum and LG_mausoleum_dome meshes, textured replacement for the rope coil.
public static class SNGB7Fix
{
    const string TexDir = "Assets/SpiralNightmares/Models/DownloadedTextures/";
    const string GenDir = "Assets/SpiralNightmares/Models/Generated";
    static StringBuilder sb = new StringBuilder();
    static Dictionary<Material, Material> embedded = new Dictionary<Material, Material>();

    static Texture BaseTex(Material m)
    {
        if (!m) return null;
        foreach (var pn in new[] { "_BaseMap", "_MainTex", "_BaseColorMap" })
            if (m.HasProperty(pn) && m.GetTexture(pn)) return m.GetTexture(pn);
        return null;
    }

    static string PickTexture(string matName, string src)
    {
        string n = matName.ToLower();
        int us = n.LastIndexOf("__");
        if (us >= 0) n = n.Substring(us + 2);
        if (n.Contains("rope")) return "Bark_BaseMap.png";
        if (n.Contains("glass")) return "LanternGlass_BaseMap.png";
        if (n.Contains("water")) return "HS_Slate_BaseMap.png";
        if (n.Contains("iron") || n.Contains("metal") || n.Contains("copper") || n.Contains("shine") || n.Contains("steel") || n.Contains("brass") || n.Contains("rubber")) return "IronRust_BaseMap.png";
        if (n.Contains("wood") || n.Contains("oak")) return "WoodOld_BaseMap.png";
        if (n.Contains("moss")) return "Ground_BaseMap.png";
        if (n.Contains("sandy") || n.Contains("sand") || n.Contains("dirt") || n.Contains("mud") || matName == "Universal Render Pipeline/Lit") return "Dirt_BaseMap.png";
        if (n.Contains("rock") || n.Contains("gravel")) return "Gravel_BaseMap.png";
        if (n.Contains("quartz") || n.Contains("q2") || n.Contains("q3") || n.Contains("marble") || n.Contains("cream")) return "HS_Marble_BaseMap.png";
        if (n.Contains("limestone") || n.Contains("sandstone") || n.Contains("silt") || n.Contains("ochre")) return "HS_Sandstone_BaseMap.png";
        if (n.Contains("cobalt") || n.Contains("black") || n.Contains("shadow") || n.Contains("shale") || n.Contains("cloth")) return "HS_Slate_BaseMap.png";
        if (n.Contains("gstone") || n.Contains("stone")) return "Ashlar_BaseMap.png";
        if (n.Contains("warning") || n.Contains("orange") || n.Contains("blue")) return "IronRust_BaseMap.png";
        return "HS_Granite_BaseMap.png";
    }

    static Color Brighten(Color c)
    {
        // keep hue, lift very dark tints so the downloaded texture stays visible
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (v < 0.45f) v = 0.45f + v * 0.5f;
        var o = Color.HSVToRGB(h, s, v); o.a = c.a; return o;
    }

    // ---------- mesh helpers ----------
    static List<List<int>> Components(Mesh m, int sub) { return SNGB7Inspect.Components(m, sub); }

    static Mesh RemoveComponents(Mesh src, Dictionary<int, System.Func<Bounds, int, bool>> rules, string outName)
    {
        var m = Object.Instantiate(src);
        m.name = outName;
        int removed = 0;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            if (!rules.ContainsKey(s)) continue;
            var tris = src.GetTriangles(s);
            var v = src.vertices;
            var keep = new List<int>();
            var comps = Components(src, s);
            int ci = 0;
            foreach (var c in comps)
            {
                var b = new Bounds(v[tris[c[0] * 3]], Vector3.zero);
                foreach (var ti in c) for (int k = 0; k < 3; k++) b.Encapsulate(v[tris[ti * 3 + k]]);
                bool drop = rules[s](b, ci);
                if (drop) { removed += c.Count; sb.AppendLine($"   drop {outName} sub{s} comp{ci} tris={c.Count} size={b.size.ToString("F2")} center={b.center.ToString("F2")}"); }
                else foreach (var ti in c) { keep.Add(tris[ti * 3]); keep.Add(tris[ti * 3 + 1]); keep.Add(tris[ti * 3 + 2]); }
                ci++;
            }
            m.SetTriangles(keep, s);
        }
        sb.AppendLine($"   {outName}: removed {removed} triangles");
        string path = GenDir + "/" + outName + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing) { EditorUtility.CopySerialized(m, existing); EditorUtility.SetDirty(existing); return existing; }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Mesh PlanarUV(Mesh src, string outName)
    {
        var m = Object.Instantiate(src);
        m.name = outName;
        var v = m.vertices; var nrm = m.normals;
        var uv = new Vector2[v.Length];
        var size = m.bounds.size;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 n = nrm.Length == v.Length ? nrm[i] : Vector3.up;
            Vector3 p = v[i] - m.bounds.min;
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            Vector2 u;
            if (ay >= ax && ay >= az) u = new Vector2(p.x / Mathf.Max(size.x, 0.01f), p.z / Mathf.Max(size.z, 0.01f));
            else if (ax >= az) u = new Vector2(p.z / Mathf.Max(size.z, 0.01f), p.y / Mathf.Max(size.y, 0.01f));
            else u = new Vector2(p.x / Mathf.Max(size.x, 0.01f), p.y / Mathf.Max(size.y, 0.01f));
            uv[i] = u * 2f;
        }
        m.uv = uv;
        string path = GenDir + "/" + outName + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing) { EditorUtility.CopySerialized(m, existing); EditorUtility.SetDirty(existing); return existing; }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    public static void Run()
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/SpiralNightmares/Models", "Generated");
        AssetDatabase.Refresh();

        // ---- 1. textures ----
        var scenes = Directory.GetFiles("Assets/SpiralNightmares/Scenes", "*.unity");
        var done = new HashSet<Material>();
        var ropeMeshes = new Dictionary<Mesh, Mesh>();
        Mesh mausClean = null, domeClean = null;
        {
            var mm = AssetDatabase.LoadAllAssetsAtPath("Assets/SpiralNightmares/Models/Chapter1/OG_Mausoleum.fbx").OfType<Mesh>().First();
            sb.AppendLine("cross removal OG_Mausoleum");
            // sub0 comps: the two small bars on the roof ridge that form the cross (horizontal bar + vertical bar)
            mausClean = RemoveComponents(mm, new Dictionary<int, System.Func<Bounds, int, bool>> {
                { 0, (b, ci) => b.size.x < 0.4f && b.size.z < 0.6f && b.size.y < 0.12f && b.max.y < -1.75f && Mathf.Abs(b.center.x) < 0.2f }
            }, "OG_Mausoleum_NoCross");
            var dm = AssetDatabase.LoadAllAssetsAtPath("Assets/SpiralNightmares/Models/Chapter1/LG_mausoleum_dome.fbx").OfType<Mesh>().First();
            sb.AppendLine("cross removal LG_mausoleum_dome");
            // sub3: vertical post + horizontal bar of the cross finial on top of the dome
            domeClean = RemoveComponents(dm, new Dictionary<int, System.Func<Bounds, int, bool>> {
                { 3, (b, ci) => b.min.y > 3.6f }
            }, "LG_mausoleum_dome_NoCross");
        }

        foreach (var s in scenes)
        {
            var scene = EditorSceneManager.OpenScene(s);
            sb.AppendLine("=== " + s);
            int texCount = 0, meshSwaps = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || BaseTex(m) || done.Contains(m)) continue;
                    done.Add(m);
                    Mesh mesh = null; var mf = r.GetComponent<MeshFilter>(); if (mf) mesh = mf.sharedMesh;
                    var smr = r as SkinnedMeshRenderer; if (smr) mesh = smr.sharedMesh;
                    string src = mesh ? Path.GetFileName(AssetDatabase.GetAssetPath(mesh)) : "";
                    string tex = PickTexture(m.name, src);
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + tex);
                    if (!t) { sb.AppendLine("   MISSING TEX " + tex); continue; }
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
                    if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t);
                    if (m.HasProperty("_BaseColor")) { var c = m.GetColor("_BaseColor"); m.SetColor("_BaseColor", Brighten(c)); }
                    // tiling: stone/wood detail visible on large surfaces
                    if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", Vector2.one);
                    string mp = AssetDatabase.GetAssetPath(m);
                    if (!mp.EndsWith(".mat"))
                    {
                        var copy = new Material(m);
                        copy.name = m.name + "_GB7Tex";
                        string cp = GenDir + "/" + copy.name + ".mat";
                        var ex = AssetDatabase.LoadAssetAtPath<Material>(cp);
                        if (ex) { EditorUtility.CopySerialized(copy, ex); copy = ex; } else AssetDatabase.CreateAsset(copy, cp);
                        embedded[m] = copy;
                        sb.AppendLine($"   embedded material {m.name} in {mp} -> copy {cp}");
                    }
                    EditorUtility.SetDirty(m);
                    texCount++;
                    sb.AppendLine($"   TEX {m.name} (on {src}) <- {tex}");
                }
                // rope coil has no UVs: generate planar UVs on a copy
                var mf2 = r.GetComponent<MeshFilter>();
                if (mf2 && mf2.sharedMesh && Path.GetFileName(AssetDatabase.GetAssetPath(mf2.sharedMesh)) == "SH_rope_coil.fbx" && mf2.sharedMesh.uv.Length == 0)
                {
                    if (!ropeMeshes.ContainsKey(mf2.sharedMesh)) ropeMeshes[mf2.sharedMesh] = PlanarUV(mf2.sharedMesh, "SH_rope_coil_UV");
                    mf2.sharedMesh = ropeMeshes.Values.First();
                    var mc = r.GetComponent<MeshCollider>();
                    meshSwaps++;
                    sb.AppendLine("   UV generated for " + r.name);
                }
                // cross removal swaps
                if (mf2 && mf2.sharedMesh)
                {
                    string src = Path.GetFileName(AssetDatabase.GetAssetPath(mf2.sharedMesh));
                    Mesh repl = src == "OG_Mausoleum.fbx" ? mausClean : (src == "LG_mausoleum_dome.fbx" ? domeClean : null);
                    if (repl)
                    {
                        mf2.sharedMesh = repl;
                        var mc = r.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = repl;
                        meshSwaps++;
                        sb.AppendLine("   NOCROSS " + PathOf(r.transform) + " <- " + repl.name);
                    }
                }
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var ms = r.sharedMaterials; bool ch = false;
                for (int i = 0; i < ms.Length; i++) if (ms[i] && embedded.ContainsKey(ms[i])) { ms[i] = embedded[ms[i]]; ch = true; }
                if (ch) { r.sharedMaterials = ms; sb.AppendLine("   swapped embedded mats on " + PathOf(r.transform)); }
            }
            sb.AppendLine($"   textured materials so far={texCount} mesh swaps={meshSwaps}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("/workspace/spiral-nightmares/_gb7/fix.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static string PathOf(Transform t) { string p = t.name; while (t.parent) { t = t.parent; p = t.name + "/" + p; } return p; }
}
