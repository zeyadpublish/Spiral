using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallClose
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
        var targets = new Dictionary<char, string[]> {
            {'2', new[]{"CryptSmall_A2R4","Crate_Pushable_A2R3","Barrel_A2R1","Chest_Scenery_A2R7","Scaffold_A2R2","Ladder_A2R4"}},
            {'3', new[]{"Crypt_A3R4","Mausoleum_A3R4","RailedGrave_A3R4","GraveTable_A3R2","Bench_A3R6","DollShrine_A3R7","GiantDoll_Patrol_A3R2"}},
            {'4', new[]{"Crypt_A4R4","Cover_Pillar_1","Altar_A4R3","StoneBlock_Pushable_Boss","HangingWeight_Boss","GlassCase_A4R3"}} };
        foreach (var kv in targets)
        {
            try
            {
                EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + kv.Key + "_SunkenNecropolis.unity");
                var cam = Camera.main; if (!cam) cam = Object.FindAnyObjectByType<Camera>();
                var kids = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Timmy_Archer");
                var cp = cam.transform.position; var cr = cam.transform.rotation;
                Vector3 off = cp - (kids ? kids.position : Vector3.zero);
                foreach (var tn in kv.Value)
                {
                    var t = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == tn);
                    if (!t) { sb.AppendLine("missing " + tn); continue; }
                    var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    sb.AppendLine("A" + kv.Key + " " + PP(t) + " b=" + b + " rot=" + t.eulerAngles.ToString("F0") + " comps=" + string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name)));
                    foreach (var r in rs) sb.AppendLine("    " + r.name + " " + r.bounds + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + " shader=" + m.shader.name : "null")));
                    cam.transform.rotation = cr;
                    cam.transform.position = new Vector3(b.center.x, 0.8f, b.center.z) + off * 0.55f;
                    Shot(cam, "d" + kv.Key + "_" + tn + ".png");
                }
            }
            catch (System.Exception e) { sb.AppendLine("EX " + e); }
        }
        File.WriteAllText(O + "close.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
