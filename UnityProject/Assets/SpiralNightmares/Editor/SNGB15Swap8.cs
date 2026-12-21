using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap8
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/n/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static string FindAsset(string file)
    { foreach (var g in AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(file) + " t:Model")) { var p = AssetDatabase.GUIDToAssetPath(g); if (Path.GetFileName(p) == file) return p; } return null; }
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static void Shot(Vector3 pos, Vector3 look, string name)
    {
        var go = new GameObject("snapcam"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
        var cd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); cd.renderPostProcessing = false;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.035f, 0.075f, 0.08f);
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
    public static void Run()
    {
        Directory.CreateDirectory(O);
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            // 1) inscriptions: alpha clip so the mostly transparent inscription layer stops painting dark speckles
            var done = new HashSet<Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i];
                    if (!m || m.name != "Inscriptions") continue;
                    if (!done.Contains(m))
                    {
                        m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON");
                        m.SetFloat("_Cutoff", 0.5f);
                        m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450;
                        EditorUtility.SetDirty(m);
                        done.Add(m);
                        sb.AppendLine("clip material " + m.name + " tex=" + (m.mainTexture ? m.mainTexture.name : "none") + " path=" + AssetDatabase.GetAssetPath(m));
                    }
                    sb.AppendLine("  user " + PP(r.transform));
                }
            }
            AssetDatabase.SaveAssets();

            // 2) lanterns: list all lantern-like renderers
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var p = PP(r.transform).ToLower();
                if (p.Contains("lantern") || p.Contains("torch") || p.Contains("brazier"))
                    sb.AppendLine((r.gameObject.activeInHierarchy && r.enabled ? "ON  " : "off ") + "LANTERN " + PP(r.transform) + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
            }

            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            foreach (var t in new[] { new Vector3(22f, 0.4f, 4.5f), new Vector3(16.5f, 0.4f, 4.5f), new Vector3(97.5f, 0.5f, 3.0f) })
                Shot(t - rot * Vector3.forward * 6f, t, "s8_" + t.x.ToString("F0") + "_" + t.z.ToString("F0") + ".png");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("SAVED");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swap8.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
