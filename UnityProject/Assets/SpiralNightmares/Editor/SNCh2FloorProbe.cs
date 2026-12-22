using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNCh2FloorProbe {
  public static void Run() {
    var sb = new StringBuilder();
    foreach (int a in new[]{1,3}) {
      EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch2_Act" + a + "_CandyFactory.unity");
      foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) {
        if (!(t.name.StartsWith("Divider") || t.name.StartsWith("Gate_"))) continue;
        var b = t.position;
        if (!(b.x > 40 && b.x < 50)) continue;
        if (!(b.x > 40 && b.x < 50)) continue;
        var rs = t.GetComponentsInChildren<Renderer>();
        var bb = rs.Length > 0 ? rs[0].bounds : new Bounds();
        foreach (var r in rs) bb.Encapsulate(r.bounds);
        sb.AppendLine($"A{a} {t.name} pos={t.position.ToString("F2")} rot={t.eulerAngles.ToString("F0")} scale={t.lossyScale.ToString("F2")} bounds c={bb.center.ToString("F2")} s={bb.size.ToString("F2")} mats={string.Join(",", rs.SelectMany(r=>r.sharedMaterials).Select(m=>m?m.name:"null"))} shadow={string.Join(",",rs.Select(r=>r.shadowCastingMode))}");
      }
    }
    File.WriteAllText("/workspace/spiral-nightmares/_ch2/floorprobe.txt", sb.ToString());
    EditorApplication.Exit(0);
  }
}
