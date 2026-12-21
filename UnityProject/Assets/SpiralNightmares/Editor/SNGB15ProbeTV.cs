using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15ProbeTV
{
    static StringBuilder sb = new StringBuilder();
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static string P(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (!(t.name.Contains("GB15") || t.name == "Doll_R2_GB15")) continue;
                var rs = t.GetComponentsInChildren<Renderer>(true);
                sb.AppendLine($"{P(t)} act={t.gameObject.activeInHierarchy} pos={t.position.ToString("F2")} rot={t.rotation.eulerAngles.ToString("F0")} b={WB(t.gameObject).center.ToString("F2")}/{WB(t.gameObject).size.ToString("F2")} rends=" + string.Join("|", rs.Select(r => r.name + " en=" + r.enabled + " act=" + r.gameObject.activeInHierarchy + " mat=" + (r.sharedMaterial ? r.sharedMaterial.name : "null"))));
            }
            // objects near TV
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var b = r.bounds;
                if (b.min.x < 87.3f && b.max.x > 85.3f && b.min.z < 8.6f && b.max.z > 6.6f && r.gameObject.activeInHierarchy && r.enabled)
                    sb.AppendLine("NEAR TV " + P(r.transform) + " c=" + b.center.ToString("F2") + " s=" + b.size.ToString("F2"));
                if (b.min.x < 19.3f && b.max.x > 17.9f && b.min.z < 8.4f && b.max.z > 6.6f && r.gameObject.activeInHierarchy && r.enabled)
                    sb.AppendLine("NEAR DOLL " + P(r.transform) + " c=" + b.center.ToString("F2") + " s=" + b.size.ToString("F2"));
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/probetv.log", sb.ToString());
        EditorApplication.Exit(0);
    }
}
