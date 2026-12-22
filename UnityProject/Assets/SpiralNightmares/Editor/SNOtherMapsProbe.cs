using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using System.Text;
using System.IO;
public static class SNOtherMapsProbe
{
    public static void Candy()
    {
        EditorSceneManager.OpenScene(SNOtherMapsTestBuilder.CandyScene);
        var sb = new StringBuilder();
        foreach (var n in new[] { "Floor_1_-8", "BackDado_0", "BackWall_0", "Ground_0", "Belt_0", "Timmy_Archer", "Kaya_Tinkerer", "LeftWall_0" })
        {
            var go = GameObject.Find(n);
            if (!go) { sb.AppendLine("NOP " + n); continue; }
            var rs = go.GetComponentsInChildren<Renderer>();
            foreach (var r in rs)
                sb.AppendLine($"{n} rend={r.name} active={r.gameObject.activeInHierarchy} bounds={r.bounds} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "@" + m.shader.name + " cull=" + (m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "?") + " tex=" + (m.mainTexture ? m.mainTexture.name : "none") : "null"))} pos={r.transform.position} rot={r.transform.eulerAngles} scale={r.transform.lossyScale}");
        }
        var all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        sb.AppendLine("renderers " + all.Length);
        var g = all.Where(r => r.name.StartsWith("Ground") || r.transform.root.name.Contains("Surroundings")).ToArray();
        if (g.Length > 0) { var b = g[0].bounds; foreach (var r in g) b.Encapsulate(r.bounds); sb.AppendLine("surround bounds " + b + " count " + g.Length); }
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name.StartsWith("Ground_") || t.name.StartsWith("FrontSack") || t.name.StartsWith("BackHall_0") || t.name.StartsWith("FrontWall"))
            {
                var rr = t.GetComponentsInChildren<Renderer>();
                if (rr.Length == 0) continue;
                var bb = rr[0].bounds; foreach (var q in rr) bb.Encapsulate(q.bounds);
                if (t.name == "Ground_0" || (bb.center.x > 15 && bb.center.x < 25 && bb.center.z > -2 && bb.center.z < 20) || t.name.StartsWith("FrontSack"))
                    sb.AppendLine($"POS {t.name} pos={t.position} rot={t.eulerAngles} bounds={bb} active={t.gameObject.activeInHierarchy}");
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/probe_candy.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    public static void MeshInfo()
    {
        var sb = new StringBuilder();
        foreach (var path in new[] { "Assets/SpiralNightmares/Models/OtherMaps/Candy/floor_checker.fbx", "Assets/SpiralNightmares/Models/OtherMaps/Candy/wall_tile_pink.fbx" })
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var m = a as Mesh; if (!m) continue;
                var n = m.normals; int bad = 0; foreach (var v in n) if (float.IsNaN(v.x) || v.sqrMagnitude < 0.5f) bad++;
                sb.AppendLine($"MESH {path} {m.name} verts={m.vertexCount} sub={m.subMeshCount} normals={n.Length} badNormals={bad} tris={m.triangles.Length/3} indexFormat={m.indexFormat} colors={m.colors.Length} sample={string.Join(" ", m.colors.Take(6).Select(c=>c.ToString()))} distinct={m.colors.Distinct().Count()}");
            }
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/meshinfo.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    public static void MeshDump()
    {
        var sb = new StringBuilder();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath("Assets/SpiralNightmares/Models/OtherMaps/Candy/floor_checker.fbx"))
        {
            var m = a as Mesh; if (!m) continue;
            var v = m.vertices; var t = m.triangles; var uv = m.uv;
            sb.AppendLine("bounds " + m.bounds);
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 A = v[t[i]], B = v[t[i+1]], C = v[t[i+2]];
                float e = Mathf.Max((A-B).magnitude, Mathf.Max((B-C).magnitude, (A-C).magnitude));
                Vector2 ua = uv[t[i]], ub = uv[t[i+1]], uc = uv[t[i+2]];
                sb.AppendLine($"T {i/3} A={A} B={B} C={C} maxedge={e:F3} uv={ua} {ub} {uc}");
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/meshdump.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
