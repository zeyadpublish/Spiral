using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallSnap
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_acts/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(960, 540, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        Object.DestroyImmediate(rt);
    }
    public static void Run()
    {
        Directory.CreateDirectory(O);
        string acts = "234";
        foreach (var a in System.Environment.GetCommandLineArgs()) { }
        foreach (char ac in acts)
        {
            try
            {
                EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
                sb.AppendLine("=== ACT " + ac + " skybox=" + (RenderSettings.skybox ? RenderSettings.skybox.name : "none") + " fog=" + RenderSettings.fog + " " + RenderSettings.fogColor);
                var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
                sb.AppendLine("CAM " + cam.name + " clear=" + cam.clearFlags + " bg=" + cam.backgroundColor + " pos=" + cam.transform.position.ToString("F2") + " rot=" + cam.transform.eulerAngles.ToString("F1"));
                var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
                foreach (var r in rends)
                {
                    if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    string mesh = mf && mf.sharedMesh ? mf.sharedMesh.name : (r is SkinnedMeshRenderer sm && sm.sharedMesh ? sm.sharedMesh.name : "-");
                    bool prim = new[] { "Cube", "Sphere", "Cylinder", "Capsule", "Plane", "Quad" }.Contains(mesh);
                    bool notex = r.sharedMaterials.Any(m => m && !(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")) && !m.mainTexture);
                    string pn = PP(r.transform);
                    bool cross = pn.ToLower().Contains("cross");
                    if (prim || notex || cross) sb.AppendLine("FLAG " + (prim ? "PRIM " : "") + (notex ? "NOTEX " : "") + (cross ? "CROSS " : "") + pn + " mesh=" + mesh + " c=" + r.bounds.center.ToString("F1") + " s=" + r.bounds.size.ToString("F1") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name : "null")));
                }
                var rooms = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, "^Room[0-9]")).ToList();
                var cp = cam.transform.position; var cr = cam.transform.rotation;
                foreach (var rm in rooms)
                {
                    var rs = rm.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    sb.AppendLine("ROOM " + rm.name + " c=" + b.center.ToString("F1") + " s=" + b.size.ToString("F1"));
                    // place camera like gameplay: offset from room center toward -z and up, keeping gameplay rotation
                    var kids = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Timmy_Archer").FirstOrDefault();
                    Vector3 focus = new Vector3(b.center.x, 0.8f, 0f);
                    cam.transform.rotation = cr;
                    cam.transform.position = focus + (cp - (kids ? kids.position : Vector3.zero));
                    Shot(cam, "a" + ac + "_" + rm.name + ".png");
                }
                cam.transform.position = cp; cam.transform.rotation = cr;
                Shot(cam, "a" + ac + "_start.png");
            }
            catch (System.Exception e) { sb.AppendLine("EX " + e); }
        }
        File.WriteAllText(O + "snap.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
