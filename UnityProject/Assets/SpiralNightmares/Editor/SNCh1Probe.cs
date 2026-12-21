using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SNCh1Probe
{
    public static void Run()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        foreach (var root in scene.GetRootGameObjects()) Dump(root.transform, 0, sb);
        sb.AppendLine("== materials");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (!m) { sb.AppendLine("NULLMAT " + r.name); continue; }
                sb.AppendLine("MAT " + PathOf(r.transform) + " | " + m.name + " | " + AssetDatabase.GetAssetPath(m) + " | shader=" + m.shader.name + " | color=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-") + " | enabled=" + r.enabled);
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_ch1/logs/probe2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static string PathOf(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void Dump(Transform t, int d, StringBuilder sb)
    {
        if (t.name.StartsWith("Floor_") || t.name.StartsWith("Water_")) return;
        var all = t.GetComponentsInChildren<Renderer>();
        string b = "";
        if (all.Length > 0) { var bb = all[0].bounds; foreach (var r in all) bb.Encapsulate(r.bounds); b = " B=" + bb.min.ToString("F1") + ".." + bb.max.ToString("F1"); }
        var dp = t.GetComponent<UnityEngine.Rendering.Universal.DecalProjector>();
        if (dp) b += " decal size=" + dp.size + " fwd=" + t.forward.ToString("F2");
        sb.Append(new string(' ', d * 2)).Append(t.name).Append(" @").Append(t.position.ToString("F1")).Append(b).Append(t.gameObject.activeInHierarchy ? "" : " INACTIVE").Append('\n');
        if (d < 3) foreach (Transform c in t) Dump(c, d + 1, sb);
    }
}
