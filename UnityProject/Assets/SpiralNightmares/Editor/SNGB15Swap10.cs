using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap10
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/o/";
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
    static Camera cam;
    static void Shot(Vector3 pos, Vector3 look, string name)
    {
        var go = new GameObject("snapcam"); cam = go.AddComponent<Camera>();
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
    static GameObject Replace(string oldName, string file, string newName, float heightScale, bool matchHeight)
    {
        var old = Find(oldName);
        if (!old) { sb.AppendLine("missing old " + oldName); return null; }
        var ob = WB(old);
        sb.AppendLine("old " + oldName + " " + ob.center.ToString("F2") + "/" + ob.size.ToString("F2") + " rot=" + old.transform.rotation.eulerAngles.ToString("F0") + " active=" + old.activeInHierarchy);
        var path = FindAsset(file);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
        c.name = newName; c.transform.SetParent(old.transform.parent, true);
        c.transform.rotation = old.transform.rotation;
        var cb = WB(c);
        sb.AppendLine("  src " + path + " size " + cb.size.ToString("F2"));
        // match the old footprint on the horizontal axes
        float sx = Mathf.Max(ob.size.x, ob.size.z) / Mathf.Max(0.001f, Mathf.Max(cb.size.x, cb.size.z));
        c.transform.localScale *= sx;
        foreach (var r in c.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                var m = ms[i];
                if (m && !m.mainTexture && donors.ContainsKey(m.name)) ms[i] = donors[m.name];
            }
            r.sharedMaterials = ms;
            sb.AppendLine("  mat " + r.name + ": " + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") + "/" + m.shader.name : "null")));
        }
        cb = WB(c);
        c.transform.position += new Vector3(ob.center.x - cb.center.x, ob.min.y - cb.min.y, ob.center.z - cb.center.z);
        old.SetActive(false);
        sb.AppendLine("  placed " + WB(c).center.ToString("F2") + "/" + WB(c).size.ToString("F2"));
        return c;
    }
    public static void Run()
    {
        Directory.CreateDirectory(O);
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                foreach (var m in r.sharedMaterials) if (m && m.mainTexture && !donors.ContainsKey(m.name) && AssetDatabase.GetAssetPath(m).Contains("OG_")) donors[m.name] = m;
            sb.AppendLine("donors " + string.Join(",", donors.Select(d => d.Key + "=" + AssetDatabase.GetAssetPath(d.Value))));
            // mdvl palette objects: log material details
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                foreach (var m in r.sharedMaterials)
                    if (m && m.name == "mdvl_palette")
                    {
                        sb.AppendLine("MDVL " + PP(r.transform) + " active=" + r.gameObject.activeInHierarchy + " shader=" + m.shader.name + " cull=" + (m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "-") + " tex=" + AssetDatabase.GetAssetPath(m.mainTexture));
                        break;
                    }
            Replace("GraveWall_R1", "OG_Wall_Stone.fbx", "GraveWall_R1_GB15", 1f, false);
            Replace("Headstone_R2_4", "OG_Headstone_Rounded.fbx", "Headstone_R2_4_GB15", 1f, false);
            Replace("SkullStone_R3", "OG_Headstone_Broken.fbx", "SkullStone_R3_GB15", 1f, false);
            // pale torn slabs: list renderers near room5 left wall
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled) continue;
                var c = r.bounds.center;
                if ((c.x > 55 && c.x < 70 && c.z > 5) || (c.x < 2 && c.z > -6 && c.z < 6))
                    sb.AppendLine("NEAR " + PP(r.transform) + " c=" + c.ToString("F2") + " s=" + r.bounds.size.ToString("F2") + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
            }
            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            var t = new Vector3(13f, 0.5f, 7.4f); Shot(t - rot * Vector3.forward * 6f, t, "o_wall.png");
            t = new Vector3(26.9f, 0.5f, 5.2f); Shot(t - rot * Vector3.forward * 5f, t, "o_hs4.png");
            t = new Vector3(31.5f, 0.5f, -5.8f); Shot(t - rot * Vector3.forward * 5f, t, "o_skull3.png");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("SAVED");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swap10.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
