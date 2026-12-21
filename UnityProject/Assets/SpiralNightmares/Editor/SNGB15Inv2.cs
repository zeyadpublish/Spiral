using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Inv2
{
    static StringBuilder sb = new StringBuilder();
    static string P(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
                var b = r.bounds;
                var mats = r.sharedMaterials.Select(m => m == null ? "null" : m.name + ":" + (m.mainTexture ? m.mainTexture.name : "NOTEX") + ":" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : ""));
                sb.AppendLine($"{P(r.transform)} | c={b.center.ToString("F2")} s={b.size.ToString("F2")} | {string.Join(";", mats)}");
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/inv2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
