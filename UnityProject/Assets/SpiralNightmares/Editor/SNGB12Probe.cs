using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB12Probe {
 public static void Run() {
  var sb = new StringBuilder();
  EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) {
    string path = r.name; var t = r.transform.parent; while (t) { path = t.name + "/" + path; t = t.parent; }
    if (!(path.Contains("Mausoleum") || path.Contains("Crypt"))) continue;
    foreach (var m in r.sharedMaterials) if (m) sb.AppendLine(path + " | " + m.name + " | " + AssetDatabase.GetAssetPath(m) + " base=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-") + " emis=" + (m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString() : "-") + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString() : "-") + " kw=" + string.Join(",", m.shaderKeywords));
  }
  foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) sb.AppendLine("LIGHT " + l.name + " " + l.type + " i=" + l.intensity + " pos=" + l.transform.position.ToString("F1") + " range=" + l.range + " col=" + l.color);
  File.WriteAllText("/workspace/spiral-nightmares/_gb8/p12.txt", sb.ToString());
  EditorApplication.Exit(0);
 }
}
