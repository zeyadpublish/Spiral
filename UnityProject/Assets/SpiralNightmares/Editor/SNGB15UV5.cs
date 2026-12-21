using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15UV5
{
    static StringBuilder sb = new StringBuilder();
    static string P(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static GameObject Find(string name) { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
    static void UV(string name)
    {
        var go = Find(name); if (!go) { sb.AppendLine("missing " + name); return; }
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh; var uv = m.uv;
            sb.AppendLine($"{P(mf.transform)} mesh={m.name} readable={m.isReadable} verts={m.vertexCount} sub={m.subMeshCount}");
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var idx = m.GetIndices(s);
                float minu = 9, maxu = -9, minv = 9, maxv = -9;
                foreach (var i in idx) { minu = Mathf.Min(minu, uv[i].x); maxu = Mathf.Max(maxu, uv[i].x); minv = Mathf.Min(minv, uv[i].y); maxv = Mathf.Max(maxv, uv[i].y); }
                sb.AppendLine($"   sub {s} tris={idx.Length / 3} u={minu:F3}..{maxu:F3} v={minv:F3}..{maxv:F3}");
            }
        }
    }
    public static void Run()
    {
        try { EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity"); foreach (var n in new[] { "GraveWall_R1", "Headstone_R2_3", "Headstone_R2_0", "Lantern_R7", "Headstone_R2_4" }) UV(n); }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/k/uv5.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
