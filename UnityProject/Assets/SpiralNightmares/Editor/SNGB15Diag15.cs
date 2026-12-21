using System.IO; using System.Text; using System.Linq;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering.Universal;
[InitializeOnLoad]
public static class SNGB15Diag15
{
    static StringBuilder sb = new StringBuilder();
    static int frames;
    static string O = "/workspace/spiral-nightmares/_gb15/k/";
    static SNGB15Diag15() { EditorApplication.update += Tick; }
    static void Shot(Camera cam, string path)
    {
        var rt = new RenderTexture(1280, 720, 24); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); cam.targetTexture = prev; RenderTexture.active = null;
    }
    static void Tick()
    {
        if (!SessionState.GetBool("gb15d15", false)) return;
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
                var orig = new System.Collections.Generic.Dictionary<Renderer, Material[]>();
            foreach (var w in waters) orig[w] = (Material[])w.sharedMaterials.Clone();
            Shot(cam, O + "d15_base.png");
            System.Action reset = () => { foreach (var w in waters) w.sharedMaterials = orig[w]; };
            System.Func<Material, float, Material> alpha = (src, a) => { var m = new Material(src); var c = m.GetColor("_BaseColor"); c.a = a; m.SetColor("_BaseColor", c); if (a <= 0.001f) { } return m; };
            // hide sub 1 only
            foreach (var w in waters) { var ms = (Material[])orig[w].Clone(); if (ms.Length > 1) ms[1] = alpha(ms[1], 0f); w.sharedMaterials = ms; }
            Shot(cam, O + "d15_hide1.png"); reset();
            // hide sub 0 only
            foreach (var w in waters) { var ms = (Material[])orig[w].Clone(); ms[0] = alpha(ms[0], 0f); w.sharedMaterials = ms; }
            Shot(cam, O + "d15_hide0.png"); reset();
            // sub1 alpha 0.35
            foreach (var w in waters) { var ms = (Material[])orig[w].Clone(); if (ms.Length > 1) ms[1] = alpha(ms[1], 0.35f); w.sharedMaterials = ms; }
            Shot(cam, O + "d15_a35.png"); reset();
            foreach (var aa in new[] { 0.15f, 0.55f, 0.7f })
            {
                foreach (var w in waters) { var ms = (Material[])orig[w].Clone(); if (ms.Length > 1) ms[1] = alpha(ms[1], aa); w.sharedMaterials = ms; }
                Shot(cam, O + "d15_a" + (int)(aa * 100) + ".png"); reset();
            }
            // sub1 no texture
            foreach (var w in waters) { var ms = (Material[])orig[w].Clone(); if (ms.Length > 1) { var m = new Material(ms[1]); m.SetTexture("_BaseMap", null); ms[1] = m; } w.sharedMaterials = ms; }
            Shot(cam, O + "d15_notex.png"); reset();
            // sub1 receive shadows off
            foreach (var w in waters) { var ms = (Material[])orig[w].Clone(); if (ms.Length > 1) { var m = new Material(ms[1]); m.SetFloat("_ReceiveShadows", 0); m.EnableKeyword("_RECEIVE_SHADOWS_OFF"); ms[1] = m; } w.sharedMaterials = ms; }
            Shot(cam, O + "d15_norecv.png"); reset();
            foreach (var w in waters) w.transform.position += Vector3.up * 0.1f;
            Shot(cam, O + "d15_raise.png");
            foreach (var w in waters) w.transform.position -= Vector3.up * 0.1f;
        }
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "diag13.txt", sb.ToString());
        SessionState.SetBool("gb15d15", false);
        EditorApplication.Exit(0);
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb15d15", true);
        EditorApplication.EnterPlaymode();
    }
}
