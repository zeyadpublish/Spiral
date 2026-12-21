using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Inv {
 static StringBuilder sb = new StringBuilder();
 static string PathOf(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
 static string MatInfo(Material m) {
  if (!m) return "null";
  string tex = "none";
  if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")) tex = m.GetTexture("_BaseMap").name;
  string col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "";
  return m.name + ":" + m.shader.name + ":tex=" + tex + ":col=" + col;
 }
 public static void Run() {
  try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
  File.WriteAllText("/workspace/spiral-nightmares/_gb15/inv.txt", sb.ToString());
  EditorApplication.Exit(0);
 }
 static void Go() {
  EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) {
   string p = PathOf(r.transform);
   if (p.Contains("Floor_") || p.Contains("Backdrop") || p.Contains("BackWall") || p.Contains("FrontWall") || p.Contains("Water_")) continue;
   var mf = r.GetComponent<MeshFilter>();
   string mesh = (mf && mf.sharedMesh) ? mf.sharedMesh.name : "-";
   sb.AppendLine(p + " act=" + r.gameObject.activeInHierarchy + " en=" + r.enabled + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2") + " mesh=" + mesh + " mats=" + string.Join("|", r.sharedMaterials.Select(MatInfo)));
  }
  foreach (var d in Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>(FindObjectsInactive.Include))
   sb.AppendLine("DECAL " + PathOf(d.transform) + " act=" + d.gameObject.activeInHierarchy + " en=" + d.enabled + " pos=" + d.transform.position.ToString("F2") + " size=" + d.size.ToString("F2") + " mat=" + (d.material ? d.material.name : "null"));
 }
}
