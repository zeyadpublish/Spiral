using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap6
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/m/";
    static GameObject Find(string name)
    { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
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
    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var doll = Find("Doll_R2_GB15");
            if (doll) { doll.transform.rotation = Quaternion.Euler(0, 180f, 0) * doll.transform.rotation; sb.AppendLine("doll rot " + doll.transform.rotation.eulerAngles.ToString("F0")); }
            var tv = Find("RetroTV_R6_GB15");
            if (tv)
            {
                var b0 = WB(tv);
                tv.transform.localScale *= 1.35f;
                var b1 = WB(tv);
                tv.transform.position += new Vector3(83.6f - b1.center.x, b0.min.y - b1.min.y, 1.3f - b1.center.z);
                var b2 = WB(tv);
                sb.AppendLine("tv " + b0.center.ToString("F2") + "/" + b0.size.ToString("F2") + " -> " + b2.center.ToString("F2") + "/" + b2.size.ToString("F2"));
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                {
                    var b = r.bounds;
                    if (b.Intersects(new Bounds(b2.center, b2.size + Vector3.one * 0.3f)) && !r.transform.IsChildOf(tv.transform))
                        sb.AppendLine("  overlap " + r.name + " " + b.center.ToString("F2") + "/" + b.size.ToString("F2"));
                }
            }
            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            foreach (var t in new[] { new Vector3(83.6f, 0.5f, 1.3f), new Vector3(22f, 0.4f, 3.6f) })
                Shot(t - rot * Vector3.forward * 10.5f, t, "after_" + t.x.ToString("F0") + ".png");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("SAVED");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swap6.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
