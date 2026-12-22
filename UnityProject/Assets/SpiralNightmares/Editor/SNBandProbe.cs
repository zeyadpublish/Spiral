using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SNBandProbe
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Test_CandyFactory.unity");
        var sb = new StringBuilder();
        var cam = Camera.main;
        cam.aspect = 1280f / 720f;
        // top shot camera
        cam.transform.position = new Vector3(22f, 16f, 6f);
        cam.transform.LookAt(new Vector3(22f, 0f, -6f));
        cam.fieldOfView = 45f;
        foreach (var py in new[] { 540, 580, 600, 640, 690 })
        {
            var ray = cam.ScreenPointToRay(new Vector3(640f, 720f - py, 0f));
            var hits = Physics.RaycastAll(ray, 500f).OrderBy(h => h.distance).ToArray();
            sb.AppendLine($"py {py} hits {hits.Length}: " + string.Join(" | ", hits.Take(3).Select(h => P(h.collider.transform) + " " + h.point)));
            // manual: intersect renderer bounds
            var list = new System.Collections.Generic.List<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled) continue;
                float d;
                if (r.bounds.IntersectRay(ray, out d)) list.Add(d.ToString("F2") + " " + P(r.transform) + " " + (r.sharedMaterial ? r.sharedMaterial.name : ""));
            }
            list.Sort();
            sb.AppendLine("   bounds: " + string.Join(" | ", list.Take(4)));
        }
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/band.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static string P(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
