using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Snap5
{
    static StringBuilder sb = new StringBuilder();
    static string P(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static GameObject Find(string name) { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
    static void Shot(Camera cam, string path, Vector3 pos, Vector3 look)
    {
        cam.transform.position = pos; cam.transform.LookAt(look);
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
    }
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var camGo = new GameObject("SnapCam"); var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var gw = Find("GraveWall_R1"); var c = gw.GetComponentInChildren<Renderer>().bounds.center;
            Shot(cam, "/workspace/spiral-nightmares/_gb15/k/wall_before.png", c + new Vector3(0.3f, 1.2f, -3.2f), c);
            var hs = Find("Headstone_R2_3"); var h = hs.GetComponentInChildren<Renderer>().bounds.center;
            Shot(cam, "/workspace/spiral-nightmares/_gb15/k/hs3_before.png", h + new Vector3(-1.5f, 1.0f, -2.6f), h);
            var ln = Find("Lantern_R7"); var l = ln.GetComponentInChildren<Renderer>().bounds.center;
            Shot(cam, "/workspace/spiral-nightmares/_gb15/k/lantern_before.png", l + new Vector3(0.2f, 0.6f, -1.6f), l);
            // list renderers overlapping gravewall bounds
            var gb = gw.GetComponentInChildren<Renderer>().bounds; gb.Expand(0.05f);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) if (r.bounds.Intersects(gb)) sb.AppendLine("overlap wall: " + P(r.transform) + " active=" + r.gameObject.activeInHierarchy + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2"));
            var hb = hs.GetComponentInChildren<Renderer>().bounds; hb.Expand(0.05f);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) if (r.bounds.Intersects(hb)) sb.AppendLine("overlap hs3: " + P(r.transform) + " active=" + r.gameObject.activeInHierarchy + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2"));
            foreach (var r in ln.GetComponentsInChildren<Renderer>(true)) sb.AppendLine("lantern child: " + P(r.transform) + " active=" + r.gameObject.activeInHierarchy + " en=" + r.enabled + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name + "/q" + m.renderQueue + "/" + string.Join(",", m.shaderKeywords) : "null")));
            var lb = ln.GetComponentInChildren<Renderer>().bounds; lb.Expand(0.05f);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) if (r.bounds.Intersects(lb)) sb.AppendLine("overlap lantern: " + P(r.transform) + " active=" + r.gameObject.activeInHierarchy + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2"));
            foreach (var mf in gw.GetComponentsInChildren<MeshFilter>()) { var m = mf.sharedMesh; sb.AppendLine("wall mesh colors=" + m.colors.Length + " uv=" + m.uv.Length + " sub=" + m.subMeshCount); }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/k/snap5.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
