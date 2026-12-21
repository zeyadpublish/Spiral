using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap11
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/o/";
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
    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var ti = AssetImporter.GetAtPath("Assets/SpiralNightmares/Resources/SN_NextWorld_Act2.png") as TextureImporter;
            if (ti) { ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
            sb.AppendLine("tex import " + (ti != null));

            // rounded headstone: too tall after swap10 (1.73 vs old 1.05). Scale to about 1.2 tall, keep textured.
            var hs = Find("Headstone_R2_4_GB15");
            if (hs)
            {
                var b = WB(hs);
                sb.AppendLine("hs before " + b.center.ToString("F2") + "/" + b.size.ToString("F2"));
                float k = 1.2f / b.size.y;
                hs.transform.localScale *= k;
                var b2 = WB(hs);
                hs.transform.position += new Vector3(b.center.x - b2.center.x, b.min.y - b2.min.y, b.center.z - b2.center.z);
                sb.AppendLine("hs after " + WB(hs).center.ToString("F2") + "/" + WB(hs).size.ToString("F2"));
            }
            // broken headstone model reads as a flat slab plus a floating piece: swap it for the standing gothic headstone
            var sk = Find("SkullStone_R3_GB15");
            string gpath = null;
            foreach (var g in AssetDatabase.FindAssets("OG_Headstone_Gothic t:Model")) { var pp = AssetDatabase.GUIDToAssetPath(g); if (Path.GetFileName(pp) == "OG_Headstone_Gothic.fbx") gpath = pp; }
            sb.AppendLine("gothic " + gpath);
            if (sk && gpath != null)
            {
                var b0 = WB(sk);
                var c = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(gpath));
                c.name = "SkullStone_R3_GB15b"; c.transform.SetParent(sk.transform.parent, true);
                var hs4 = Find("Headstone_R2_4_GB15");
                if (hs4) c.transform.rotation = hs4.transform.rotation;
                var cb = WB(c);
                c.transform.localScale *= 1.1f / Mathf.Max(0.01f, cb.size.y);
                var donors = new System.Collections.Generic.Dictionary<string, Material>();
                if (hs4) foreach (var rr in hs4.GetComponentsInChildren<Renderer>(true)) foreach (var m in rr.sharedMaterials) if (m && !donors.ContainsKey(m.name)) donors[m.name] = m;
                foreach (var rr in c.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = rr.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) if (ms[i] && !ms[i].mainTexture && donors.ContainsKey(ms[i].name)) ms[i] = donors[ms[i].name];
                    rr.sharedMaterials = ms;
                    sb.AppendLine("  mat " + string.Join(";", rr.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
                }
                cb = WB(c);
                c.transform.position += new Vector3(b0.center.x - cb.center.x, b0.min.y - cb.min.y, b0.center.z - cb.center.z);
                sk.SetActive(false);
                sb.AppendLine("skull replaced " + WB(c).center.ToString("F2") + "/" + WB(c).size.ToString("F2"));
            }
            var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
            var t = new Vector3(26.9f, 0.5f, 5.2f); Shot(t - rot * Vector3.forward * 5f, t, "o2_hs4.png");
            t = new Vector3(31.5f, 0.5f, -5.8f); Shot(t - rot * Vector3.forward * 5f, t, "o2_skull3.png");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("SAVED");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swap11.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
