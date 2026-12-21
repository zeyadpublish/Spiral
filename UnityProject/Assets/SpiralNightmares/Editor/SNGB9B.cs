using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB9B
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
    static int Black(Texture2D t){ int n=0; foreach (var c in t.GetPixels()) if (c.r+c.g+c.b < 0.012f) n++; return n; }
    static void Save(Camera cam, string n){ File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/b_" + n + ".png", Grab(cam).EncodeToPNG()); sb.AppendLine(n + " black=" + Black(gtex)); }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/b.txt", sb.ToString());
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
        foreach (var nm in new[] { "Backdrop_North_7", "Backdrop_North_10" })
        {
            var c = bd.transform.Find(nm);
            sb.AppendLine(nm + " pos=" + c.position.ToString("F1") + " rot=" + c.eulerAngles.ToString("F0") + " scale=" + c.lossyScale.ToString("F2"));
            foreach (var r in c.GetComponentsInChildren<Renderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                sb.AppendLine("  renderer " + r.name + " type=" + r.GetType().Name + " mesh=" + (mf && mf.sharedMesh ? mf.sharedMesh.name + " verts=" + mf.sharedMesh.vertexCount + " sub=" + mf.sharedMesh.subMeshCount : "none") + " mats=" + r.sharedMaterials.Length);
                if (mf && mf.sharedMesh)
                {
                    var m = mf.sharedMesh;
                    var nrm = m.normals; var uv = m.uv;
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        var idx = m.GetIndices(s);
                        var us = idx.Select(i => uv[i]).ToArray();
                        sb.AppendLine($"    sub{s} mat={(s < r.sharedMaterials.Length && r.sharedMaterials[s] ? r.sharedMaterials[s].name : "?")} tris={idx.Length/3} uvmin={us.Min(u=>u.x):F2},{us.Min(u=>u.y):F2} uvmax={us.Max(u=>u.x):F2},{us.Max(u=>u.y):F2}");
                    }
                }
                foreach (var m in r.sharedMaterials) if (m) sb.AppendLine("    mat " + m.name + " shader=" + m.shader.name + " cull=" + (m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "") + " surf=" + (m.HasProperty("_Surface") ? m.GetFloat("_Surface").ToString() : "") + " keywords=" + string.Join("|", m.shaderKeywords));
            }
        }
        // tests
        var targets = new[] { "Backdrop_North_7", "Backdrop_North_10" }.Select(n => bd.transform.Find(n)).ToArray();
        // unlit white
        var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit")); unlit.SetColor("_BaseColor", Color.white);
        var saved = targets.Select(t => t.GetComponentsInChildren<Renderer>().Select(r => r.sharedMaterials).ToArray()).ToArray();
        foreach (var t in targets) foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => unlit).ToArray();
        Save(cam, "unlitwhite");
        for (int i = 0; i < targets.Length; i++) { var rs = targets[i].GetComponentsInChildren<Renderer>(); for (int j = 0; j < rs.Length; j++) rs[j].sharedMaterials = saved[i][j]; }
        // ambient white
        var amb = RenderSettings.ambientLight; var mode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.white;
        Save(cam, "ambientwhite");
        RenderSettings.ambientLight = amb; RenderSettings.ambientMode = mode;
        // flip normals? cull off
        foreach (var t in targets) foreach (var r in t.GetComponentsInChildren<Renderer>()) { var ms = r.materials; foreach (var m in ms) if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0); }
        Save(cam, "culloff");
        // per-submesh id colors (unlit)
        {
            var cols = new[] { Color.red, Color.green, Color.blue, Color.yellow };
            foreach (var t in targets) foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int j = 0; j < ms.Length; j++) { ms[j] = new Material(Shader.Find("Universal Render Pipeline/Unlit")); ms[j].SetColor("_BaseColor", cols[j % 4]); }
                r.sharedMaterials = ms;
            }
            Save(cam, "subids");
            for (int i = 0; i < targets.Length; i++) { var rs = targets[i].GetComponentsInChildren<Renderer>(); for (int j = 0; j < rs.Length; j++) rs[j].sharedMaterials = saved[i][j]; }
            // lit with texture removed
            foreach (var t in targets) foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var ms = r.materials;
                foreach (var m in ms) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.gray); }
            }
            Save(cam, "notex");
            for (int i = 0; i < targets.Length; i++) { var rs = targets[i].GetComponentsInChildren<Renderer>(); for (int j = 0; j < rs.Length; j++) rs[j].sharedMaterials = saved[i][j]; }
        }

    }
}
