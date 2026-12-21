using System.IO; using System.Text; using System.Linq;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Diag8
{
    static StringBuilder sb = new StringBuilder();
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            int cnt = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (!r.name.StartsWith("Water_")) continue;
                cnt++;
                if (cnt > 3) continue;
                var mf = r.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
                sb.AppendLine($"== {r.name} pos={r.transform.position.ToString("F3")} scale={r.transform.lossyScale.ToString("F3")} rot={r.transform.eulerAngles.ToString("F1")} mesh={m.name} verts={m.vertexCount} sub={m.subMeshCount} mats={r.sharedMaterials.Length} readable={m.isReadable}");
                var v = m.vertices; var uv = m.uv;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var idx = m.GetIndices(s);
                    float miny = 9e9f, maxy = -9e9f, minu = 9, maxu = -9, minv = 9, maxv = -9;
                    foreach (var i in idx) { var w = r.transform.TransformPoint(v[i]); miny = Mathf.Min(miny, w.y); maxy = Mathf.Max(maxy, w.y); if (uv.Length > i) { minu = Mathf.Min(minu, uv[i].x); maxu = Mathf.Max(maxu, uv[i].x); minv = Mathf.Min(minv, uv[i].y); maxv = Mathf.Max(maxv, uv[i].y);} }
                    var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                    sb.AppendLine($"   sub {s} tris={idx.Length / 3} worldY={miny:F3}..{maxy:F3} u={minu:F3}..{maxu:F3} v={minv:F3}..{maxv:F3} mat={(mat ? mat.name : "null")} tex={(mat && mat.mainTexture ? mat.mainTexture.name : "none")}");
                }
            }
            sb.AppendLine("water total=" + cnt);
            // floor top heights near water
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (!r.name.StartsWith("Floor_5_0") && !r.name.StartsWith("Floor_5_1")) continue;
                sb.AppendLine($"floor {r.name} bounds y {r.bounds.min.y:F3}..{r.bounds.max.y:F3}");
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/k/diag8.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
