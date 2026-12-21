using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SNAnnexProbe
{
    public static void Run()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Phase1_StreamAnnex.unity");
        foreach (var root in scene.GetRootGameObjects())
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            sb.Append(r.name).Append(" pos=").Append(r.transform.position.ToString("F2")).Append(" rot=").Append(r.transform.eulerAngles.ToString("F1")).Append(" bounds=").Append(r.bounds.min.ToString("F2")).Append("..").Append(r.bounds.max.ToString("F2"));
            if (mf && mf.sharedMesh) sb.Append(" submeshes=").Append(mf.sharedMesh.subMeshCount);
            sb.Append("\n");
            foreach (var m in r.sharedMaterials)
            {
                if (!m) { sb.Append("   null mat\n"); continue; }
                sb.Append("   mat ").Append(m.name).Append(" shader=").Append(m.shader.name);
                foreach (var prop in m.GetTexturePropertyNames()) { var t = m.GetTexture(prop); if (t) sb.Append(" ").Append(prop).Append("=").Append(t.name); }
                if (m.HasProperty("_BaseColor")) sb.Append(" color=").Append(m.GetColor("_BaseColor"));
                if (m.HasProperty("_Surface")) sb.Append(" surface=").Append(m.GetFloat("_Surface")).Append(" alphaClip=").Append(m.GetFloat("_AlphaClip")).Append(" cull=").Append(m.HasProperty("_Cull") ? m.GetFloat("_Cull") : -1);
                sb.Append("\n");
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/annex.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
