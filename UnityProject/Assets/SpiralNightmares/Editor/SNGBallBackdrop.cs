using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallBackdrop
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_acts/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        try
        {
            var s1 = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            var bd = all.Where(t => t.name.StartsWith("Backdrop_")).ToList();
            var groups = bd.GroupBy(t => System.Text.RegularExpressions.Regex.Replace(t.name, "[-_]?-?\\d.*$", ""));
            foreach (var g in groups)
            {
                var b = new Bounds(); bool f = true;
                foreach (var t in g) { var r = t.GetComponentInChildren<Renderer>(); var bb = r ? r.bounds : new Bounds(t.position, Vector3.zero); if (f) { b = bb; f = false; } else b.Encapsulate(bb); }
                var t0 = g.First();
                sb.AppendLine($"A1 GROUP {g.Key} n={g.Count()} parent={(t0.parent ? PP(t0.parent) : "-")} bounds c={b.center:F1} s={b.size:F1} src={(PrefabUtility.GetCorrespondingObjectFromSource(t0.gameObject) ? AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t0.gameObject)) : "-")}");
                foreach (var t in g.Take(3)) { var r = t.GetComponentInChildren<Renderer>(); sb.AppendLine($"   {t.name} pos={t.position:F1} rot={t.eulerAngles:F0} scale={t.lossyScale:F2} size={(r ? r.bounds.size.ToString("F1") : "-")} mat={(r && r.sharedMaterial ? r.sharedMaterial.name : "-")}"); }
            }
            foreach (var t in all.Where(t => t.parent && t.parent.name == "Foreground_OutOfFocus" || t.name.StartsWith("FG_")))
            { var r = t.GetComponentInChildren<Renderer>(); sb.AppendLine($"A1 FG {PP(t)} pos={t.position:F2} active={t.gameObject.activeInHierarchy} mat={(r && r.sharedMaterial ? r.sharedMaterial.name + " col=" + (r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor").ToString() : "") : "-")}"); }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "backdrop.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
