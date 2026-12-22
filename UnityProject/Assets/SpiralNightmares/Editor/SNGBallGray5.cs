using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallGray5
{
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(640, 360, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_acts/" + name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        Object.DestroyImmediate(rt);
    }
    public static void Run()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act2_SunkenNecropolis.unity");
        var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
        cam.transform.rotation = Quaternion.Euler(49.1f, 10.6f, 0f);
        cam.transform.position = new Vector3(48.3f, 0.9f, -1f) + new Vector3(-1.2f, 8.5f, -7.3f);
        cam.aspect = 16f / 9f;
        var ray = cam.ViewportPointToRay(new Vector3(0.12f, 0.15f, 0));
        foreach (var h in Physics.RaycastAll(ray, 60f).OrderBy(h => h.distance)) sb.AppendLine("HIT " + PP(h.transform) + " d=" + h.distance.ToString("F1") + " p=" + h.point.ToString("F1"));
        // also list renderers whose bounds are crossed by ray
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            float d; if (r.bounds.IntersectRay(ray, out d) && d < 30f) sb.AppendLine("BND " + PP(r.transform) + " d=" + d.ToString("F1") + " b=" + r.bounds + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name : "null")));
        }
        Shot(cam, "q2_before.png");
        var ups = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("DividerUpper")).ToList();
        foreach (var t in ups) t.gameObject.SetActive(false);
        Shot(cam, "q2_noUpper.png");
        foreach (var t in ups) t.gameObject.SetActive(true);
        sb.AppendLine("ups=" + ups.Count);
        File.WriteAllText("/workspace/spiral-nightmares/_acts/gray5.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
