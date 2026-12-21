using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB9E
{
    static StringBuilder sb = new StringBuilder();
    static RenderTexture grt; static Texture2D gtex;
    static Color[] Grab(Camera cam)
    {
        if (!grt) grt = new RenderTexture(1280, 720, 24);
        if (!gtex) gtex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = grt; cam.Render(); RenderTexture.active = grt;
        gtex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); gtex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        return gtex.GetPixels();
    }
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/e.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static void Go()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        var cam = Camera.main;
        var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
        cam.transform.position = new Vector3(6.7f, 4.2f, -1.4f);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(10.0f, 0.8f, 8.0f) - cam.transform.position);
        cam.fieldOfView = 45;
        Grab(cam); Grab(cam);
        var px0 = Grab(cam);
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/e_base.png", gtex.EncodeToPNG());
        // region of interest: x 275..365, y image 0..165 -> texture y from bottom = 720-165..720
        System.Func<Color[], int> dark = px => { int n = 0; for (int y = 720-165; y < 720; y++) for (int x = 275; x < 365; x++) { var c = px[y*1280+x]; if (c.r+c.g+c.b < 0.2f) n++; } return n; };
        sb.AppendLine("base dark in ROI " + dark(px0));
        var cf = cam.clearFlags; var bg = cam.backgroundColor;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
        var pm = Grab(cam);
        sb.AppendLine("magenta dark in ROI " + dark(pm));
        cam.backgroundColor = bg; cam.clearFlags = cf;
        var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled).ToArray();
        foreach (var r in all)
        {
            r.enabled = false;
            var px = Grab(cam);
            int changed = 0;
            for (int y = 720-175; y < 720; y++) for (int x = 265; x < 375; x++) { int i = y*1280+x; if (Mathf.Abs(px[i].r-px0[i].r)+Mathf.Abs(px[i].g-px0[i].g)+Mathf.Abs(px[i].b-px0[i].b) > 0.01f) changed++; }
            if (changed > 20) sb.AppendLine($"hide {P(r.transform)} changedROI={changed} darkROI={dark(px)} bounds={r.bounds.center.ToString("F1")}+-{r.bounds.extents.ToString("F1")} mats=" + string.Join(",", r.sharedMaterials.Where(m=>m).Select(m => m.name + "/tex=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none"))));
            r.enabled = true;
        }
    }
}
