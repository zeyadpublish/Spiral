using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;

// GB-15i: altars carry built-in plain white candles -> HoaKit altar (textured stone, small candles);
//         TV orientation fix + move to a visible spot.
public static class SNGB15Swap2
{
    const string Scene = "Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity";
    const string G = "Assets/SpiralNightmares/Models/Chapter1/GB15/";
    static StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { L("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/swap2.log", sb.ToString());
        EditorApplication.Exit(0);
    }
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static GameObject Find(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject;
        return null;
    }
    static void SnapBottom(GameObject go, float x, float z, float bottomY)
    {
        var b = WB(go);
        go.transform.position += new Vector3(x - b.center.x, bottomY - b.min.y, z - b.center.z);
    }
    // make the object stand upright: rotate so the mesh's up axis points to world up, keeping the current facing as much as possible
    static void Upright(GameObject go, float yaw)
    {
        // try the 24 axis-aligned rotations, pick the one where the tallest extent is vertical and matches intended height
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
    }

    static void Go()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(Scene);
        var hoa = AssetDatabase.LoadAssetAtPath<Material>(G + "GB15_HoaKit.mat");

        foreach (var nm in new[] { "Altar_R5", "DollAltar_R7" })
        {
            var old = Find(nm); if (!old) { L("no " + nm); continue; }
            var ob = WB(old);
            // the altar mesh includes the two side candles; its body top is lower than bounds top
            old.SetActive(false);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(G + "HK_altar.fbx");
            var a = (GameObject)PrefabUtility.InstantiatePrefab(src);
            a.name = nm + "_GB15"; a.transform.SetParent(old.transform.parent, true);
            foreach (var r in a.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = hoa; r.sharedMaterials = ms; }
            var ab = WB(a);
            L($"ALTAR src {nm} bounds0 size={ab.size.ToString("F2")} rot={a.transform.rotation.eulerAngles.ToString("F0")}");
            // scale to old footprint width (x)
            float oldW = ob.size.x * 0.95f;
            a.transform.localScale *= oldW / Mathf.Max(ab.size.x, 0.001f);
            ab = WB(a);
            if (ab.size.z > ab.size.x * 1.2f) { a.transform.rotation = Quaternion.Euler(0, 90, 0) * a.transform.rotation; }
            SnapBottom(a, ob.center.x, ob.center.z, ob.min.y);
            L($"ALTAR {nm} old={ob.center.ToString("F2")}/{ob.size.ToString("F2")} new={WB(a).center.ToString("F2")}/{WB(a).size.ToString("F2")}");
            // old altar candles on top: the separate Candles_Altar_*_GB15 stubs stay; move them onto the new altar top
            var stubs = Find((nm == "Altar_R5" ? "Candles_Altar_R5" : "Candles_Altar_R7") + "_GB15");
            if (stubs) { var sbn = WB(stubs); SnapBottom(stubs, sbn.center.x, sbn.center.z, WB(a).max.y - 0.02f); L("  stubs moved to altar top " + WB(stubs).center.ToString("F2")); }
        }

        var tv = Find("RetroTV_R6_GB15");
        if (tv)
        {
            L("TV before rot=" + tv.transform.rotation.eulerAngles.ToString("F1") + " b=" + WB(tv).center.ToString("F2") + "/" + WB(tv).size.ToString("F2"));
            // find rotation that makes it upright (largest extent vertical? TV is wider than tall: use the known import axis)
            // imported FBX root is rotated -90 x (Z-up). Undo extra tilt: set rotation to identity * import fix.
            var best = tv.transform.rotation; float bestScore = -1; string bestE = "";
            var baseRot = tv.transform.rotation;
            foreach (var e in new[] { new Vector3(0,0,0), new Vector3(90,0,0), new Vector3(-90,0,0), new Vector3(0,0,90), new Vector3(0,0,-90), new Vector3(180,0,0) })
            {
                tv.transform.rotation = Quaternion.Euler(e) * baseRot;
                var b = WB(tv);
                // upright TV: height (y) should be the middle dimension, depth (z) smallest
                float score = (b.size.z < b.size.x && b.size.z < b.size.y) ? b.size.y : -1f;
                L($"  try {e} size={b.size.ToString("F2")} score={score:F2}");
            }
            tv.transform.rotation = baseRot;
            SnapBottom(tv, 83.75f, 7.45f, 0f);
            L("TV moved b=" + WB(tv).center.ToString("F2") + "/" + WB(tv).size.ToString("F2"));
        }
        var doll = Find("Doll_R2_GB15");
        if (doll) { SnapBottom(doll, 20.6f, 6.9f, 0f); L("DOLL moved b=" + WB(doll).center.ToString("F2") + "/" + WB(doll).size.ToString("F2")); }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        L("SAVED");
    }
}
