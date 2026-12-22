using UnityEditor; using UnityEngine; using System.Linq;
public static class SNMapProbe {
  public static void Run() {
    foreach (var n in new[]{"Timmy_Archer","Kaya_Tinkerer"}) {
      var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SpiralNightmares/Prefabs/"+n+".prefab");
      var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
      var rs = go.GetComponentsInChildren<Renderer>();
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      Debug.Log($"PROBE {n} size={b.size} scale={go.transform.localScale}");
    }
  }
}
