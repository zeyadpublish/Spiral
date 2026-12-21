using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
using UnityEngine.Rendering.Universal;

// GB-15h: swap the plain props Zeyad circled (4:58 PM) for already-downloaded textured itch.io models.
public static class SNGB15Swap
{
    const string Scene = "Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity";
    const string C1 = "Assets/SpiralNightmares/Models/Chapter1/";
    const string G = C1 + "GB15/";
    static StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { L("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/swap.log", sb.ToString());
        EditorApplication.Exit(0);
    }

    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static Material MakeMat(string name, string albedo, string normal, Color tint)
    {
        string path = G + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);
        m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", tint);
        if (normal != null)
        {
            var ti = AssetImporter.GetAtPath(normal) as TextureImporter;
            if (ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        }
        m.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(m);
        L("MAT " + name + " albedo=" + (t ? t.name : "MISSING"));
        return m;
    }

    // instantiate model, apply material, orient so its tallest horizontal axis follows x if asked, scale, snap
    static GameObject Put(string path, string name, Material mat, Transform parent)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { L("MISSING " + path); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = name;
        if (parent) go.transform.SetParent(parent, true);
        if (mat) foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = mat; r.sharedMaterials = ms;
        }
        L("PUT " + name + " from " + path + " srcRot=" + src.transform.rotation.eulerAngles.ToString("F0") + " bounds0=" + WB(go).size.ToString("F2"));
        return go;
    }

    static void ScaleToHeight(GameObject go, float h)
    {
        var b = WB(go); if (b.size.y < 1e-4f) return;
        go.transform.localScale *= h / b.size.y;
    }
    static void ScaleToWidth(GameObject go, float w)
    {
        var b = WB(go); float cur = Mathf.Max(b.size.x, b.size.z); if (cur < 1e-4f) return;
        go.transform.localScale *= w / cur;
    }
    static void SnapBottom(GameObject go, float x, float z, float bottomY)
    {
        var b = WB(go);
        go.transform.position += new Vector3(x - b.center.x, bottomY - b.min.y, z - b.center.z);
    }

    static GameObject Find(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject;
        return null;
    }

    static void Go()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(Scene);
        var hoa = MakeMat("GB15_HoaKit", G + "HoaKit_PSX_Atlas.png", null, Color.white);
        var tvMat = MakeMat("GB15_CrtTv", G + "11_crt_tv_albedo.png", G + "11_crt_tv_normal.png", Color.white);

        // 1) candles: plain SH_candles -> HoaKit candle stubs (textured wax, flames)
        foreach (var nm in new[] { "Candles_R4", "Candles_Altar_R5", "Candles_R6", "Candles_Altar_R7", "Candles_R8" })
        {
            var old = Find(nm); if (!old) { L("no " + nm); continue; }
            var ob = WB(old);
            old.SetActive(false);
            var c = Put(G + "HK_candle_stubs.fbx", nm + "_GB15", hoa, old.transform.parent);
            if (!c) continue;
            // lay the stubs flat? they stand upright already; scale so the group is about as tall as the old candles
            ScaleToHeight(c, Mathf.Max(0.45f, ob.size.y * 0.62f));
            SnapBottom(c, ob.center.x, ob.center.z, ob.min.y);
            L($"CANDLE {nm} old b={ob.center.ToString("F2")}/{ob.size.ToString("F2")} new b={WB(c).center.ToString("F2")}/{WB(c).size.ToString("F2")}");
        }

        // 2) pullable drawer cabinet (dark plain box) -> HoaKit crate stack, same pullable root
        var cab = Find("DrawerCabinet_Pullable_R4");
        if (cab)
        {
            var ob = WB(cab);
            foreach (var r in cab.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            var c = Put(G + "HK_crate_stack.fbx", "CrateStack_Pullable_GB15", hoa, cab.transform);
            ScaleToHeight(c, ob.size.y * 1.0f);
            SnapBottom(c, ob.center.x, ob.center.z, ob.min.y);
            L($"CABINET old b={ob.center.ToString("F2")}/{ob.size.ToString("F2")} new b={WB(c).center.ToString("F2")}/{WB(c).size.ToString("F2")}");
        }

        // 3) plain gray display-case pedestals -> HoaKit crate stacks (keep the glass vitrine on top)
        foreach (var nm in new[] { "GlassCase_R6a_DisplayCase", "GlassCase_R6b_DisplayCase", "GlassCase_R7a_DisplayCase" })
        {
            var dc = Find(nm); if (!dc) { L("no " + nm); continue; }
            float top = -1e9f; Bounds lower = new Bounds(); bool first = true;
            var hide = new List<Renderer>();
            foreach (var r in dc.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (r.bounds.center.y < 2.9f) { hide.Add(r); if (first) { lower = r.bounds; first = false; } else lower.Encapsulate(r.bounds); }
            }
            foreach (var r in hide) r.enabled = false;
            var c = Put(G + "HK_crate_stack.fbx", nm + "_Crates_GB15", hoa, dc.transform.parent);
            // fit the crate stack into the pedestal footprint and up to the glass bottom
            var cb = WB(c);
            float targetW = Mathf.Max(lower.size.x, lower.size.z) * 0.92f;
            ScaleToWidth(c, targetW);
            cb = WB(c);
            if (cb.size.y > lower.size.y * 1.02f) ScaleToHeight(c, lower.size.y);
            // long axis along x
            cb = WB(c);
            if (cb.size.z > cb.size.x) { c.transform.rotation = Quaternion.Euler(0, 90f, 0) * c.transform.rotation; }
            SnapBottom(c, lower.center.x, lower.center.z, lower.min.y);
            L($"PEDESTAL {nm} hidden={hide.Count} lower={lower.center.ToString("F2")}/{lower.size.ToString("F2")} new={WB(c).center.ToString("F2")}/{WB(c).size.ToString("F2")}");
        }

        // 4) Coffin_R4 (KN_coffin, black holes on the lid) -> HK_coffin
        var cof = Find("Coffin_R4");
        if (cof)
        {
            var ob = WB(cof); var rot = cof.transform.rotation;
            cof.SetActive(false);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(C1 + "HK_coffin.fbx");
            var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
            c.name = "Coffin_R4_GB15"; c.transform.SetParent(cof.transform.parent, true);
            c.transform.rotation = rot;
            var cb = WB(c);
            float oldLen = Mathf.Max(ob.size.x, ob.size.z), newLen = Mathf.Max(cb.size.x, cb.size.z);
            c.transform.localScale *= oldLen / newLen;
            SnapBottom(c, ob.center.x, ob.center.z, ob.min.y);
            L($"COFFIN old={ob.size.ToString("F2")} new={WB(c).size.ToString("F2")}");
        }

        // 5) foreground skeleton props: remove
        foreach (var nm in new[] { "Skeleton_R5", "Skeleton_R7" }) { var s = Find(nm); if (s) { s.SetActive(false); L("removed " + nm); } }

        // 6) chalk handprints on the walls read as small pale dolls: disable wall decals, put one textured ichimatsu doll by the wall in room 2
        int nd = 0;
        foreach (var d in Object.FindObjectsByType<DecalProjector>(FindObjectsInactive.Include))
            if (d.name.Contains("_wall_")) { d.gameObject.SetActive(false); nd++; }
        L("wall chalk decals disabled " + nd);
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(C1 + "DOLL_ichimatsu.fbx");
            var d = (GameObject)PrefabUtility.InstantiatePrefab(src);
            d.name = "Doll_R2_GB15";
            var rooms = Find("Room2_Flooded_Gravefield"); if (rooms) d.transform.SetParent(rooms.transform, true);
            d.transform.rotation = Quaternion.Euler(0, 180f, 0) * src.transform.rotation;
            ScaleToHeight(d, 0.8f);
            SnapBottom(d, 18.6f, 7.55f, 0f);
            L($"DOLL b={WB(d).center.ToString("F2")}/{WB(d).size.ToString("F2")}");
        }

        // 7) retro TV: textured CRT TV (itch.io Mochiking sample), Room 6 floor against the back wall
        {
            var tv = Put(G + "DOLL_crt_tv.fbx", "RetroTV_R6_GB15", tvMat, null);
            var rooms = Find("Room6_The_Glass_Gallery"); if (rooms && tv) tv.transform.SetParent(rooms.transform, true);
            if (tv)
            {
                tv.transform.rotation = Quaternion.Euler(0, 180f, 0) * tv.transform.rotation;
                ScaleToHeight(tv, 1.05f);
                SnapBottom(tv, 86.3f, 7.6f, 0f);
                L($"TV b={WB(tv).center.ToString("F2")}/{WB(tv).size.ToString("F2")} fwd={tv.transform.forward.ToString("F2")}");
                foreach (var r in tv.GetComponentsInChildren<Renderer>()) L("  TV renderer " + r.name + " mats=" + string.Join("|", r.sharedMaterials.Select(m => m ? m.name + ":" + (m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "notex") : "null")));
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        L("SAVED");
    }
}
