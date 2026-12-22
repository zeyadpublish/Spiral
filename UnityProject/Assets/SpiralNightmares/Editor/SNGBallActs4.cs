using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
using UnityEngine.Rendering.Universal;
public static class SNGBallActs4
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_acts/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Shot(Camera cam, string name, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        File.WriteAllBytes(name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        Object.DestroyImmediate(rt);
    }
    public static void Run()
    {
        foreach (char ac in "234")
        {
            try
            {
                var sc = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
                var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
                int hid = 0;
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("DividerUpper") && t.gameObject.activeSelf).ToList()) { t.gameObject.SetActive(false); hid++; }
                sb.AppendLine("A" + ac + " hid DividerUpper=" + hid);
                EditorSceneManager.MarkSceneDirty(sc); sb.AppendLine("saved=" + EditorSceneManager.SaveScene(sc));
                var kids = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Timmy_Archer");
                Vector3 off = new Vector3(-1.2f, 8.5f, -7.3f);
                Quaternion rot = Quaternion.Euler(49.1f, 10.6f, 0f);
                // lights: add warm point lights like Act 1's lantern lights at lantern/candle props
                var props = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.gameObject.activeInHierarchy && System.Text.RegularExpressions.Regex.IsMatch(t.name, "Lantern|Candle|Torch|Brazier") && !t.name.Contains("Light") && t.GetComponentsInChildren<Renderer>().Length > 0).ToList();
                var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).ToList();
                foreach (var p in props)
                {
                    var rs = p.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    bool near = lights.Any(l => l.type == LightType.Point && Vector3.Distance(l.transform.position, b.center) < 3f);
                    sb.AppendLine("A" + ac + " PROP " + PP(p) + " c=" + b.center.ToString("F1") + " s=" + b.size.ToString("F1") + " lightNear=" + near);
                }
                foreach (var l in lights) sb.AppendLine("A" + ac + " LIGHT " + l.name + " " + l.type + " pos=" + l.transform.position.ToString("F1") + " int=" + l.intensity);
                // gameplay camera path: kids start, rooms along x
                var rooms = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, "^Room[0-9]")).OrderBy(t => t.name).ToList();
                foreach (var rm in rooms)
                {
                    var rs = rm.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.magnitude < 60f).ToArray();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    float x0 = b.min.x + 4f, x1 = b.max.x - 3f;
                    int k = 0;
                    for (float x = x0; x <= x1 + 0.1f; x += Mathf.Max(6f, (x1 - x0) / 2f))
                    {
                        cam.transform.rotation = rot;
                        cam.transform.position = new Vector3(x, 0.9f, -1f) + off;
                        Shot(cam, O + "s" + ac + "_" + rm.name + "_" + (k++) + ".png", 1280, 720);
                        if (x1 - x0 < 6f) break;
                    }
                }
                if (false)
                {
                    // portrait next-world image of this act's entry area
                    var r1 = rooms.First();
                    var rs = r1.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.magnitude < 60f).ToArray();
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    cam.transform.rotation = rot;
                    cam.transform.position = new Vector3(b.min.x + 8f, 0.9f, -1f) + off;
                    string p = "Assets/SpiralNightmares/Resources/SN_NextWorld_Act" + ac + ".png";
                    Shot(cam, p, 768, 1024);
                    sb.AppendLine("nextworld " + p);
                }
            }
            catch (System.Exception e) { sb.AppendLine("EX " + ac + " " + e); }
        }
        AssetDatabase.Refresh();
        File.WriteAllText(O + "acts3.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
