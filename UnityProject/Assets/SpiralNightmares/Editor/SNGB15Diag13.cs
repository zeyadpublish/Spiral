using System.IO; using System.Text; using System.Linq;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering.Universal;
[InitializeOnLoad]
public static class SNGB15Diag13
{
    static StringBuilder sb = new StringBuilder();
    static int frames;
    static string O = "/workspace/spiral-nightmares/_gb15/k/";
    static SNGB15Diag13() { EditorApplication.update += Tick; }
    static void Shot(Camera cam, string path)
    {
        var rt = new RenderTexture(1280, 720, 24); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); cam.targetTexture = prev; RenderTexture.active = null;
    }
    static void Tick()
    {
        if (!SessionState.GetBool("gb15d13", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 300) return;
        try
        {
            var cam = Camera.main;
            sb.AppendLine("cam " + cam.name + " pos=" + cam.transform.position.ToString("F2") + " rot=" + cam.transform.eulerAngles.ToString("F1"));
            var rig = cam.GetComponentInParent<MonoBehaviour>();
            foreach (var mb in cam.GetComponents<MonoBehaviour>()) if (mb) { mb.enabled = false; sb.AppendLine("disabled " + mb.GetType().Name); }
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude)) if (mb && mb.GetType().Name == "SNCameraRig") { mb.enabled = false; sb.AppendLine("disabled rig"); }
            cam.transform.position = new Vector3(28.1f, 4.0f, -6.6f); cam.transform.rotation = Quaternion.Euler(18.5f, 19.6f, 0f);
            var cd = cam.GetUniversalAdditionalCameraData(); sb.AppendLine("post before=" + cd.renderPostProcessing);
            Shot(cam, O + "d13_play_base.png");
            cd.renderPostProcessing = false;
            Shot(cam, O + "d13_play_nopost.png");
            var waters = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.name.StartsWith("Water_")).ToList();
            sb.AppendLine("waters " + waters.Count);
            foreach (var w in waters) sb.AppendLine("  " + w.name + " mats=" + string.Join(";", w.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name + "/q" + m.renderQueue : "null")) + " pos=" + w.transform.position.ToString("F3"));
            foreach (var w in waters) w.enabled = false;
            Shot(cam, O + "d13_play_nowater.png");
            foreach (var w in waters) w.enabled = true;
            {
                var sl = QualitySettings.shadows; QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
                Shot(cam, O + "d13_noshadow.png"); QualitySettings.shadows = sl;
                var decals = Object.FindObjectsByType<DecalProjector>(FindObjectsInactive.Exclude).ToList();
                sb.AppendLine("decals " + decals.Count);
                foreach (var d in decals) d.enabled = false;
                Shot(cam, O + "d13_nodecal.png");
                foreach (var d in decals) d.enabled = true;
                var parts = Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude).ToList();
                sb.AppendLine("particles " + parts.Count);
                foreach (var d in parts) d.enabled = false;
                Shot(cam, O + "d13_noparticles.png");
                foreach (var d in parts) d.enabled = true;
                var aniso = QualitySettings.anisotropicFiltering; sb.AppendLine("aniso " + aniso);
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                Shot(cam, O + "d13_aniso.png"); QualitySettings.anisotropicFiltering = aniso;
                var aa = QualitySettings.antiAliasing; QualitySettings.antiAliasing = 4;
                Shot(cam, O + "d13_msaa.png"); QualitySettings.antiAliasing = aa;
            }
            foreach (var w in waters)
            {
                var ms = w.sharedMaterials;
                for (int k = 0; k < ms.Length; k++)
                {
                    if (!ms[k] || ms[k].name != "SH_water__crypt_pool_water") continue;
                    var m = new Material(ms[k]);
                    m.SetFloat("_Surface", 0); m.SetFloat("_SrcBlend", 1); m.SetFloat("_DstBlend", 0); m.SetFloat("_ZWrite", 1);
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 2000;
                    var c = m.GetColor("_BaseColor"); c.a = 1f; m.SetColor("_BaseColor", c);
                    ms[k] = m;
                }
                w.sharedMaterials = ms;
            }
            Shot(cam, O + "d13_water_opaque.png");
            foreach (var w in waters)
            {
                var ms = w.sharedMaterials;
                for (int k = 0; k < ms.Length; k++) if (ms[k] && ms[k].name == "SH_water__crypt_pool_water") ms[k] = AssetDatabase.LoadAssetAtPath<Material>("Assets/SpiralNightmares/Models/Chapter1/Materials/SH_water__crypt_pool_water.mat");
                w.sharedMaterials = ms;
            }
            var rd = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            sb.AppendLine("rp " + (rd ? rd.name : "null"));
            var feats = new System.Collections.Generic.List<ScriptableRendererFeature>();
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableRendererFeature")) { }
            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
            if (rendererData) foreach (var f in rendererData.rendererFeatures) if (f) { feats.Add(f); sb.AppendLine("feature " + f.name + " active=" + f.isActive); }
            foreach (var f in feats) if (f.name.Contains("Ambient")) f.SetActive(false);
            Shot(cam, O + "d13_nossao.png");
            foreach (var f in feats) if (f.name.Contains("Ambient")) f.SetActive(true);
            foreach (var f in feats) if (f.name.Contains("Decal")) f.SetActive(false);
            Shot(cam, O + "d13_nodecalfeature.png");
            foreach (var f in feats) if (f.name.Contains("Decal")) f.SetActive(true);
            System.Action<bool, bool, string> tint = (clear0, clear1, name) =>
            {
                foreach (var w in waters)
                {
                    var ms = w.sharedMaterials;
                    for (int k = 0; k < ms.Length; k++)
                    {
                        if (!ms[k]) continue;
                        bool isWater = ms[k].name == "SH_water__crypt_pool_water";
                        if ((isWater && clear1) || (!isWater && clear0)) { var m = new Material(ms[k]); m.SetTexture("_BaseMap", Texture2D.whiteTexture); m.SetTexture("_MainTex", Texture2D.whiteTexture); ms[k] = m; }
                    }
                    w.sharedMaterials = ms;
                }
                Shot(cam, O + name);
            };
            tint(false, true, "d13_water_notex1.png");
            tint(true, false, "d13_water_notex0.png");
            System.Action<int, string> hideSub = (idx, name) =>
            {
                foreach (var w in waters)
                {
                    var ms = w.sharedMaterials;
                    if (idx < ms.Length && ms[idx])
                    {
                        var m = new Material(ms[idx]);
                        m.SetFloat("_Surface", 1); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0);
                        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
                        var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; c.a = 0f; m.SetColor("_BaseColor", c);
                        ms[idx] = m;
                    }
                    w.sharedMaterials = ms;
                }
                Shot(cam, O + name);
                foreach (var w in waters)
                {
                    var ms = w.sharedMaterials;
                    for (int k = 0; k < ms.Length; k++) ms[k] = AssetDatabase.LoadAssetAtPath<Material>("Assets/SpiralNightmares/Models/Chapter1/Materials/" + (k == 0 ? ms[k].name.Replace("_cp","") : ms[k].name) + ".mat") ?? ms[k];
                    w.sharedMaterials = ms;
                }
            };
            var origMats = new System.Collections.Generic.Dictionary<Renderer, Material[]>();
            foreach (var w in waters) origMats[w] = w.sharedMaterials;
            hideSub(0, "d13_hide_sub0.png");
            foreach (var w in waters) w.sharedMaterials = origMats[w];
            hideSub(1, "d13_hide_sub1.png");
            foreach (var w in waters) w.sharedMaterials = origMats[w];
            Shot(cam, O + "d13_restored.png");
            foreach (var w in waters) w.transform.position += Vector3.up * 0.03f;
            Shot(cam, O + "d13_raise3.png");
            foreach (var w in waters) w.transform.position += Vector3.up * 0.07f;
            Shot(cam, O + "d13_raise10.png");
            foreach (var w in waters) w.transform.position -= Vector3.up * 0.10f;
            foreach (var w in waters) w.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Shot(cam, O + "d13_water_nocast.png");
            foreach (var f in feats) if (f.name.Contains("Decal")) f.SetActive(true);
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "diag13.txt", sb.ToString());
        SessionState.SetBool("gb15d13", false);
        EditorApplication.Exit(0);
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb15d13", true);
        EditorApplication.EnterPlaymode();
    }
}
