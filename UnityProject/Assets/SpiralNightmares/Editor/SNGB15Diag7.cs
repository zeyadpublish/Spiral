using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Diag7
{
    static StringBuilder sb = new StringBuilder();
    static string P(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Shot(Camera cam, string path)
    {
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
    }
    public static void Run()
    {
        string O = "/workspace/spiral-nightmares/_gb15/k/";
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            Camera cam = null;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) { sb.AppendLine("cam " + P(c.transform) + " active=" + c.gameObject.activeInHierarchy + " en=" + c.enabled + " pos=" + c.transform.position.ToString("F2") + " rot=" + c.transform.eulerAngles.ToString("F1")); if (!cam && c.gameObject.activeInHierarchy && c.enabled && !c.name.Contains("Mirror") && !c.name.Contains("Refl")) cam = c; }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) sb.AppendLine("light " + P(l.transform) + " active=" + l.gameObject.activeInHierarchy + " type=" + l.type + " shadows=" + l.shadows + " inten=" + l.intensity + " bias=" + l.shadowBias + " nbias=" + l.shadowNormalBias);
            sb.AppendLine("quality shadows=" + QualitySettings.shadows + " res=" + QualitySettings.shadowResolution + " dist=" + QualitySettings.shadowDistance + " aa=" + QualitySettings.antiAliasing);
            // floor renderer sample
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r.name.StartsWith("Floor_18_3") || r.name.StartsWith("Water_18_3") || r.name.StartsWith("Floor_20_") || r.name.StartsWith("Water_20_"))
                {
                    sb.AppendLine("== " + P(r.transform) + " active=" + r.gameObject.activeInHierarchy + " c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3") + " recv=" + r.receiveShadows);
                    foreach (var m in r.sharedMaterials) if (m) { sb.Append("   mat " + m.name + " shader=" + m.shader.name + " q=" + m.renderQueue); foreach (var pn in new[] { "_Surface", "_AlphaClip", "_Cutoff", "_Blend", "_Smoothness", "_Metallic" }) if (m.HasProperty(pn)) sb.Append(" " + pn + "=" + m.GetFloat(pn)); sb.AppendLine(); }
                    var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) sb.AppendLine("   mesh " + mf.sharedMesh.name + " verts=" + mf.sharedMesh.vertexCount);
                }
            }
            if (cam)
            {
                Shot(cam, O + "diag_base.png");
                var water = new List<Renderer>();
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)) if (r.name.StartsWith("Water_")) water.Add(r);
                foreach (var r in water) r.enabled = false;
                Shot(cam, O + "diag_nowater.png");
                foreach (var r in water) r.enabled = true;
                var sl = QualitySettings.shadows; QualitySettings.shadows = ShadowQuality.Disable;
                Shot(cam, O + "diag_noshadow.png");
                QualitySettings.shadows = sl;
                sb.AppendLine("water count=" + water.Count + " cam used=" + P(cam.transform));
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "diag7.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
