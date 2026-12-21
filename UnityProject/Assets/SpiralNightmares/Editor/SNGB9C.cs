using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB9C
{
    static StringBuilder sb = new StringBuilder();
    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/c.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
    static void Go()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        var bd = GameObject.Find("VoidBackdrop_OutsideSet");
        var c = bd.transform.Find("Backdrop_North_7");
        var r = c.GetComponentInChildren<MeshRenderer>();
        var m = r.GetComponent<MeshFilter>().sharedMesh;
        sb.AppendLine("mesh " + m.name + " readable=" + m.isReadable + " colors=" + m.colors.Length + " colors32=" + m.colors32.Length + " normals=" + m.normals.Length + " tangents=" + m.tangents.Length);
        if (m.colors32.Length > 0) sb.AppendLine("colors32 distinct: " + string.Join(",", m.colors32.Select(x => x.ToString()).Distinct().Take(10)));
        var uv = m.uv;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var idx = m.GetIndices(s);
            sb.AppendLine($"sub{s} mat={r.sharedMaterials[s].name}");
            for (int t = 0; t < idx.Length; t += 3)
            {
                sb.AppendLine($"  tri uv {uv[idx[t]]} {uv[idx[t+1]]} {uv[idx[t+2]]} n {m.normals[idx[t]]}");
            }
        }
        foreach (var mat in r.sharedMaterials)
        {
            sb.AppendLine("MAT " + mat.name + " shader=" + mat.shader.name);
            var sh = mat.shader;
            int n = sh.GetPropertyCount();
            for (int i = 0; i < n; i++)
            {
                var pn = sh.GetPropertyName(i);
                var pt = sh.GetPropertyType(i);
                string v = "";
                if (pt == UnityEngine.Rendering.ShaderPropertyType.Color) v = mat.GetColor(pn).ToString();
                else if (pt == UnityEngine.Rendering.ShaderPropertyType.Float || pt == UnityEngine.Rendering.ShaderPropertyType.Range) v = mat.GetFloat(pn).ToString();
                else if (pt == UnityEngine.Rendering.ShaderPropertyType.Texture) { var tx = mat.GetTexture(pn); v = tx ? tx.name + " scale=" + mat.GetTextureScale(pn) + " off=" + mat.GetTextureOffset(pn) : "null"; }
                else if (pt == UnityEngine.Rendering.ShaderPropertyType.Vector) v = mat.GetVector(pn).ToString();
                if (pt == UnityEngine.Rendering.ShaderPropertyType.Texture && v == "null") continue;
                sb.AppendLine("   " + pn + " = " + v);
            }
            sb.AppendLine("   keywords " + string.Join("|", mat.shaderKeywords) + " giFlags " + mat.globalIlluminationFlags);
        }
        sb.AppendLine("lightmaps " + LightmapSettings.lightmaps.Length + " lightmapIndex " + r.lightmapIndex);
    }
}
