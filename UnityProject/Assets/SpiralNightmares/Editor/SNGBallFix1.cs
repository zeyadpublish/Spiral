using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallFix1
{
    static StringBuilder sb = new StringBuilder();
    static string O = "/workspace/spiral-nightmares/_acts/";
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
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
        const string PF = "Assets/SpiralNightmares/Prefabs/VoidBackdrop_OutsideSet.prefab";
        Directory.CreateDirectory("Assets/SpiralNightmares/Prefabs");
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var vb = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t => t.name == "VoidBackdrop_OutsideSet");
            sb.AppendLine("A1 vb pos=" + vb.position.ToString("F2") + " rot=" + vb.eulerAngles.ToString("F1") + " scale=" + vb.lossyScale.ToString("F2") + " parent=" + (vb.parent ? PP(vb.parent) : "-") + " children=" + vb.childCount);
            var crossNames = vb.GetComponentsInChildren<Transform>(true).Where(t => t.name.ToLower().Contains("cross")).Select(t => t.name).ToList();
            sb.AppendLine("A1 vb cross-named: " + string.Join(",", crossNames));
            if (!File.Exists(PF)) PrefabUtility.SaveAsPrefabAsset(vb.gameObject, PF);
        }
        catch (System.Exception e) { sb.AppendLine("EX1 " + e); }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PF);
        foreach (char ac in "234")
        {
            try
            {
                EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
                var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
                if (!all.Any(t => t.name == "VoidBackdrop_OutsideSet") && prefab)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    inst.name = "VoidBackdrop_OutsideSet";
                    sb.AppendLine("A" + ac + " backdrop added children=" + inst.transform.childCount);
                }
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.StartsWith("FG_")))
                { sb.AppendLine("A" + ac + " FG " + PP(t) + " active=" + t.gameObject.activeSelf); if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); sb.AppendLine("   disabled"); } }
                EditorSceneManager.SaveOpenScenes();
                var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
                var kids = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Timmy_Archer").FirstOrDefault();
                var cp = cam.transform.position; var cr = cam.transform.rotation;
                var rooms = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, "^Room[0-9]")).OrderBy(t => t.name).ToList();
                foreach (var rm in rooms)
                {
                    var rs = rm.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.magnitude < 60f && !r.transform.IsChildOf(GameObject.Find("VoidBackdrop_OutsideSet").transform)).ToArray();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    Vector3 focus = new Vector3(b.center.x, 0.8f, 0f);
                    if (rm.name.StartsWith("Room1")) { var fl = rs.Where(r => r.bounds.size.x > 5 && r.bounds.size.y < 1.5f).ToArray(); if (fl.Length > 0) { var fb = fl[0].bounds; foreach (var r in fl) fb.Encapsulate(r.bounds); focus.x = fb.min.x + 5f; sb.AppendLine("A" + ac + " r1 floors=" + fl.Length + " fb=" + fb); } }
                    cam.transform.rotation = cr;
                    cam.transform.position = focus + (cp - (kids ? kids.position : Vector3.zero));
                    Shot(cam, "b" + ac + "_" + rm.name + ".png");
                    sb.AppendLine("A" + ac + " " + rm.name + " focus=" + focus.ToString("F1") + " b=" + b);
                }
            }
            catch (System.Exception e) { sb.AppendLine("EX " + ac + " " + e); }
        }
        File.WriteAllText(O + "fix1.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
