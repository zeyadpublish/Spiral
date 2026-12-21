using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
using UnityEngine.Rendering.Universal;
public static class SNGB15Decal5
{
    static StringBuilder sb = new StringBuilder();
    static string P(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            foreach (var d in Object.FindObjectsByType<DecalProjector>(FindObjectsInactive.Include))
            {
                var m = d.material;
                sb.AppendLine($"{P(d.transform)} active={d.gameObject.activeInHierarchy} en={d.enabled} pos={d.transform.position.ToString("F2")} size={d.size.ToString("F2")} mat={(m ? m.name + "/" + m.shader.name : "null")} tex={(m && m.mainTexture ? m.mainTexture.name : "none")} fade={d.fadeFactor}");
                if (m) { var sh = m.shader; int n = ShaderUtil.GetPropertyCount(sh); for (int i = 0; i < n; i++) if (ShaderUtil.GetPropertyType(sh, i) == ShaderUtil.ShaderPropertyType.TexEnv) { var tn = ShaderUtil.GetPropertyName(sh, i); var tx = m.GetTexture(tn); sb.AppendLine($"    {tn}={(tx ? tx.name : "null")}"); } }
            }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/k/decal5.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
