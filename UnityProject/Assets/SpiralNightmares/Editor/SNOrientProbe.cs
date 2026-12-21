using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNOrientProbe
{
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (var path in new[] { "Assets/SpiralNightmares/Models/Maps/Modular/MR_Column_Whole.fbx", "Assets/SpiralNightmares/Models/Maps/Modular/MR_Temple_Stair.fbx", "Assets/SpiralNightmares/Models/Props/MagicMirror_Portal.fbx", "Assets/SpiralNightmares/Models/Props/SpiralStatue_Jizo.fbx", "Assets/SpiralNightmares/Models/Props/Umbrella.fbx", "Assets/SpiralNightmares/Models/Maps/DarkTemple.fbx" })
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            sb.Append(Path.GetFileName(path)).Append(" rootRot=").Append(src.transform.localRotation.eulerAngles.ToString("F1")).Append(" scale=").Append(src.transform.localScale.ToString("F3")).Append("\n");
            foreach (var mf in src.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; var b = m.bounds;
                // world-space (relative to root) size
                var pts = new Vector3[8];
                for (int i = 0; i < 8; i++) { var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); pts[i] = src.transform.InverseTransformPoint(mf.transform.TransformPoint(c)); }
                var mn = pts[0]; var mx = pts[0]; foreach (var p in pts) { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
                sb.Append("   ").Append(mf.name).Append(" size=").Append((mx - mn).ToString("F2")).Append(" min=").Append(mn.ToString("F2")).Append("\n");
            }
        }
        var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Phase1_StreamAnnex.unity");
        foreach (var r in scene.GetRootGameObjects())
            foreach (var rr in r.GetComponentsInChildren<Renderer>())
                sb.Append("annex ").Append(rr.name).Append(" b=").Append(rr.bounds.min.ToString("F2")).Append("..").Append(rr.bounds.max.ToString("F2")).Append("\n");
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/orient.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
