using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15SnapM
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/m/";
    static void Shot(Vector3 pos, Vector3 look, string name)
    {
        var go = new GameObject("snapcam"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
        var cd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); cd.renderPostProcessing = false;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.035f, 0.075f, 0.08f);
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var b = r.bounds; var p = PP(r.transform);
                string pl = p.ToLower();
                if (p.Contains("GB15") || pl.Contains("candle") || pl.Contains("doll") || p.Contains("TV") || pl.Contains("skeleton") || pl.Contains("bone"))
                    sb.AppendLine((r.gameObject.activeInHierarchy && r.enabled ? "ON  " : "off ") + p + " c=" + b.center.ToString("F2") + " s=" + b.size.ToString("F2") + " rot=" + r.transform.rotation.eulerAngles.ToString("F0") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name : "null")));
            }
            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            foreach (var t in new[] { new Vector3(84.15f, 0.5f, 3.15f), new Vector3(22f, 0.4f, 3.6f), new Vector3(22.5f, 0.3f, 1.8f), new Vector3(54f, 0.4f, 1.5f), new Vector3(103f, 1.4f, 6f) })
            {
                Shot(t - rot * Vector3.forward * 10.5f, t, "gp_" + t.x.ToString("F0") + ".png");
            }
            var doll = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "Doll_R2_GB15");
            if (doll)
            {
                var c = doll.GetComponentInChildren<Renderer>().bounds.center;
                Shot(c + new Vector3(0, 0.6f, -2.2f), c, "doll_minusZ.png");
                Shot(c + new Vector3(0, 0.6f, 2.2f), c, "doll_plusZ.png");
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "snapm.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
