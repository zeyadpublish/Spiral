using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Diag9
{
    static StringBuilder sb = new StringBuilder();
    static void Shot(Camera cam, string path)
    {
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
    }
    static string P2(Transform t){string s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s;}
    static void Dump(string name)
    {
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            if (r.name != name || !P2(r.transform).StartsWith("Terrain")) continue;
            var m = r.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices;
            sb.AppendLine($"== {name} pos={r.transform.position.ToString("F3")}");
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var idx = m.GetIndices(s);
                var ys = new SortedDictionary<string, int>();
                for (int k = 0; k < idx.Length; k += 3)
                {
                    var a = r.transform.TransformPoint(v[idx[k]]); var b = r.transform.TransformPoint(v[idx[k+1]]); var c = r.transform.TransformPoint(v[idx[k+2]]);
                    var n = Vector3.Cross(b - a, c - a).normalized;
                    string key = $"ny={n.y:F2} y={(a.y+b.y+c.y)/3f:F3}";
                    ys[key] = ys.ContainsKey(key) ? ys[key] + 1 : 1;
                }
                sb.AppendLine($"  sub {s}"); foreach (var kv in ys) sb.AppendLine("    " + kv.Key + " x" + kv.Value);
            }
        }
    }
    public static void Run()
    {
        string O = "/workspace/spiral-nightmares/_gb15/k/";
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            Dump("Water_10_2"); Dump("Floor_20_2"); Dump("Floor_18_3");
            Camera cam = null;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) if (!cam && c.gameObject.activeInHierarchy && c.enabled && !c.name.Contains("Mirror") && !c.name.Contains("Refl")) cam = c;
            cam.transform.position = new Vector3(50f, 5.5f, -9f); cam.transform.LookAt(new Vector3(52f, 0f, 0f));
            Shot(cam, O + "d9_base.png");
            var waters = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.name.StartsWith("Water_")).ToList();
            var orig = waters.Select(r => r.sharedMaterials).ToList();
            var invis = new Material(Shader.Find("Universal Render Pipeline/Lit")); invis.SetFloat("_Surface", 1); invis.SetColor("_BaseColor", new Color(0,0,0,0));
            // variant A: hide sub 1 (pool water) only
            for (int i = 0; i < waters.Count; i++) { var ms = (Material[])orig[i].Clone(); if (ms.Length > 1) ms[1] = invis; waters[i].sharedMaterials = ms; }
            Shot(cam, O + "d9_nosub1.png");
            // variant B: hide sub 0 only
            for (int i = 0; i < waters.Count; i++) { var ms = (Material[])orig[i].Clone(); ms[0] = invis; waters[i].sharedMaterials = ms; }
            Shot(cam, O + "d9_nosub0.png");
            for (int i = 0; i < waters.Count; i++) waters[i].sharedMaterials = orig[i];
            // variant C: raise water by 0.03
            foreach (var w in waters) w.transform.position += Vector3.up * 0.03f;
            Shot(cam, O + "d9_raise.png");
            foreach (var w in waters) w.transform.position -= Vector3.up * 0.03f;
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "diag9.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
