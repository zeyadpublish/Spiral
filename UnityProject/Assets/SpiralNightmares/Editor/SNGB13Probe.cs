using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class SNGB13Probe {
 static StringBuilder sb = new StringBuilder();
 static RenderTexture grt; static Texture2D gtex;
 static void Save(Camera cam, string name) {
  if (!grt) grt = new RenderTexture(1280, 720, 24);
  if (!gtex) gtex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
  cam.targetTexture = grt; cam.Render(); cam.Render(); RenderTexture.active = grt;
  gtex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); gtex.Apply();
  cam.targetTexture = null; RenderTexture.active = null;
  File.WriteAllBytes("/workspace/spiral-nightmares/_gb13/" + name + ".png", gtex.EncodeToPNG());
 }
 static string PathOf(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
 public static void Run() {
  try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
  File.WriteAllText("/workspace/spiral-nightmares/_gb13/probe.txt", sb.ToString());
  EditorApplication.Exit(0);
 }
 static void Go() {
  EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
  var cam = Camera.main;
  var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
  foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)) { if (v.profile && v.profile.TryGet(out DepthOfField dof)) dof.active = false; }
  sb.AppendLine("fov=" + cam.fieldOfView + " near=" + cam.nearClipPlane);
  // frame 1470 camera
  Vector3 cp = new Vector3(51.1f, 4.0f, -8.3f);
  Vector3 c = (new Vector3(54.29f, 0.02f, -4.14f) + new Vector3(54.03f, 0.03f, -3.27f)) * 0.5f;
  cam.transform.position = cp; cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * 0.8f - cp);
  Save(cam, "p_1470_base");
  // raycasts from bottom pixels
  foreach (var vp in new Vector2[] { new Vector2(0.5f, 0.05f), new Vector2(0.2f, 0.08f), new Vector2(0.8f, 0.1f), new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.3f) }) {
   var ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0));
   var hits = Physics.RaycastAll(ray, 100f).OrderBy(h => h.distance);
   sb.AppendLine("ray " + vp + ": " + string.Join(" | ", hits.Select(h => PathOf(h.transform) + "@" + h.distance.ToString("F1"))));
  }
  // list renderers near camera
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) {
   if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
   float d = Vector3.Distance(r.bounds.ClosestPoint(cp), cp);
   if (d < 4f) sb.AppendLine("NEAR " + PathOf(r.transform) + " d=" + d.ToString("F1") + " c=" + r.bounds.center.ToString("F1") + " e=" + r.bounds.extents.ToString("F1") + " mats=" + string.Join("|", r.sharedMaterials.Select(m => m ? m.name + ":" + m.shader.name : "null")) + " queue=" + string.Join("|", r.sharedMaterials.Select(m => m ? m.renderQueue.ToString() : "")));
  }
  // lychgate
  var lg = GameObject.Find("Lychgate");
  if (lg) foreach (var r in lg.GetComponentsInChildren<Renderer>()) {
   sb.AppendLine("LYCH " + r.GetType().Name + " " + r.name + " mats=" + string.Join("|", r.sharedMaterials.Select(m => m ? m.name + ":" + m.shader.name + " q" + m.renderQueue + " surface=" + (m.HasProperty("_Surface") ? m.GetFloat("_Surface").ToString() : "-") + " alphaClip=" + (m.HasProperty("_AlphaClip") ? m.GetFloat("_AlphaClip").ToString() : "-") + " cull=" + (m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "-") : "null")));
   var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) sb.AppendLine("  mesh readable=" + mf.sharedMesh.isReadable + " verts=" + mf.sharedMesh.vertexCount + " sub=" + mf.sharedMesh.subMeshCount);
  }
  // hide candidates and re-render 1470
  cp = new Vector3(51.1f, 4.0f, -8.3f);
  c = (new Vector3(54.29f, 0.02f, -4.14f) + new Vector3(54.03f, 0.03f, -3.27f)) * 0.5f;
  cam.transform.position = cp; cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * 0.8f - cp);
  var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
  System.Action<string, System.Func<Renderer, bool>> test = (nm, pred) => {
    var off = new List<Renderer>();
    foreach (var r in all) if (r.enabled && r.gameObject.activeInHierarchy && pred(r)) { r.enabled = false; off.Add(r); }
    Save(cam, "p_1470_no_" + nm);
    foreach (var r in off) r.enabled = true;
    sb.AppendLine("hid " + nm + " count=" + off.Count);
  };
  test("frontrail", r => r.transform.name.StartsWith("FrontRail") || r.transform.name.StartsWith("FrontWall"));
  test("backdrop", r => PathOf(r.transform).Contains("VoidBackdrop"));
  test("floors", r => r.transform.name.StartsWith("Floor_"));
  test("water", r => r.transform.name.StartsWith("Water_"));
  var camData = cam.GetUniversalAdditionalCameraData();
  bool pp = camData.renderPostProcessing; camData.renderPostProcessing = false; Save(cam, "p_1470_nopp"); camData.renderPostProcessing = pp;
  bool fog = RenderSettings.fog; RenderSettings.fog = false; Save(cam, "p_1470_nofog"); RenderSettings.fog = fog;
  foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)) {
    var prof = v.profile; if (!prof) continue;
    foreach (var comp in prof.components) {
      if (!comp.active) continue;
      comp.active = false;
      Save(cam, "p_1470_off_" + comp.GetType().Name);
      comp.active = true;
    }
  }
  var rd = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
  foreach (var f in rd.rendererFeatures) {
    if (!f.isActive) continue;
    f.SetActive(false); Save(cam, "p_1470_nofeat_" + f.name); f.SetActive(true);
  }
  // lights near 1470
  var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
  int li = 0;
  foreach (var l in lights) {
    if (!l.enabled || !l.gameObject.activeInHierarchy) continue;
    sb.AppendLine("LIGHT " + PathOf(l.transform) + " " + l.type + " sh=" + l.shadows + " I=" + l.intensity + " pos=" + l.transform.position.ToString("F1"));
  }
  QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
  Save(cam, "p_1470_noshadows");
  QualitySettings.shadows = UnityEngine.ShadowQuality.All;
  foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)) {
    var prof = v.profile; if (!prof) continue;
    if (prof.TryGet(out DepthOfField d2)) { sb.AppendLine("DOF active=" + d2.active + " mode=" + d2.mode.value); d2.mode.value = DepthOfFieldMode.Off; }
  }
  Save(cam, "p_1470_dofmodeoff");
  foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)) { v.enabled = false; }
  Save(cam, "p_1470_novolumes");
  {
    cp = new Vector3(51.1f, 4.0f, -8.3f);
    c = (new Vector3(54.29f, 0.02f, -4.14f) + new Vector3(54.03f, 0.03f, -3.27f)) * 0.5f;
    cam.transform.position = cp; cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * 0.8f - cp);
    var planes = new Plane[6]; GeometryUtility.CalculateFrustumPlanes(cam, planes);
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) {
      if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
      bool tr = false; foreach (var m in r.sharedMaterials) if (m && (m.renderQueue >= 2450 || (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f))) tr = true;
      if (!tr) continue;
      var vp = cam.WorldToViewportPoint(r.bounds.center);
      sb.AppendLine("TRANSP " + PathOf(r.transform) + " " + r.GetType().Name + " c=" + r.bounds.center.ToString("F1") + " e=" + r.bounds.extents.ToString("F1") + " vp=" + vp.ToString("F2") + " mats=" + string.Join("|", r.sharedMaterials.Select(m => m ? m.name + ":" + m.shader.name + ":q" + m.renderQueue : "null")));
    }
    foreach (var ps in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include)) sb.AppendLine("PART " + PathOf(ps.transform) + " " + ps.gameObject.activeInHierarchy);
  }
  // frame 240 camera
  cp = new Vector3(3.1f, 7.0f, -8.3f);
  c = (new Vector3(5.74f, 0.03f, 0.18f) + new Vector3(4.49f, 0.02f, -1.17f)) * 0.5f;
  cam.transform.position = cp; cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * 0.8f - cp);
  Save(cam, "p_240_base");
  if (lg) { foreach (var r in lg.GetComponentsInChildren<Renderer>()) { r.receiveShadows = false; } Save(cam, "p_240_noshadowrecv"); }
  {
    var rd2 = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
    foreach (var f in rd2.rendererFeatures) { if (!f.isActive) continue; f.SetActive(false); Save(cam, "p_240_nofeat_" + f.name); f.SetActive(true); }
    var ml = GameObject.Find("MoonLight").GetComponent<Light>(); var sh = ml.shadows; ml.shadows = LightShadows.None; Save(cam, "p_240_nomoonshadow"); ml.shadows = sh;
    var cd0 = cam.GetUniversalAdditionalCameraData(); bool pp0 = cd0.renderPostProcessing; cd0.renderPostProcessing = false; Save(cam, "p_240_nopp"); cd0.renderPostProcessing = pp0;
    foreach (var r in lg.GetComponentsInChildren<Renderer>()) sb.AppendLine("LYCHMAT " + string.Join("|", r.sharedMaterials.Select(m => m.name + " shader=" + m.shader.name + " kw=" + string.Join(",", m.shaderKeywords) + " tex=" + (m.mainTexture ? m.mainTexture.name + " " + m.mainTexture.width + " filter=" + m.mainTexture.filterMode : "none"))));
  }
  if (lg) foreach (var mf in lg.GetComponentsInChildren<MeshFilter>()) {
    var m = mf.sharedMesh; var vs = m.vertices; var ns = m.normals; var uv = m.uv;
    sb.AppendLine("LYCHMESH verts=" + vs.Length + " normals=" + ns.Length + " uv=" + uv.Length + " readable=" + m.isReadable + " sub=" + m.subMeshCount);
    var tex = lg.GetComponentInChildren<Renderer>().sharedMaterial.mainTexture as Texture2D;
    int dark = 0, tot = 0, downN = 0, roof = 0;
    var tris = m.triangles;
    for (int i = 0; i < tris.Length; i += 3) {
      Vector3 cc = (vs[tris[i]] + vs[tris[i+1]] + vs[tris[i+2]]) / 3f;
      Vector3 wc = mf.transform.TransformPoint(cc);
      if (wc.y < 2.6f) continue;
      roof++;
      Vector3 n = (ns[tris[i]] + ns[tris[i+1]] + ns[tris[i+2]]).normalized;
      Vector3 wn = mf.transform.TransformDirection(n);
      if (wn.y < -0.3f) downN++;
      Vector2 u = (uv[tris[i]] + uv[tris[i+1]] + uv[tris[i+2]]) / 3f;
      tot++;
    }
    sb.AppendLine("LYCHROOF tris=" + roof + " downwardNormals=" + downN);
    var src = tex;
    var tmp = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    Graphics.Blit(src, tmp); var prev = RenderTexture.active; RenderTexture.active = tmp;
    var rt2 = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false); rt2.ReadPixels(new Rect(0,0,src.width,src.height),0,0); rt2.Apply();
    RenderTexture.active = prev; RenderTexture.ReleaseTemporary(tmp);
    int dk = 0; var cols = new System.Collections.Generic.Dictionary<string,int>();
    for (int i = 0; i < tris.Length; i += 3) {
      Vector3 cc2 = (vs[tris[i]] + vs[tris[i+1]] + vs[tris[i+2]]) / 3f;
      if (mf.transform.TransformPoint(cc2).y < 2.6f) continue;
      Vector2 u2 = (uv[tris[i]] + uv[tris[i+1]] + uv[tris[i+2]]) / 3f;
      Color col = rt2.GetPixelBilinear(u2.x, u2.y);
      string key = ColorUtility.ToHtmlStringRGB(col);
      cols[key] = cols.ContainsKey(key) ? cols[key] + 1 : 1;
      if (col.maxColorComponent < 0.08f) dk++;
    }
    sb.AppendLine("LYCHROOFTEX dark=" + dk + " colors=" + string.Join(",", cols.OrderByDescending(kv => kv.Value).Take(12).Select(kv => kv.Key + ":" + kv.Value)));
    // uv range
    float minu=9, maxu=-9, minv=9, maxv=-9; foreach (var u in uv) { minu=Mathf.Min(minu,u.x); maxu=Mathf.Max(maxu,u.x); minv=Mathf.Min(minv,u.y); maxv=Mathf.Max(maxv,u.y);} 
    sb.AppendLine("LYCHUV " + minu + " " + maxu + " " + minv + " " + maxv + " scale=" + mf.transform.lossyScale.ToString("F2") + " rot=" + mf.transform.rotation.eulerAngles.ToString("F0"));
  }
  if (lg) {
    var rr = lg.GetComponentInChildren<Renderer>();
    var orig = rr.sharedMaterial;
    var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
    unlit.mainTexture = orig.mainTexture; unlit.SetTexture("_BaseMap", orig.mainTexture);
    rr.sharedMaterial = unlit; Save(cam, "p_240_unlit");
    unlit.mainTexture = Texture2D.whiteTexture; unlit.SetTexture("_BaseMap", Texture2D.whiteTexture); Save(cam, "p_240_unlit_white");
    rr.sharedMaterial = orig;
    var lit2 = new Material(orig); lit2.SetFloat("_Smoothness", 0); lit2.SetFloat("_Metallic", 0); rr.sharedMaterial = lit2; Save(cam, "p_240_matte"); rr.sharedMaterial = orig;
    sb.AppendLine("LYCHSMOOTH " + orig.GetFloat("_Smoothness") + " metal=" + orig.GetFloat("_Metallic") + " cull=" + orig.GetFloat("_Cull"));
  }
  if (lg) {
    var m = lg.GetComponentInChildren<MeshFilter>().sharedMesh;
    var vc = m.colors;
    sb.AppendLine("LYCHVCOL count=" + vc.Length + (vc.Length > 0 ? " first=" + vc[0] + " min=" + vc.Min(c => c.r) : ""));
    var uv2 = m.uv2; sb.AppendLine("LYCHUV2 " + uv2.Length);
  }
  if (lg) {
    var rr = lg.GetComponentInChildren<Renderer>();
    var t = rr.sharedMaterial.mainTexture;
    sb.AppendLine("LYCHTEX " + t.width + "x" + t.height + " mips=" + t.mipmapCount + " filter=" + t.filterMode + " aniso=" + t.anisoLevel + " fmt=" + ((Texture2D)t).format);
    var old = t.filterMode; t.filterMode = FilterMode.Point; Save(cam, "p_240_point"); t.filterMode = old;
    t.mipMapBias = -8; Save(cam, "p_240_mip0"); t.mipMapBias = 0;
  }
  // disable SSAO feature
 }
}
