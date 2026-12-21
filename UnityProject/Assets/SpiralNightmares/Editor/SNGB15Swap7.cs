using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap7
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_gb15/m/";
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
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var path = FindAsset("HK_candle_triple.fbx");
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            sb.AppendLine("src " + path);
            // donor material with halloweenbits texture
            Material donor = null;
            foreach (var g in AssetDatabase.FindAssets("t:Material"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m && m.mainTexture && m.mainTexture.name.Contains("halloweenbits")) { donor = m; break; }
            }
            sb.AppendLine("donor " + (donor ? donor.name + " " + donor.shader.name : "null"));
            var olds = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t => t.name.StartsWith("Candles_") && t.name.EndsWith("_GB15")).ToList();
            foreach (var ot in olds)
            {
                var old = ot.gameObject;
                var ob = WB(old);
                var c = (GameObject)PrefabUtility.InstantiatePrefab(src);
                c.name = old.name + "_T"; c.transform.SetParent(old.transform.parent, true);
                var cb = WB(c);
                if (cb.size.y < Mathf.Max(cb.size.x, cb.size.z) * 0.6f) { c.transform.rotation = Quaternion.Euler(-90, 0, 0) * c.transform.rotation; cb = WB(c); }
                float s = ob.size.y / Mathf.Max(0.001f, cb.size.y);
                c.transform.localScale *= s;
                foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) if (donor && (!ms[i] || !ms[i].mainTexture)) ms[i] = donor;
                    r.sharedMaterials = ms;
                    sb.AppendLine("  mat " + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "null")));
                }
                cb = WB(c);
                c.transform.position += new Vector3(ob.center.x - cb.center.x, ob.min.y - cb.min.y, ob.center.z - cb.center.z);
                old.SetActive(false);
                sb.AppendLine("REPLACE " + old.name + " " + ob.center.ToString("F2") + "/" + ob.size.ToString("F2") + " -> " + WB(c).center.ToString("F2") + "/" + WB(c).size.ToString("F2"));
                var rot = Quaternion.Euler(18.5f, 19.6f, 0f);
                var t = WB(c).center;
                Shot(t - rot * Vector3.forward * 4.5f, t, "cand_" + old.name + ".png");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("SAVED");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swap7.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
