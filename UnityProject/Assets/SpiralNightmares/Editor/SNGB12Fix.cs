using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB12Fix {
 static StringBuilder sb = new StringBuilder();
 static RenderTexture grt; static Texture2D gtex;
 static void Save(Camera cam, string name) {
  if (!grt) grt = new RenderTexture(1280, 720, 24);
  if (!gtex) gtex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
  cam.targetTexture = grt; cam.Render(); cam.Render(); RenderTexture.active = grt;
  gtex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); gtex.Apply();
  cam.targetTexture = null; RenderTexture.active = null;
  File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/" + name + ".png", gtex.EncodeToPNG());
 }
 public static void Run() {
  try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
  File.WriteAllText("/workspace/spiral-nightmares/_gb8/f12.txt", sb.ToString());
  EditorApplication.Exit(0);
 }
 static void Go() {
  string[] scenes = { "SN_Ch1_Act1_SunkenNecropolis", "SN_Ch1_Act2_SunkenNecropolis", "SN_Ch1_Act3_SunkenNecropolis", "SN_Ch1_Act4_SunkenNecropolis", "SN_Phase1_Temple", "SN_Phase1_StreamAnnex" };
  foreach (var sn in scenes) {
   string path = "Assets/SpiralNightmares/Scenes/" + sn + ".unity";
   if (!File.Exists(path)) continue;
   var scene = EditorSceneManager.OpenScene(path);
   int n = 0;
   var map = new Dictionary<Material, Material>();
   foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) {
    string ap = "";
    bool isM = false;
    foreach (var m in r.sharedMaterials) if (m && AssetDatabase.GetAssetPath(m).EndsWith("OG_Mausoleum.fbx")) isM = true;
    if (!isM) continue;
    var ms = r.sharedMaterials;
    for (int i = 0; i < ms.Length; i++) {
     var m = ms[i]; if (!m) continue;
     if (!AssetDatabase.GetAssetPath(m).EndsWith("OG_Mausoleum.fbx")) continue;
     if (!map.ContainsKey(m)) {
      string np = "Assets/SpiralNightmares/Models/Generated/OG_Mausoleum_" + m.name + "_GB12.mat";
      var nm = AssetDatabase.LoadAssetAtPath<Material>(np);
      if (!nm) { nm = new Material(m); AssetDatabase.CreateAsset(nm, np); }
      nm.shader = m.shader; nm.CopyPropertiesFromMaterial(m);
      nm.SetColor("_BaseColor", new Color(0.55f, 0.55f, 0.55f, 1f));
      if (nm.HasProperty("_Smoothness")) nm.SetFloat("_Smoothness", 0.2f);
      EditorUtility.SetDirty(nm);
      map[m] = nm;
     }
     ms[i] = map[m];
    }
    r.sharedMaterials = ms; EditorUtility.SetDirty(r); n++;
   }
   AssetDatabase.SaveAssets();
   sb.AppendLine(sn + " mausoleumRenderers=" + n);
   if (sn == "SN_Ch1_Act1_SunkenNecropolis") {
    var cam = Camera.main;
    var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
    var views = new (string, Vector3, Vector3)[] {
      ("f12_f780", new Vector3(22.2f, 5.1f, -4.6f), new Vector3(26.5f, 0.8f, 4.1f)),
      ("f12_f1260", new Vector3(45.0f, 4.0f, -8.3f), new Vector3(49.9f, 0.8f, -2.5f)),
    };
    foreach (var v in views) { cam.transform.position = v.Item2; cam.transform.rotation = Quaternion.LookRotation(v.Item3 - v.Item2); cam.fieldOfView = 45; Save(cam, v.Item1); }
   }
   EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
  }
 }
}
