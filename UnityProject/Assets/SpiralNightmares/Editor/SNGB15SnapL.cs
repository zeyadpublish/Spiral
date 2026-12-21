using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15SnapL
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/l/";
    static void Shot(Vector3 pos, Vector3 look, string name)
    {
        var go = new GameObject("snapcam"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
        var cd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); cd.renderPostProcessing = false;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.035f, 0.075f, 0.08f);
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
    static GameObject Find(string name)
    { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var n in new[] { "GraveTable_R2_Coffin_GB15b", "Coffin_R4_GB15b", "DollShrine_R7_GB15", "RetroTV_R6_GB15", "Doll_R2_GB15", "Candles_R8_GB15" })
            {
                var g = Find(n); if (!g) { sb.AppendLine("missing " + n); continue; }
                var b = WB(g); sb.AppendLine(n + " " + b.center.ToString("F2") + "/" + b.size.ToString("F2") + " active=" + g.activeInHierarchy);
                float d = Mathf.Max(2.5f, b.size.magnitude * 1.6f);
                Shot(b.center + new Vector3(-d * 0.35f, d * 0.55f, -d * 0.8f), b.center, n + ".png");
            }
            // gameplay-like views
            Shot(new Vector3(23f - 5.4f, 4.0f, 1.8f - 8.7f), new Vector3(23f, 0.5f, 1.8f), "game_r2.png");
            Shot(new Vector3(54f - 5.4f, 4.0f, -1f - 8.7f), new Vector3(54f, 0.5f, 1f), "game_r4.png");
            Shot(new Vector3(93f - 5.4f, 4.0f, 0f - 8.7f), new Vector3(93f, 0.5f, 2f), "game_r6.png");
            Shot(new Vector3(99f - 5.4f, 4.0f, 0f - 8.7f), new Vector3(99f, 0.5f, 2f), "game_r7.png");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "snapl.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
