using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB11Fix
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
        sb.AppendLine(name + " blackpx=" + px.Count(c => c.r + c.g + c.b < 0.024f));
    }
    static string PathOf(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/f11.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static void Go()
    {
        var lit = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SpiralNightmares/Models/Chapter1/Textures/OG_Tree_Dead_A__Bark_BackdropLit.png");
        sb.AppendLine("lit tex " + (lit ? "ok" : "MISSING"));
        string[] scenes = { "SN_Ch1_Act1_SunkenNecropolis", "SN_Ch1_Act2_SunkenNecropolis", "SN_Ch1_Act3_SunkenNecropolis", "SN_Ch1_Act4_SunkenNecropolis", "SN_Phase1_Temple", "SN_Phase1_StreamAnnex" };
        foreach (var sn in scenes)
        {
            string path = "Assets/SpiralNightmares/Scenes/" + sn + ".unity";
            if (!File.Exists(path)) { sb.AppendLine("missing " + path); continue; }
            var scene = EditorSceneManager.OpenScene(path);
            int nb = 0, nm = 0;
            var done = new System.Collections.Generic.HashSet<Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                bool backdrop = false; var t = r.transform;
                while (t) { if (t.name == "VoidBackdrop_OutsideSet") backdrop = true; t = t.parent; }
                if (backdrop)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!m || done.Contains(m)) continue;
                        done.Add(m);
                        if (m.name.StartsWith("Bark"))
                        {
                            if (lit) { m.SetTexture("_BaseMap", lit); if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", lit); }
                            m.SetColor("_EmissionColor", new Color(0.55f, 0.5f, 0.45f));
                            m.EnableKeyword("_EMISSION");
                        }
                        else
                        {
                            var bt = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                            if (bt) { m.SetTexture("_EmissionMap", bt); m.SetColor("_EmissionColor", new Color(0.42f, 0.44f, 0.46f)); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
                        }
                        EditorUtility.SetDirty(m); nb++;
                    }
                }
                string pn = PathOf(r.transform);
                if (pn.Contains("Mausoleum") || pn.Contains("CryptLarge"))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!m || done.Contains(m)) continue;
                        done.Add(m);
                        if (m.HasProperty("_BaseColor")) { var c = m.GetColor("_BaseColor"); m.SetColor("_BaseColor", new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.62f, c.a)); EditorUtility.SetDirty(m); nm++; }
                    }
                }
            }
            sb.AppendLine(sn + " backdropMats=" + nb + " mausoleumMatsDarkened=" + nm);
            // audit crosses
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                string n = tr.name.ToLower();
                if ((n.Contains("cross") && !n.Contains("crossbeam") && !n.Contains("crossing"))) sb.AppendLine(sn + " CROSSNAME " + PathOf(tr) + " active=" + tr.gameObject.activeInHierarchy);
            }
            if (sn == "SN_Ch1_Act1_SunkenNecropolis")
            {
                var cam = Camera.main;
                // what is in front of the camera at the bottom of the frame
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                {
                    var c = r.bounds.center;
                    if (c.z < -6.5f && r.gameObject.activeInHierarchy) sb.AppendLine("FRONT " + PathOf(r.transform) + " c=" + c.ToString("F1") + " e=" + r.bounds.extents.ToString("F1") + " mats=" + string.Join("|", r.sharedMaterials.Select(m => m ? m.name : "null")));
                }
                var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
                var views = new (string, Vector3, Vector3)[] {
                    ("f11_f450", new Vector3(6.7f, 4.2f, -1.4f), new Vector3(10.0f, 0.8f, 8.0f)),
                    ("f11_f780", new Vector3(22.2f, 5.1f, -4.6f), new Vector3(26.5f, 0.8f, 4.1f)),
                    ("f11_f1260", new Vector3(45.0f, 4.0f, -8.3f), new Vector3(49.9f, 0.8f, -2.5f)),
                    ("f11_f1620", new Vector3(55.0f, 6.9f, -8.3f), new Vector3(59.0f, 0.8f, -0.5f)),
                };
                foreach (var v in views) { cam.transform.position = v.Item2; cam.transform.rotation = Quaternion.LookRotation(v.Item3 - v.Item2); cam.fieldOfView = 45; Save(cam, v.Item1); }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
