using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallGray
{
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (char ac in "234")
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
            var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
            cam.transform.rotation = Quaternion.Euler(19.3f, 19.4f, 0f);
            cam.transform.position = new Vector3(4f, 0.9f, -1f) + (new Vector3(-4f, 7.65f, -18f) - new Vector3(2.5f, 0.9f, -1.0f));
            cam.aspect = 1280f / 720f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                // sample corners
                float minx = 9, maxx = -9; bool any = false; float mind = 999;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var vp = cam.WorldToViewportPoint(c); if (vp.z <= 0) continue;
                    any = true; minx = Mathf.Min(minx, vp.x); maxx = Mathf.Max(maxx, vp.x); mind = Mathf.Min(mind, vp.z);
                }
                if (any && minx < 0.12f && maxx > -0.05f && mind < 25f)
                    sb.AppendLine("A" + ac + " " + PP(r.transform) + " b=" + b + " vx=" + minx.ToString("F2") + ".." + maxx.ToString("F2") + " d=" + mind.ToString("F1") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name : "null")));
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_acts/gray.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
