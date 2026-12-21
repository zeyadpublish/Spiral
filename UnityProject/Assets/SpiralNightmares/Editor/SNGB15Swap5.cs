using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap5
{
    static StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    const string C1 = "Assets/SpiralNightmares/Models/Chapter1/";
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static GameObject Find(string name)
    { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
    static string FindAsset(string file)
    { foreach (var g in AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(file) + " t:Model")) { var p = AssetDatabase.GUIDToAssetPath(g); if (Path.GetFileName(p) == file) return p; } return null; }

    static GameObject Replace(string oldName, string newName, string modelFile, Material[] matsFrom, float targetLen, bool matchAxes)
    {
        var old = Find(oldName);
        if (!old) { L("missing " + oldName); return null; }
        var ob = old.activeInHierarchy ? WB(old) : new Bounds(old.transform.position, Vector3.zero);
        var path = FindAsset(modelFile);
        var src = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
        if (!src) { L("missing model " + modelFile); return null; }
        var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
        c.name = newName; c.transform.SetParent(old.transform.parent, true);
        c.transform.rotation = src.transform.rotation;
        // lay flat: choose orientation with smallest height relative to length
        var baseRot = c.transform.rotation; Quaternion best = baseRot; float bestScore = float.MaxValue;
        foreach (var e in new[] { new Vector3(0,0,0), new Vector3(90,0,0), new Vector3(-90,0,0), new Vector3(0,0,90), new Vector3(0,0,-90), new Vector3(180,0,0), new Vector3(0,90,0) })
        {
            c.transform.rotation = Quaternion.Euler(e) * baseRot;
            var s = WB(c).size;
            float horiz = Mathf.Max(s.x, s.z);
            float score = s.y / Mathf.Max(0.001f, horiz);
            if (score < bestScore - 0.001f) { bestScore = score; best = c.transform.rotation; }
        }
        c.transform.rotation = best;
        var cb = WB(c);
        bool oldX = ob.size.x >= ob.size.z, newX = cb.size.x >= cb.size.z;
        if (matchAxes && oldX != newX) { c.transform.rotation = Quaternion.Euler(0, 90f, 0) * c.transform.rotation; cb = WB(c); }
        float oldLen = targetLen > 0 ? targetLen : Mathf.Max(ob.size.x, ob.size.z);
        float newLen = Mathf.Max(cb.size.x, cb.size.z);
        c.transform.localScale *= oldLen / newLen;
        if (matsFrom != null) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = matsFrom[Mathf.Min(i, matsFrom.Length - 1)]; r.sharedMaterials = ms; }
        foreach (var r in c.GetComponentsInChildren<Renderer>(true)) L("  mat " + r.name + ": " + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
        cb = WB(c);
        c.transform.position += new Vector3(ob.center.x - cb.center.x, ob.min.y - cb.min.y, ob.center.z - cb.center.z);
        old.SetActive(false);
        L($"REPLACE {oldName} {ob.center.ToString("F2")}/{ob.size.ToString("F2")} -> {newName} ({modelFile}) {WB(c).center.ToString("F2")}/{WB(c).size.ToString("F2")} rot={c.transform.rotation.eulerAngles.ToString("F0")}");
        return c;
    }

    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            // materials from existing SH coffin in room 5
            var refc = Find("Coffin_R5");
            Material[] cm = refc ? refc.GetComponentsInChildren<Renderer>(true)[0].sharedMaterials : null;
            L("ref coffin mats " + (cm == null ? "null" : string.Join(";", cm.Select(m => m ? m.name : "null"))));
            var g = Find("GraveTable_R2_Coffin_GB15");
            if (g) L("gravetable coffin bounds " + WB(g).center.ToString("F2") + "/" + WB(g).size.ToString("F2"));
            Replace("GraveTable_R2_Coffin_GB15", "GraveTable_R2_Coffin_GB15b", "SH_coffin.fbx", cm, 2.0f, true);
            Replace("Coffin_R4_GB15", "Coffin_R4_GB15b", "SH_coffin.fbx", cm, 0f, true);

            // doll shrine (gray palette) -> textured OG mausoleum
            var shr = Find("DollShrine_R7");
            if (shr)
            {
                var ob = WB(shr);
                L("shrine " + ob.center.ToString("F2") + "/" + ob.size.ToString("F2"));
                var path = FindAsset("OG_Mausoleum.fbx");
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
                c.name = "DollShrine_R7_GB15"; c.transform.SetParent(shr.transform.parent, true);
                // upright: height should be largest? mausoleum is a building; keep imported orientation, ensure y is height
                var cb = WB(c);
                L("maus src size " + cb.size.ToString("F2") + " rot=" + c.transform.rotation.eulerAngles.ToString("F0"));
                float s = ob.size.y / cb.size.y;
                c.transform.localScale *= s;
                cb = WB(c);
                // copy materials from backdrop mausoleum if imported ones lack textures
                var donor = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).FirstOrDefault(r => r.name.StartsWith("Backdrop_North") && r.sharedMaterials.Any(m => m && m.name.StartsWith("Ashlar")));
                foreach (var r in c.GetComponentsInChildren<Renderer>(true)) L("  maus mat " + r.name + ": " + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
                cb = WB(c);
                c.transform.position += new Vector3(ob.center.x - cb.center.x, ob.min.y - cb.min.y, ob.center.z - cb.center.z);
                shr.SetActive(false);
                L($"SHRINE -> {WB(c).center.ToString("F2")}/{WB(c).size.ToString("F2")}");
            }

            // TV: log transform and bounds, children
            var tv = Find("RetroTV_R6_GB15");
            if (tv)
            {
                L("TV pos=" + tv.transform.position.ToString("F2") + " rot=" + tv.transform.rotation.eulerAngles.ToString("F0") + " b=" + WB(tv).center.ToString("F2") + "/" + WB(tv).size.ToString("F2"));
                foreach (Transform t in tv.transform) L("  tv child " + t.name);
            }
            // list neighbours of TV
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                var b = r.bounds;
                if (b.center.x > 81 && b.center.x < 88 && b.center.z > 1 && b.center.z < 8 && !r.name.StartsWith("Floor") && !r.name.StartsWith("BackWall"))
                    L("  near TV: " + r.name + " " + b.center.ToString("F2") + "/" + b.size.ToString("F2"));
            }
            var doll = Find("Doll_R2_GB15");
            if (doll) L("DOLL " + WB(doll).center.ToString("F2") + "/" + WB(doll).size.ToString("F2") + " rot=" + doll.transform.rotation.eulerAngles.ToString("F0"));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("SAVED");
        }
        catch (System.Exception e) { L("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/l/swap5.log", sb.ToString());
        EditorApplication.Exit(0);
    }
}
