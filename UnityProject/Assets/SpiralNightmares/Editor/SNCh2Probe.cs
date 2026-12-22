using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEngine;
public static class SNCh2Probe {
  public static void Run() {
    var sb = new StringBuilder();
    foreach (var pack in new[]{"Candy","CartoonFactory","MillFloor","AIK","OGAIndustrial","PolyHaven","Facade","Warehouse"}) {
      string dir = "Assets/SpiralNightmares/Models/OtherMaps/" + pack;
      foreach (var f in Directory.GetFiles(dir).Where(f => f.EndsWith(".fbx") || f.EndsWith(".obj")).OrderBy(f=>f)) {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\','/'));
        if (!src) continue;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { sb.AppendLine(pack + "/" + Path.GetFileName(f) + " NORENDER"); Object.DestroyImmediate(go); continue; }
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var mats = string.Join(",", rs.SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? "["+m.GetTexture("_BaseMap").name+"]" : "[notex]")).Distinct());
        sb.AppendLine($"{pack}/{Path.GetFileName(f)} size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) center=({b.center.x:F2},{b.center.y:F2},{b.center.z:F2}) min=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2}) rootRot={go.transform.rotation.eulerAngles} rootScale={go.transform.localScale.x:F2} mats={mats} meshes={string.Join("|", rs.Select(r=>r.name).Take(8))}");
        Object.DestroyImmediate(go);
      }
    }
    foreach (var p in new[]{"Assets/SpiralNightmares/Models/Props/Lever.fbx","Assets/SpiralNightmares/Models/Props/MagicMirror_Portal.fbx","Assets/SpiralNightmares/Models/Props/Crate.fbx","Assets/SpiralNightmares/Models/Props/Valve.fbx","Assets/SpiralNightmares/Models/Chapter1/DOLL_ichimatsu.fbx","Assets/SpiralNightmares/Models/Chapter1/SH_crate.fbx","Assets/SpiralNightmares/Models/Chapter1/TQ_ArtifactDrawerCabinet.fbx","Assets/SpiralNightmares/Models/Chapter1/SH_floor_grate.fbx"}) {
      var src = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!src) { sb.AppendLine("MISSING " + p); continue; }
      var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
      var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      sb.AppendLine($"{p} size={b.size} min={b.min} mats={string.Join(",", rs.SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name))}");
      Object.DestroyImmediate(go);
    }
    File.WriteAllText("/workspace/spiral-nightmares/_ch2/probe.txt", sb.ToString());
    EditorApplication.Exit(0);
  }
}
