using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB7Audit
{
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    static Texture BaseTex(Material m)
    {
        if (!m) return null;
        foreach (var pn in new[]{"_BaseMap","_MainTex","_BaseColorMap"})
            if (m.HasProperty(pn) && m.GetTexture(pn)) return m.GetTexture(pn);
        return null;
    }
    public static void Run()
    {
        var sb = new StringBuilder();
        var scenes = Directory.GetFiles("Assets/SpiralNightmares/Scenes", "*.unity");
        foreach (var s in scenes)
        {
            EditorSceneManager.OpenScene(s);
            sb.AppendLine("=== " + s);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).OrderBy(x => P(x.transform)))
            {
                Mesh mesh = null;
                var mf = r.GetComponent<MeshFilter>(); if (mf) mesh = mf.sharedMesh;
                var smr = r as SkinnedMeshRenderer; if (smr) mesh = smr.sharedMesh;
                string src = mesh ? AssetDatabase.GetAssetPath(mesh) : "";
                var mats = r.sharedMaterials;
                var info = string.Join(" | ", mats.Select(m => m ? m.name + ":" + m.shader.name + ":tex=" + (BaseTex(m) ? BaseTex(m).name : "NONE") + ":col=" + (m.HasProperty("_BaseColor") ? ColorUtility.ToHtmlStringRGB(m.GetColor("_BaseColor")) : "-") : "NULLMAT"));
                bool gray = mats.Any(m => !m || !BaseTex(m));
                sb.AppendLine((gray ? "GRAY " : "OK   ") + P(r.transform) + " [" + r.GetType().Name + "] act=" + r.gameObject.activeInHierarchy + " en=" + r.enabled + " src=" + Path.GetFileName(src) + " mesh=" + (mesh ? mesh.name : "-") + " uv=" + (mesh ? mesh.uv.Length : 0) + " sub=" + (mesh ? mesh.subMeshCount : 0) + " c=" + r.bounds.center.ToString("F1") + " e=" + r.bounds.extents.ToString("F1") + " mats=" + info);
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_gb7/audit.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
