using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGBallInv
{
    static StringBuilder sb = new StringBuilder();
    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static void Run()
    {
        foreach (char ac in "234")
        {
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
            sb.AppendLine("=== ACT " + ac);
            var vb = GameObject.Find("VoidBackdrop_OutsideSet");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).OrderBy(r => PP(r.transform)))
            {
                if (vb && r.transform.IsChildOf(vb.transform)) continue;
                if (r is ParticleSystemRenderer) continue;
                var mf = r.GetComponent<MeshFilter>();
                string mesh = mf && mf.sharedMesh ? mf.sharedMesh.name : (r is SkinnedMeshRenderer sm && sm.sharedMesh ? sm.sharedMesh.name : r.GetType().Name);
                string src = "";
                var pf = PrefabUtility.GetCorrespondingObjectFromSource(r.gameObject);
                if (pf) src = AssetDatabase.GetAssetPath(pf);
                string mats = string.Join(";", r.sharedMaterials.Select(m => m ? m.name + "[" + (m.mainTexture ? m.mainTexture.name : (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "NOTEX")) + (m.HasProperty("_BaseColor") ? " " + ColorUtility.ToHtmlStringRGB(m.GetColor("_BaseColor")) : "") + "]" : "null"));
                sb.AppendLine(PP(r.transform) + " | mesh=" + mesh + " | src=" + src + " | c=" + r.bounds.center.ToString("F1") + " s=" + r.bounds.size.ToString("F1") + " | " + mats);
            }
        }
        File.WriteAllText("/workspace/spiral-nightmares/_acts/inv234.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
