using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB8Probe
{
    static StringBuilder sb = new StringBuilder();
    static int frames, stage;
    [InitializeOnLoadMethod] static void Init() { EditorApplication.update += Tick; }
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
    static Texture2D Grab(Camera cam)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        return tex;
    }
    static void Tick()
    {
        if (!SessionState.GetBool("gb8probe", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        try {
            if (stage == 0 && frames >= 780) { stage = 1; DoBlack(); DoBow(); Finish(); }
        } catch (System.Exception e) { sb.AppendLine("ERR " + e); Finish(); }
    }
    static void DoBlack()
    {
        var cam = Camera.main;
        sb.AppendLine("cam " + cam.transform.position.ToString("F2") + " rot " + cam.transform.rotation.eulerAngles.ToString("F1"));
        var tex = Grab(cam);
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/black_base.png", tex.EncodeToPNG());
        var px = tex.GetPixels();
        var counts = new System.Collections.Generic.Dictionary<string,int>();
        for (int y = 0; y < 720; y += 6) for (int x = 0; x < 1280; x += 6)
        {
            var c = px[y*1280+x];
            if (c.r + c.g + c.b > 0.03f) continue;
            // screen y from bottom in GetPixels; ScreenPointToRay uses bottom-left too
            var ray = cam.ScreenPointToRay(new Vector3(x, y, 0));
            string key;
            if (Physics.Raycast(ray, out var hit, 500f)) key = "COL " + P(hit.transform);
            else key = "NOCOLLIDER";
            // also renderer bounds intersection
            string best = ""; float bd = float.MaxValue;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled) continue;
                if (r.bounds.IntersectRay(ray, out float d) && d < bd) { bd = d; best = P(r.transform); }
            }
            key += " | bounds:" + best + "@" + bd.ToString("F1");
            counts[key] = counts.ContainsKey(key) ? counts[key] + 1 : 1;
        }
        foreach (var kv in counts.OrderByDescending(k => k.Value).Take(25)) sb.AppendLine($"black {kv.Value} {kv.Key}");
    }
    static void DoBow()
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == "Held_Bow")
            {
                var smr = t.GetComponentInChildren<SkinnedMeshRenderer>();
                sb.AppendLine("BOW " + P(t) + " pos " + t.position.ToString("F2") + " rot " + t.rotation.eulerAngles.ToString("F0") + " lossy " + t.lossyScale.ToString("F2"));
                if (smr) foreach (var m in smr.sharedMaterials)
                {
                    if (!m) continue;
                    sb.AppendLine("  mat " + m.name + " shader " + m.shader.name + " queue " + m.renderQueue + " keywords " + string.Join(",", m.shaderKeywords));
                    foreach (var prop in new[]{"_Surface","_Blend","_SrcBlend","_DstBlend","_ZWrite","_AlphaClip","_Cull","_BaseColor","_Smoothness","_Metallic","_EmissionColor"})
                        if (m.HasProperty(prop)) sb.AppendLine("    " + prop + " = " + (prop.Contains("Color") ? m.GetColor(prop).ToString() : m.GetFloat(prop).ToString()));
                    sb.AppendLine("    baseMap " + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none"));
                }
                if (smr) sb.AppendLine("  smr shadows " + smr.shadowCastingMode + " blends " + smr.sharedMesh.blendShapeCount);
            }
    }
    static void Finish()
    {
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/probe.txt", sb.ToString());
        SessionState.SetBool("gb8probe", false);
        EditorApplication.Exit(0);
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb8probe", true);
        frames = 0; stage = 0;
        EditorApplication.EnterPlaymode();
    }
}
