using System.IO; using System.Text; using System.Linq;
using UnityEditor; using UnityEngine;
public static class SNGB15Diag14
{
    public static void Run()
    {
        var sb = new StringBuilder();
        try
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (r.name != "Water_10_2") continue;
                var m = r.GetComponent<MeshFilter>().sharedMesh;
                sb.AppendLine("mesh " + m.name + " verts=" + m.vertexCount + " readable=" + m.isReadable);
                var v = m.vertices; var uv = m.uv; var n = m.normals;
                for (int i = 0; i < v.Length; i++) sb.AppendLine($"v{i} {v[i].ToString("F3")} uv={(uv.Length>i?uv[i].ToString("F3"):"-")} n={(n.Length>i?n[i].ToString("F2"):"-")}");
                for (int s = 0; s < m.subMeshCount; s++) sb.AppendLine("sub " + s + ": " + string.Join(",", m.GetIndices(s)));
                sb.AppendLine("colors " + m.colors.Length + " uv2 " + m.uv2.Length);
                break;
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/k/diag14.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
