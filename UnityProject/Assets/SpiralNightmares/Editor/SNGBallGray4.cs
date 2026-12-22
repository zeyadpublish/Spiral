using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallGray4
{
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
        var cp = cam.transform.position;
        var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
        foreach (var r in all)
        {
            var b = r.bounds; b.Expand(0.6f);
            if (!b.Contains(cp) && Vector3.Distance(b.ClosestPoint(cp), cp) > 2.5f) continue;
            sb.AppendLine(r.transform.name + " parent=" + (r.transform.parent ? r.transform.parent.name : "-") + " b=" + r.bounds + " active=" + r.gameObject.activeInHierarchy);
            if (!r.gameObject.activeInHierarchy) continue;
            r.enabled = false; Shot(cam, "n2_" + r.transform.name + ".png"); r.enabled = true;
        }
        File.WriteAllText("/workspace/spiral-nightmares/_acts/gray4.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
