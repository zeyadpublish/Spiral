using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;

// GB-15j: remove foreground railed grave (cage with skeleton), remove foreground open grave (speckled mound),
//         replace plain grave table with textured HoaKit decorated coffin, move TV into view, move doll into view.
public static class SNGB15Swap3
{
    const string Scene = "Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity";
    const string C1 = "Assets/SpiralNightmares/Models/Chapter1/";
    static StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { L("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/swap3.log", sb.ToString());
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
    static void Go()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        foreach (var nm in new[] { "RailedGrave_R2", "OpenGrave_R2" })
        { var o = Find(nm); if (o) { o.SetActive(false); L("removed " + nm); } else L("missing " + nm); }

        var gt = Find("GraveTable_R2");
        if (gt && gt.activeInHierarchy)
        {
            var ob = WB(gt); var rot = gt.transform.rotation;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(C1 + "HK_coffin_decorated.fbx");
            var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
            c.name = "GraveTable_R2_Coffin_GB15"; c.transform.SetParent(gt.transform.parent, true);
            c.transform.rotation = rot * src.transform.rotation;
            var cb = WB(c);
            if ((cb.size.x >= cb.size.z) != (ob.size.x >= ob.size.z)) { c.transform.rotation = Quaternion.Euler(0, 90f, 0) * c.transform.rotation; cb = WB(c); }
            float oldLen = Mathf.Max(ob.size.x, ob.size.z), newLen = Mathf.Max(cb.size.x, cb.size.z);
            c.transform.localScale *= oldLen / newLen;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(C1 + "GB15/GB15_HoaKit.mat");
            foreach (var r in c.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = mat; r.sharedMaterials = ms; L("  coffin mat " + r.name + " -> " + (mat ? mat.name : "null")); }
            SnapBottom(c, ob.center.x, ob.center.z, ob.min.y);
            gt.SetActive(false);
            L($"GRAVETABLE old={ob.center.ToString("F2")}/{ob.size.ToString("F2")} new={WB(c).center.ToString("F2")}/{WB(c).size.ToString("F2")}");
        }
        else L("gravetable missing/inactive");

        var tv = Find("RetroTV_R6_GB15");
        if (tv) { var b0 = WB(tv); tv.transform.position += new Vector3(0.4f, 0, -4.3f); var b1 = WB(tv); tv.transform.position += new Vector3(0, 0.0f - b1.min.y, 0); L($"TV {b0.center.ToString("F2")} -> {WB(tv).center.ToString("F2")}/{WB(tv).size.ToString("F2")}"); }
        var doll = Find("Doll_R2_GB15");
        if (doll) { var b0 = WB(doll); doll.transform.position += new Vector3(1.4f, 0, -3.3f); var b1 = WB(doll); doll.transform.position += new Vector3(0, 0.0f - b1.min.y, 0); L($"DOLL {b0.center.ToString("F2")} -> {WB(doll).center.ToString("F2")}/{WB(doll).size.ToString("F2")}"); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        L("SAVED");
    }
    static void SnapBottom(GameObject go, float x, float z, float bottomY)
    {
        var b = WB(go);
        go.transform.position += new Vector3(x - b.center.x, bottomY - b.min.y, z - b.center.z);
    }
}
