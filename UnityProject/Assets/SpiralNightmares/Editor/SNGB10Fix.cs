using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB10Fix
{
    static StringBuilder sb = new StringBuilder();
    static RenderTexture grt; static Texture2D gtex;
    static void Save(Camera cam, string name)
    {
        if (!grt) grt = new RenderTexture(1280, 720, 24);
        if (!gtex) gtex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = grt; cam.Render(); cam.Render(); RenderTexture.active = grt;
        gtex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); gtex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/" + name + ".png", gtex.EncodeToPNG());
        var px = gtex.GetPixels();
        int black = px.Count(c => c.r + c.g + c.b < 0.024f);
        sb.AppendLine(name + " blackpx=" + black);
    }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/f10.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static void Go()
    {
        string[] scenes = { "SN_Ch1_Act1_SunkenNecropolis", "SN_Ch1_Act2_SunkenNecropolis", "SN_Ch1_Act3_SunkenNecropolis", "SN_Ch1_Act4_SunkenNecropolis", "SN_Phase1_Temple", "SN_Phase1_StreamAnnex" };
        foreach (var sn in scenes)
        {
            string path = "Assets/SpiralNightmares/Scenes/" + sn + ".unity";
            if (!File.Exists(path)) { sb.AppendLine("missing " + path); continue; }
            var scene = EditorSceneManager.OpenScene(path);
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                bool backdrop = false; var t = r.transform;
                while (t) { if (t.name == "VoidBackdrop_OutsideSet") backdrop = true; t = t.parent; }
                if (!backdrop) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || !m.name.StartsWith("Bark")) continue;
                    if (m.HasProperty("_EmissionColor") && m.HasProperty("_BaseMap"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                        m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
                        m.SetColor("_EmissionColor", new Color(1.1f, 1.0f, 0.9f));
                        EditorUtility.SetDirty(m);
                        n++;
                    }
                }
            }
            // audit crosses and untextured materials
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
                if (mf.gameObject.activeInHierarchy && mf.name.ToLower().Contains("cross") && !mf.name.Contains("Crossbeam"))
                    sb.AppendLine(sn + " CROSSNAME " + mf.name);
            int untex = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) { sb.AppendLine(sn + " NULLMAT " + r.name); continue; }
                    bool has = (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")) || (m.HasProperty("_MainTex") && m.GetTexture("_MainTex"));
                    if (!has && m.shader && !m.shader.name.Contains("Particle") && !m.shader.name.Contains("Skybox"))
                    { untex++; if (untex <= 25) sb.AppendLine(sn + " UNTEX " + r.name + " mat=" + m.name + " shader=" + m.shader.name); }
                }
            }
            sb.AppendLine(sn + " barkMatsLifted=" + n + " untex=" + untex);
            if (sn == "SN_Ch1_Act1_SunkenNecropolis")
            {
                var cam = Camera.main;
                var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
                var views = new (string, Vector3, Vector3)[] {
                    ("f10_f450", new Vector3(6.7f, 4.2f, -1.4f), new Vector3(10.0f, 0.8f, 8.0f)),
                    ("f10_f780", new Vector3(22.2f, 5.1f, -4.6f), new Vector3(26.5f, 0.8f, 4.1f)),
                    ("f10_f1620", new Vector3(55.0f, 6.9f, -8.3f), new Vector3(59.0f, 0.8f, -0.5f)),
                    ("f10_f2340", new Vector3(91.5f, 4.2f, -8.3f), new Vector3(96.0f, 0.8f, 0.0f)),
                };
                // use saved views from FixUV instead if present
                foreach (var v in views) { cam.transform.position = v.Item2; cam.transform.rotation = Quaternion.LookRotation(v.Item3 - v.Item2); cam.fieldOfView = 45; Save(cam, v.Item1); }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
