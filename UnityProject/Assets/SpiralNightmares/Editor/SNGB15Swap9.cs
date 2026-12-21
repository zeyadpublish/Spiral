using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap9
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/n/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static GameObject Find(string name)
    { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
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
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render(); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var old = Find("Lantern_R7");
            var ob = WB(old);
            sb.AppendLine("old " + ob.center.ToString("F2") + "/" + ob.size.ToString("F2") + " rot=" + old.transform.rotation.eulerAngles.ToString("F0"));
            var path = FindAsset("OG_Candle_Lantern.fbx");
            sb.AppendLine("src " + path);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
            c.name = "Lantern_R7_GB15"; c.transform.SetParent(old.transform.parent, true);
            var cb = WB(c);
            sb.AppendLine("new src size " + cb.size.ToString("F2"));
            // upright
            if (cb.size.y < Mathf.Max(cb.size.x, cb.size.z)) { c.transform.rotation = Quaternion.Euler(-90, 0, 0) * c.transform.rotation; cb = WB(c); sb.AppendLine("rotated upright " + cb.size.ToString("F2")); }
            float s = 0.95f / cb.size.y;
            c.transform.localScale *= s;
            // donor materials by name from existing OG lantern post
            var donors = new Dictionary<string, Material>();
            var lp = Find("LanternPost_R1");
            if (lp) foreach (var r in lp.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m && !donors.ContainsKey(m.name)) donors[m.name] = m;
            sb.AppendLine("donors " + string.Join(",", donors.Keys));
            foreach (var r in c.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i];
                    if (m && (!m.mainTexture) && donors.ContainsKey(m.name)) ms[i] = donors[m.name];
                    else if (m && donors.ContainsKey(m.name) && m.mainTexture == null) ms[i] = donors[m.name];
                }
                r.sharedMaterials = ms;
                sb.AppendLine("  mat " + r.name + ": " + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
            }
            cb = WB(c);
            c.transform.position += new Vector3(ob.center.x - cb.center.x, ob.min.y - cb.min.y, ob.center.z - cb.center.z);
            old.SetActive(false);
            sb.AppendLine("placed " + WB(c).center.ToString("F2") + "/" + WB(c).size.ToString("F2"));
            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            var t = new Vector3(22f, 0.4f, 4.5f);
            Shot(t - rot * Vector3.forward * 6f, t, "s9_22.png");
            t = WB(c).center;
            Shot(t - rot * Vector3.forward * 4f, t, "s9_lantern.png");
            t = new Vector3(99f, 0.8f, 4f);
            Shot(t - rot * Vector3.forward * 9f, t, "s9_r7.png");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("SAVED");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swap9.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
