using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Probe5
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
                var b = r.bounds;
                bool near = (b.center.x > 10 && b.center.x < 28 && b.center.z > 3 && b.center.z < 9 && b.center.y < 3) || r.name.Contains("Lantern_R7") || P(r.transform).Contains("Lantern_R7");
                if (!near) continue;
                sb.AppendLine($"== {P(r.transform)} active={r.gameObject.activeInHierarchy} en={r.enabled} c={b.center.ToString("F2")} s={b.size.ToString("F2")} type={r.GetType().Name} shadow={r.shadowCastingMode}");
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) { sb.AppendLine("   null mat"); continue; }
                    sb.Append($"   mat {m.name} shader={m.shader.name} q={m.renderQueue} kw=[{string.Join(",", m.shaderKeywords)}]");
                    foreach (var pn in new[] { "_Surface", "_AlphaClip", "_Cutoff", "_Blend", "_Dither", "_Cull", "_ZWrite" }) if (m.HasProperty(pn)) sb.Append($" {pn}={m.GetFloat(pn)}");
                    if (m.HasProperty("_BaseColor")) sb.Append(" base=" + m.GetColor("_BaseColor"));
                    sb.AppendLine();
                    var sh = m.shader;
                    int n = ShaderUtil.GetPropertyCount(sh);
                    for (int i = 0; i < n; i++) if (ShaderUtil.GetPropertyType(sh, i) == ShaderUtil.ShaderPropertyType.TexEnv) { var tn = ShaderUtil.GetPropertyName(sh, i); var tx = m.GetTexture(tn); if (tx) sb.AppendLine($"      tex {tn}={tx.name} {tx.width}x{tx.height}"); }
                }
                var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) sb.AppendLine($"   mesh {mf.sharedMesh.name} verts={mf.sharedMesh.vertexCount} sub={mf.sharedMesh.subMeshCount}");
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/k/probe5.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
