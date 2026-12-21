using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB9D
{
    static StringBuilder sb = new StringBuilder();
    static RenderTexture grt; static Texture2D gtex;
    static Texture2D Grab(Camera cam)
    {
        if (!grt) grt = new RenderTexture(1280, 720, 24);
        if (!gtex) gtex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = grt; cam.Render(); RenderTexture.active = grt;
        gtex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); gtex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        return gtex;
    }
    static void Save(Camera cam, string n){ var t = Grab(cam); File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/d_" + n + ".png", t.EncodeToPNG()); int k=0; foreach (var c in t.GetPixels()) if (c.r+c.g+c.b < 0.012f) k++; sb.AppendLine(n + " black=" + k); }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/d.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static void Go()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        var cam = Camera.main;
        var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
        cam.transform.position = new Vector3(22.2f, 5.1f, -4.6f);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(26.5f, 0.8f, 4.1f) - cam.transform.position);
        cam.fieldOfView = 45;
        Grab(cam); Grab(cam);
        Save(cam, "base");
        var bd = GameObject.Find("VoidBackdrop_OutsideSet");
        var rs = bd.GetComponentsInChildren<Renderer>();
        // solid texture test on all backdrop mats
        var solid = new Texture2D(4, 4); var px = Enumerable.Repeat(new Color(0.8f, 0.6f, 0.4f), 16).ToArray(); solid.SetPixels(px); solid.Apply();
        var orig = rs.Select(r => r.sharedMaterials).ToArray();
        foreach (var r in rs) { var ms = r.materials; foreach (var m in ms) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", solid); } r.materials = ms; }
        Save(cam, "solid");
        for (int i = 0; i < rs.Length; i++) rs[i].sharedMaterials = orig[i];
        // tangents
        var c = bd.transform.Find("Backdrop_North_7");
        var mesh = c.GetComponentInChildren<MeshFilter>().sharedMesh;
        var tan = mesh.tangents;
        for (int i = 0; i < tan.Length; i++) if (tan[i].sqrMagnitude < 0.5f || float.IsNaN(tan[i].x)) sb.AppendLine("bad tangent " + i + " " + tan[i]);
        sb.AppendLine("tangent sample " + string.Join(" ", tan.Take(6).Select(t => t.ToString("F2"))));
    }
}
