using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SNFCProbe
{
    public static void Coast()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Test_Coast.unity");
        var sb = new StringBuilder();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.parent != null && t.parent.parent == null && t.GetComponent<Renderer>() == null || t.parent == null)
            {
                var rr = t.GetComponentsInChildren<Renderer>(false);
                if (rr.Length > 0) { var bb = rr[0].bounds; foreach (var r in rr) bb.Encapsulate(r.bounds);
                    if (bb.max.z > 3.5f && bb.size.y > 0.6f && bb.min.x < 40f && bb.max.x > 0f) sb.AppendLine("FRONT " + t.name + " parent=" + (t.parent?t.parent.name:"") + " " + bb + " rends=" + rr.Length); }
            }
            if (!(t.name.StartsWith("DockEdge_-2") || t.name.StartsWith("Pier_0_0") || t.name.StartsWith("Pier_0_1") || t.name.StartsWith("Water_1") || t.name.StartsWith("Cobble_1") || t.name.StartsWith("Boat_Fish") || t.name.StartsWith("House_0") || t.name.StartsWith("LampPost_0"))) continue;
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine(t.name + " parent=" + (t.parent ? t.parent.name : "") + " pos=" + t.position + " rot=" + t.eulerAngles + " scale=" + t.lossyScale + " bounds=" + b + " active=" + t.gameObject.activeInHierarchy);
            foreach (var r in rs) sb.AppendLine("   r " + r.name + " " + r.bounds + " en=" + r.enabled + " act=" + r.gameObject.activeInHierarchy + " mat=" + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null")));
        }
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/fc/coast_probe.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
