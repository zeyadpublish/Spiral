using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Act2Shot
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/o/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Shot(Vector3 pos, Vector3 look, float fov, int w, int h, string name)
    {
        var go = new GameObject("snapcam"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
        var cd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); cd.renderPostProcessing = false;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.035f, 0.075f, 0.08f);
        var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render(); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act2_SunkenNecropolis.unity");
            foreach (var n in new[] { "Timmy_Archer", "Kaya_Tinkerer" }) { var g = GameObject.Find(n); if (g) g.SetActive(false); }
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var r in roots) sb.AppendLine("ROOT " + r.name + " " + r.transform.position.ToString("F2"));
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name.Contains("Kaya") || t.name.Contains("Timmy") || t.name.Contains("Spawn")) sb.AppendLine("CHAR " + PP(t) + " " + t.position.ToString("F2") + " active=" + t.gameObject.activeInHierarchy);
            // inventory: untextured / primitive / gray materials
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                sb.AppendLine((r.gameObject.activeInHierarchy && r.enabled ? "ON  " : "off ") + "ALL " + PP(r.transform) + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
                var mf = r.GetComponent<MeshFilter>();
                string mesh = mf && mf.sharedMesh ? mf.sharedMesh.name : (r is SkinnedMeshRenderer sm && sm.sharedMesh ? sm.sharedMesh.name : "-");
                bool prim = mesh == "Cube" || mesh == "Sphere" || mesh == "Cylinder" || mesh == "Capsule" || mesh == "Plane" || mesh == "Quad";
                bool notex = r.sharedMaterials.Any(m => m && !m.mainTexture && !(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")));
                if (prim || notex || r.name.ToLower().Contains("cross"))
                    sb.AppendLine((r.gameObject.activeInHierarchy && r.enabled ? "ON  " : "off ") + (prim ? "PRIM " : "") + (notex ? "NOTEX " : "") + PP(r.transform) + " mesh=" + mesh + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (PP(r.transform).ToLower().Contains("cross")) sb.AppendLine("CROSSNAME " + PP(r.transform));
            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            // Act 2 entrance area views
            var t0 = new Vector3(2f, 0.8f, 0f);
            Shot(t0 - rot * Vector3.forward * 9f, t0, 45f, 1280, 720, "a2_start.png");
            Shot(new Vector3(2f, 1.6f, -4.5f), new Vector3(2.5f, 1.0f, 4f), 50f, 1024, 1024, "a2_nextworld_a.png");
            for (int i = 0; i < 8; i++) { var tt = new Vector3(7.5f + 15f * i, 0.8f, 0f); Shot(tt - rot * Vector3.forward * 11f, tt, 45f, 960, 540, "a2_room" + i + ".png"); }
            Shot(new Vector3(6f, 1.8f, -3f), new Vector3(10f, 1.0f, 4f), 50f, 1024, 1024, "a2_nextworld_b.png");
            for (int i = 2; i <= 6; i++)
            {
                var tt = new Vector3(7.5f + 15f * i, 1.2f, 1.5f);
                var pos = tt + new Vector3(0f, 0.9f, -6.5f);
                Shot(pos, tt + new Vector3(0, -0.2f, 2f), 50f, 768, 1024, "a2_nw" + i + ".png");
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "act2shot.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
