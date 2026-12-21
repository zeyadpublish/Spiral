using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallSwapA2
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_acts/";
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(960, 540, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        Object.DestroyImmediate(rt);
    }
    public static void Run()
    {
        try
        {
            var sc = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act2_SunkenNecropolis.unity");
            var old = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "CryptSmall_A2R4");
            var existing = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "GB_Crypt_A2R4");
            if (old && !existing)
            {
                var rs = old.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SpiralNightmares/Models/Chapter1/HK_crypt.fbx");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                go.name = "GB_Crypt_A2R4";
                go.transform.SetParent(old.parent, true);
                var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/SpiralNightmares/Models/Chapter1/GB15/GB15_HoaKit.mat");
                if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SpiralNightmares/Models/Chapter1/Textures/HK_crypt__halloweenbits_texture.png")); AssetDatabase.CreateAsset(mat, "Assets/SpiralNightmares/Models/Chapter1/GB15/GB15_HoaKit.mat"); }
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = mat; r.sharedMaterials = ms; }
                go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                var nrs = go.GetComponentsInChildren<Renderer>();
                var nb = nrs[0].bounds; foreach (var r in nrs) nb.Encapsulate(r.bounds);
                float s = 2.9f / Mathf.Max(nb.size.x, nb.size.z);
                go.transform.localScale = Vector3.one * s;
                nrs = go.GetComponentsInChildren<Renderer>(); nb = nrs[0].bounds; foreach (var r in nrs) nb.Encapsulate(r.bounds);
                go.transform.position += new Vector3(b.center.x - nb.center.x, b.min.y - nb.min.y, b.center.z - nb.center.z);
                sb.AppendLine("placed GB_Crypt_A2R4 old b=" + b + " new size=" + nb.size + " scale=" + s + " mat=" + mat.name + " tex=" + (mat.GetTexture("_BaseMap") ? mat.GetTexture("_BaseMap").name : "none"));
                sb.AppendLine("old colliders=" + string.Join(",", old.GetComponentsInChildren<Collider>().Select(c => c.GetType().Name)) + " old children=" + old.childCount);
                foreach (var r in rs) r.enabled = false;
                if (rs.Length == 0) old.gameObject.SetActive(false);
            }
            else sb.AppendLine("skip old=" + (old ? "y" : "n") + " existing=" + (existing ? "y" : "n"));
            EditorSceneManager.MarkSceneDirty(sc);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(sc));
            var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
            var kids = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Timmy_Archer");
            Vector3 off = cam.transform.position - (kids ? kids.position : Vector3.zero);
            var tgt = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name == "CryptSmall_A2R4");
            Vector3 c = tgt.position;
            var g2 = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "GB_Crypt_A2R4");
            if (g2) { var rr = g2.GetComponentsInChildren<Renderer>(); var bb = rr[0].bounds; foreach (var r in rr) bb.Encapsulate(r.bounds); c = bb.center; }
            cam.transform.position = new Vector3(c.x, 0.8f, c.z) + off * 0.55f;
            Shot(cam, "e2_Crypt_A2R4.png");
            cam.transform.position = new Vector3(c.x, 0.8f, c.z) + off;
            Shot(cam, "e2_Crypt_A2R4_far.png");
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "swapa2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
