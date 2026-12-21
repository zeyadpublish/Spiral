using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB9Probe
{
    static StringBuilder sb = new StringBuilder();
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    const int W=1280,H=720;
    static RenderTexture grt; static Texture2D gtex;
    static Texture2D Grab(Camera cam)
    {
        if (!grt) grt = new RenderTexture(W, H, 24);
        if (!gtex) gtex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var rt = grt;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = gtex;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        return tex;
    }
    static int Black(Color[] px){ int n=0; foreach(var c in px) if (c.r+c.g+c.b < 0.012f) n++; return n; }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/p9.txt", sb.ToString());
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
        sb.AppendLine("clear " + cam.clearFlags + " " + cam.backgroundColor + " far " + cam.farClipPlane + " near " + cam.nearClipPlane + " mask " + cam.cullingMask);
        Grab(cam); Grab(cam);
        var t0 = Grab(cam); var px0 = t0.GetPixels();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/p9_base.png", t0.EncodeToPNG());
        sb.AppendLine("base black " + Black(px0));
        var cf = cam.clearFlags; var bg = cam.backgroundColor;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
        var t1 = Grab(cam); var px1 = t1.GetPixels();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/p9_magenta.png", t1.EncodeToPNG());
        int mag = 0; foreach (var c in px1) if (c.r > 0.6f && c.b > 0.6f && c.g < 0.3f) mag++;
        sb.AppendLine("magenta pixels " + mag + " black " + Black(px1));
        cam.clearFlags = cf; cam.backgroundColor = bg;

        var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled).ToArray();
        // per top-level group
        var groups = all.GroupBy(r => r.transform.root.name + (r.transform.parent && r.transform.parent != r.transform.root ? "/" + TopChild(r.transform) : "")).ToList();
        foreach (var g in groups)
        {
            foreach (var r in g) r.enabled = false;
            var px = Grab(cam).GetPixels();
            int b = Black(px); int changed = 0;
            for (int i = 0; i < px.Length; i += 2) if (Mathf.Abs(px[i].r-px0[i].r)+Mathf.Abs(px[i].g-px0[i].g)+Mathf.Abs(px[i].b-px0[i].b) > 0.02f) changed++;
            if (changed > 10 || b != Black(px0)) sb.AppendLine($"hide {g.Key} n={g.Count()}: black={b} changed={changed}");
            foreach (var r in g) r.enabled = true;
        }
        var bd = GameObject.Find("VoidBackdrop_OutsideSet");
        foreach (Transform c in bd.transform)
        {
            var rs = c.GetComponentsInChildren<Renderer>();
            foreach (var r in rs) r.enabled = false;
            var px = Grab(cam).GetPixels();
            int dec = 0; for (int i = 0; i < px.Length; i++) { bool b0 = px0[i].r+px0[i].g+px0[i].b < 0.012f; bool b1 = px[i].r+px[i].g+px[i].b < 0.012f; if (b0 && !b1) dec++; }
            if (dec > 30) sb.AppendLine($"child {c.name} removesBlack={dec} bounds={rs[0].bounds.center.ToString("F1")}+-{rs[0].bounds.extents.ToString("F1")} mats=" + string.Join(",", rs.SelectMany(r => r.sharedMaterials).Where(m=>m).Select(m => m.name + "/" + m.shader.name + "/tex=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + "/col=" + (m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").ToString():"")).Distinct()));
            foreach (var r in rs) r.enabled = true;
        }
        foreach (var rr in all.Where(r => P(r.transform).Contains("Room2_Flooded_Gravefield") || P(r.transform).Contains("Room3_Sunken")))
        {
            rr.enabled = false;
            var px = Grab(cam).GetPixels();
            int dec = 0; for (int i = 0; i < px.Length; i++) { bool b0 = px0[i].r+px0[i].g+px0[i].b < 0.012f; bool b1 = px[i].r+px[i].g+px[i].b < 0.012f; if (b0 && !b1) dec++; }
            int inc = 0; for (int i = 0; i < px.Length; i++) { bool b0 = px0[i].r+px0[i].g+px0[i].b < 0.012f; bool b1 = px[i].r+px[i].g+px[i].b < 0.012f; if (!b0 && b1) inc++; }
            if (dec > 30 || inc > 30) sb.AppendLine($"roomobj {P(rr.transform)} removesBlack={dec} addsBlack={inc}");
            rr.enabled = true;
        }
        // list renderers with very dark material color and no texture, and any renderer named odd
        foreach (var r in all)
        {
            foreach (var m in r.sharedMaterials)
            {
                if (!m) { sb.AppendLine("NULLMAT " + P(r.transform)); continue; }
                Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                var tx = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                if (c.maxColorComponent < 0.08f) sb.AppendLine($"DARKMAT {P(r.transform)} mat={m.name} shader={m.shader.name} col={c} tex={(tx?tx.name:"none")} b={r.bounds.center.ToString("F1")}+-{r.bounds.extents.ToString("F1")}");
            }
        }
    }
    static string TopChild(Transform t){ while (t.parent && t.parent.parent) t = t.parent; return t.name; }
}
