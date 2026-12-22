using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallNW
{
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
        var sb = new StringBuilder();
        foreach (char ac in "34")
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
            var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
            float oldFov = cam.fieldOfView;
            // low, eye-ish view across the entry room toward the back wall
            cam.fieldOfView = 50f;
            cam.transform.position = new Vector3(7f, 2.2f, -7.5f);
            cam.transform.LookAt(new Vector3(9f, 1.2f, 5f));
            Shot(cam, "/workspace/spiral-nightmares/_acts/nw" + ac + "_a.png", 768, 1024);
            cam.transform.position = new Vector3(4f, 3.0f, -6f);
            cam.transform.LookAt(new Vector3(10f, 1.0f, 4f));
            Shot(cam, "/workspace/spiral-nightmares/_acts/nw" + ac + "_b.png", 768, 1024);
            cam.fieldOfView = oldFov;
        }
        File.WriteAllText("/workspace/spiral-nightmares/_acts/nw.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
