using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallGray3
{
    static StringBuilder sb = new StringBuilder();
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_acts/" + name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        Object.DestroyImmediate(rt);
    }
    public static void Run()
    {
        foreach (char ac in "12")
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
            var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
            sb.AppendLine("A" + ac + " cam=" + cam.transform.position.ToString("F2") + " rot=" + cam.transform.eulerAngles.ToString("F1"));
            Shot(cam, "m" + ac + "_startcam.png");
            cam.transform.position = new Vector3(-4f, 7.65f, -18f); cam.transform.rotation = Quaternion.Euler(19.3f, 19.4f, 0f);
            Shot(cam, "m" + ac + "_fixed.png");
            var w = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "Backdrop_West_5_3");
            if (w) foreach (var r in w.GetComponentsInChildren<Renderer>()) sb.AppendLine("A" + ac + " " + PP(r.transform) + " pos=" + r.transform.position.ToString("F2") + " b=" + r.bounds + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + " tex=" + (m.mainTexture ? m.mainTexture.name : "none") + " shader=" + m.shader.name : "null")));
        }
        File.WriteAllText("/workspace/spiral-nightmares/_acts/gray3.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
