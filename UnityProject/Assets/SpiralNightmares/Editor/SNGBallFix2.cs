using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallFix2
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_acts/";
    const string MD = "Assets/SpiralNightmares/Materials/Backdrop/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(960, 540, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        Object.DestroyImmediate(rt);
    }
    static string Key(Renderer r, int i) { return PP(r.transform) + "#" + i; }
    public static void Run()
    {
        const string PF = "Assets/SpiralNightmares/Prefabs/VoidBackdrop_OutsideSet.prefab";
        Directory.CreateDirectory(MD);
        var map = new Dictionary<string, string>();
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var vb = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t => t.name == "VoidBackdrop_OutsideSet");
            var saved = new Dictionary<Material, string>();
            foreach (var r in vb.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i]; if (!m) continue;
                    if (!saved.ContainsKey(m))
                    {
                        string ap = AssetDatabase.GetAssetPath(m);
                        if (string.IsNullOrEmpty(ap) || ap.EndsWith(".unity"))
                        {
                            ap = MD + m.name.Replace('/', '_') + ".mat";
                            if (!File.Exists(ap)) AssetDatabase.CreateAsset(new Material(m), ap);
                        }
                        saved[m] = ap;
                    }
                    map[Key(r, i)] = saved[m];
                }
            }
            AssetDatabase.SaveAssets();
            sb.AppendLine("A1 map entries=" + map.Count + " mats=" + string.Join(",", saved.Values.Distinct()));
        }
        catch (System.Exception e) { sb.AppendLine("EX1 " + e); }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PF);
        foreach (char ac in "234")
        {
            try
            {
                var sc = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
                var vbt = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "VoidBackdrop_OutsideSet");
                if (!vbt) { var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab); inst.name = "VoidBackdrop_OutsideSet"; vbt = inst.transform; }
                int ok = 0, miss = 0;
                foreach (var r in vbt.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        string ap; if (map.TryGetValue(Key(r, i), out ap)) { ms[i] = AssetDatabase.LoadAssetAtPath<Material>(ap); ok++; } else miss++;
                    }
                    r.sharedMaterials = ms;
                }
                sb.AppendLine("A" + ac + " backdrop mats assigned=" + ok + " missing=" + miss);
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.StartsWith("FG_")))
                    if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); sb.AppendLine("A" + ac + " disabled " + PP(t)); }
                EditorSceneManager.MarkSceneDirty(sc);
                bool sv = EditorSceneManager.SaveScene(sc);
                sb.AppendLine("A" + ac + " saved=" + sv);
                var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
                var kids = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Timmy_Archer").FirstOrDefault();
                var cp = cam.transform.position; var cr = cam.transform.rotation;
                var rooms = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, "^Room[0-9]")).OrderBy(t => t.name).ToList();
                foreach (var rm in rooms)
                {
                    var rs = rm.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.magnitude < 60f && !r.transform.IsChildOf(vbt)).ToArray();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    Vector3 focus = new Vector3(b.center.x, 0.8f, 0f);
                    if (rm.name.StartsWith("Room1")) { var fl = rs.Where(r => r.bounds.size.x > 5 && r.bounds.size.y < 1.5f).ToArray(); if (fl.Length > 0) { var fb = fl[0].bounds; foreach (var r in fl) fb.Encapsulate(r.bounds); focus.x = fb.min.x + 5f; } }
                    cam.transform.rotation = cr;
                    cam.transform.position = focus + (cp - (kids ? kids.position : Vector3.zero));
                    Shot(cam, "c" + ac + "_" + rm.name + ".png");
                    // second view from the middle of the room for room1
                    if (rm.name.StartsWith("Room1")) { cam.transform.position = new Vector3(b.center.x, 0.8f, 0f) + (cp - (kids ? kids.position : Vector3.zero)); Shot(cam, "c" + ac + "_Room1_mid.png"); }
                }
            }
            catch (System.Exception e) { sb.AppendLine("EX " + ac + " " + e); }
        }
        File.WriteAllText(O + "fix2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
