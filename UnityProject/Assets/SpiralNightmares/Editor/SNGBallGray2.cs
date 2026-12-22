using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallGray2
{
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
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act2_SunkenNecropolis.unity");
        var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
        cam.transform.rotation = Quaternion.Euler(19.3f, 19.4f, 0f);
        cam.transform.position = new Vector3(4f, 0.9f, -1f) + (new Vector3(-4f, 7.65f, -18f) - new Vector3(2.5f, 0.9f, -1.0f));
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        var wt = all.First(t => t.name == "Backdrop_WestTree");
        wt.gameObject.SetActive(false); Shot(cam, "h2_noWestTree.png"); wt.gameObject.SetActive(true);
        foreach (var t in all.Where(t => t.parent && t.parent.name == "VoidBackdrop_OutsideSet" && t.gameObject.activeSelf && t.GetComponentsInChildren<Renderer>().Any(r => r.bounds.center.x < 2f && r.bounds.center.z < 4f)).ToList())
        {
            t.gameObject.SetActive(false); Shot(cam, "k2_" + t.name + ".png"); t.gameObject.SetActive(true);
        }
        var vb = all.First(t => t.name == "VoidBackdrop_OutsideSet");
        vb.gameObject.SetActive(false); Shot(cam, "h2_noBackdrop.png"); vb.gameObject.SetActive(true);
        var sb = new StringBuilder();
        foreach (var t in all.Where(t => t.name.StartsWith("FG_") || t.name == "Foreground_OutOfFocus")) sb.AppendLine(t.name + " active=" + t.gameObject.activeInHierarchy);
        File.WriteAllText("/workspace/spiral-nightmares/_acts/gray2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
