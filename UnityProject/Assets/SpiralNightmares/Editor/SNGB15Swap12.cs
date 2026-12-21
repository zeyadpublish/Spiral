using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap12
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/p2/";
    static string FindAsset(string file)
    { foreach (var g in AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(file) + " t:Model")) { var p = AssetDatabase.GUIDToAssetPath(g); if (Path.GetFileName(p) == file) return p; } return null; }
    static GameObject Find(string name)
    { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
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
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render(); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
    static Dictionary<string, Material> donors = new Dictionary<string, Material>();
    static void FixMats(GameObject c)
    {
        foreach (var r in c.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) if (ms[i] && !ms[i].mainTexture && donors.ContainsKey(ms[i].name)) ms[i] = donors[ms[i].name];
            r.sharedMaterials = ms;
            sb.AppendLine("  mat " + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") + "/" + m.shader.name : "null")));
        }
    }
    static GameObject Replace(GameObject old, string file, string newName, float height)
    {
        var path = FindAsset(file);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var ob = WB(old);
        var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
        c.name = newName; c.transform.SetParent(old.transform.parent, true);
        var cb = WB(c);
        if (cb.size.y < Mathf.Max(cb.size.x, cb.size.z) * 0.5f) { c.transform.rotation = Quaternion.Euler(-90, 0, 0) * c.transform.rotation; cb = WB(c); sb.AppendLine("  uprighted"); }
        c.transform.localScale *= height / Mathf.Max(0.001f, cb.size.y);
        FixMats(c);
        cb = WB(c);
        c.transform.position += new Vector3(ob.center.x - cb.center.x, ob.min.y - cb.min.y, ob.center.z - cb.center.z);
        old.SetActive(false);
        sb.AppendLine("REPLACE " + old.name + " " + ob.center.ToString("F2") + "/" + ob.size.ToString("F2") + " -> " + c.name + " " + WB(c).center.ToString("F2") + "/" + WB(c).size.ToString("F2") + " src " + path);
        return c;
    }
    public static void Run()
    {
        Directory.CreateDirectory(O);
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                foreach (var m in r.sharedMaterials) if (m && m.mainTexture && !donors.ContainsKey(m.name)) donors[m.name] = m;
            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            var cands = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t => t.name.StartsWith("Candles_") && t.name.Contains("_GB15")).ToList();
            foreach (var t in cands) sb.AppendLine("cand active " + t.name + " " + WB(t.gameObject).center.ToString("F2") + "/" + WB(t.gameObject).size.ToString("F2"));
            foreach (var t in cands)
            {
                var c = Replace(t.gameObject, "SH_candles.fbx", t.name + "_S", 0.62f);
                var cc = WB(c).center; Shot(cc - rot * Vector3.forward * 3.2f, cc, "cand_" + t.name + ".png");
            }
            var lan = Find("Lantern_R7_GB15");
            if (lan && lan.activeInHierarchy)
            {
                var c = Replace(lan, "SH_lantern.fbx", "Lantern_R7_GB15b", 0.8f);
                var cc = WB(c).center; Shot(cc - rot * Vector3.forward * 3.2f, cc, "lantern.png");
                Shot(cc - rot * Vector3.forward * 8f, cc, "lantern_wide.png");
            }
            else sb.AppendLine("lantern missing/inactive");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("SAVED");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swap12.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
