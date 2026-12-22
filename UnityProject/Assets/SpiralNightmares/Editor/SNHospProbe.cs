using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNHospProbe
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Test_Hospital.unity");
        var sb = new StringBuilder();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            var t = r.transform;
            string path = t.name; var p = t.parent; while (p) { path = p.name + "/" + path; p = p.parent; }
            if (!(path.Contains("Surroundings") || path.Contains("Segment_1/Arch") || path.Contains("Sign"))) continue;
            var mf = r.GetComponent<MeshFilter>();
            sb.AppendLine($"{path} | mesh={(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")} | pos={t.position} rot={t.rotation.eulerAngles} lossy={t.lossyScale} | bounds c={r.bounds.center} s={r.bounds.size} | mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")}");
        }
        File.WriteAllText("/workspace/spiral-nightmares/_hosp/probe/probe.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
