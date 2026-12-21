using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class SNGB7Inspect
{
    public static List<List<int>> Components(Mesh m, int sub)
    {
        var tris = m.GetTriangles(sub);
        var v = m.vertices;
        // weld by position
        var key = new Dictionary<Vector3Int, int>();
        int[] weld = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000), Mathf.RoundToInt(v[i].y * 1000), Mathf.RoundToInt(v[i].z * 1000));
            if (!key.ContainsKey(k)) key[k] = i;
            weld[i] = key[k];
        }
        int[] parent = Enumerable.Range(0, v.Length).ToArray();
        System.Func<int, int> find = null;
        find = x => parent[x] == x ? x : parent[x] = find(parent[x]);
        for (int t = 0; t < tris.Length; t += 3)
        {
            int a = weld[tris[t]], b = weld[tris[t + 1]], c = weld[tris[t + 2]];
            parent[find(b)] = find(a); parent[find(c)] = find(a);
        }
        var groups = new Dictionary<int, List<int>>();
        for (int t = 0; t < tris.Length; t += 3)
        {
            int r = find(weld[tris[t]]);
            if (!groups.ContainsKey(r)) groups[r] = new List<int>();
            groups[r].Add(t / 3);
        }
        return groups.Values.OrderByDescending(g => g.Count).ToList();
    }
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (var name in new[] { "OG_Mausoleum", "LG_mausoleum_dome", "SH_altar", "HK_shrine", "LG_crypt" })
        {
            string path = "Assets/SpiralNightmares/Models/Chapter1/" + name + ".fbx";
            var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToList();
            foreach (var m in meshes)
            {
                sb.AppendLine("MODEL " + name + " mesh=" + m.name + " sub=" + m.subMeshCount + " bounds=" + m.bounds);
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var comps = Components(m, s);
                    var tris = m.GetTriangles(s); var v = m.vertices;
                    sb.AppendLine("  sub" + s + " comps=" + comps.Count);
                    int ci = 0;
                    foreach (var c in comps)
                    {
                        var b = new Bounds(v[tris[c[0] * 3]], Vector3.zero);
                        foreach (var ti in c) for (int k = 0; k < 3; k++) b.Encapsulate(v[tris[ti * 3 + k]]);
                        sb.AppendLine($"    comp {ci++} tris={c.Count} min={b.min.ToString("F2")} max={b.max.ToString("F2")} size={b.size.ToString("F2")}");
                    }
                }
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_gb7/inspect.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
