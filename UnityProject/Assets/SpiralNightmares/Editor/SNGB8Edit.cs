using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB8Edit
{
    static StringBuilder sb = new StringBuilder();
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    static Texture2D Grab(Camera cam)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        return tex;
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        var cam = Camera.main;
        var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
        var views = new (string, Vector3, Vector3)[] {
            ("f460", new Vector3(8.0f, 7.0f, -4.7f), new Vector3(7.6f, 0.8f, 5.3f)),
            ("f780", new Vector3(22.2f, 5.1f, -4.6f), new Vector3(26.5f, 0.8f, 4.1f)),
        };
        foreach (var v in views)
        {
            cam.transform.position = v.Item2;
            cam.transform.rotation = Quaternion.LookRotation(v.Item3 - v.Item2);
            cam.fieldOfView = 45;
            var tex = Grab(cam);
            File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/edit_" + v.Item1 + ".png", tex.EncodeToPNG());
            var px = tex.GetPixels();
            var counts = new System.Collections.Generic.Dictionary<string,int>();
            for (int y = 0; y < 720; y += 5) for (int x = 0; x < 1280; x += 5)
            {
                var c = px[y*1280+x];
                if (c.r + c.g + c.b > 0.03f) continue;
                var ray = cam.ScreenPointToRay(new Vector3(x, y, 0));
                string best = "none"; float bd = float.MaxValue;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    if (r.bounds.IntersectRay(ray, out float d) && d < bd) { bd = d; best = P(r.transform); }
                }
                counts[best] = counts.ContainsKey(best) ? counts[best] + 1 : 1;
            }
            sb.AppendLine("== " + v.Item1);
            foreach (var kv in counts.OrderByDescending(k => k.Value).Take(15)) sb.AppendLine($"black {kv.Value} {kv.Key}");
        }
        {
            cam.transform.position = new Vector3(22.2f, 5.1f, -4.6f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(26.5f, 0.8f, 4.1f) - cam.transform.position);
            var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled).ToArray();
            var tex0 = Grab(cam); var px0 = tex0.GetPixels();
            var groups = all.GroupBy(r => { var t = r.transform; while (t.parent && t.parent.parent) t = t.parent; return P(t); }).ToList();
            foreach (var g in groups)
            {
                foreach (var r in g) r.enabled = false;
                var px1 = Grab(cam).GetPixels();
                int changed = 0, blackGone = 0;
                for (int i = 0; i < px0.Length; i += 3) { bool b0 = px0[i].r+px0[i].g+px0[i].b < 0.03f; bool diff = Mathf.Abs(px0[i].r-px1[i].r)+Mathf.Abs(px0[i].g-px1[i].g)+Mathf.Abs(px0[i].b-px1[i].b) > 0.02f; if (diff) changed++; if (b0 && !diff) blackGone++; }
                if (changed > 20) sb.AppendLine($"hide {g.Key}: changed={changed} blackPixelsUnchanged={blackGone}");
                foreach (var r in g) r.enabled = true;
            }
            // hide each backdrop child
            var bd = GameObject.Find("VoidBackdrop_OutsideSet");
            foreach (Transform c in bd.transform)
            {
                var rs = c.GetComponentsInChildren<Renderer>();
                foreach (var r in rs) r.enabled = false;
                var px1 = Grab(cam).GetPixels();
                int changed = 0;
                for (int i = 0; i < px0.Length; i += 3) { if (Mathf.Abs(px0[i].r-px1[i].r)+Mathf.Abs(px0[i].g-px1[i].g)+Mathf.Abs(px0[i].b-px1[i].b) > 0.02f) changed++; }
                if (changed > 5) sb.AppendLine($"hideChild {c.name}: changed={changed}");
                foreach (var r in rs) r.enabled = true;
            }
            foreach (var r in bd.GetComponentsInChildren<Renderer>()) r.enabled = false;
            File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/edit_f780_nobd.png", Grab(cam).EncodeToPNG());
            foreach (var r in bd.GetComponentsInChildren<Renderer>()) r.enabled = true;
        }
        // backdrop tree materials
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            if (r.name.Contains("Backdrop_WestTree") || r.transform.parent && r.transform.parent.name.Contains("Backdrop_WestTree") || P(r.transform).Contains("Backdrop_North"))
            {
                sb.AppendLine("R " + P(r.transform) + " b=" + r.bounds.min.ToString("F1") + ".." + r.bounds.max.ToString("F1") + " mats=" + string.Join(",", r.sharedMaterials.Select(m => m ? m.name + ":" + m.shader.name + ":" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "") + ":tex=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") : "null")));
            }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/edit.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
