using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SNFCProbe2
{
    public static void Coast()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Test_Coast.unity");
        var sb = new StringBuilder();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            var b = r.bounds;
            string path = r.name; for (var t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            sb.AppendLine($"{path} c={b.center} e={b.extents} mat={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}");
        }
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            sb.AppendLine($"CAM {c.name} {c.transform.position} {c.transform.eulerAngles} fov={c.fieldOfView}");
        File.WriteAllText("/workspace/spiral-nightmares/_maps2/fc/coast_all.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
