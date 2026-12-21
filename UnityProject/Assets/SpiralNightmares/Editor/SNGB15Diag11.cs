using System.IO; using System.Text; using System.Linq;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering.Universal;
[InitializeOnLoad]
public static class SNGB15Diag11
{
    static StringBuilder sb = new StringBuilder();
    static int frames;
    static string O = "/workspace/spiral-nightmares/_gb15/k/";
    static SNGB15Diag11() { EditorApplication.update += Tick; }
    static void Shot(Camera cam, string path)
    {
        var rt = new RenderTexture(1280, 720, 24); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); cam.targetTexture = prev; RenderTexture.active = null;
    }
    static void Tick()
    {
        if (!SessionState.GetBool("gb15d11", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 150) return;
        try
        {
            var cam = Camera.main;
            sb.AppendLine("cam " + cam.name + " pos=" + cam.transform.position.ToString("F2"));
            var cd = cam.GetUniversalAdditionalCameraData(); sb.AppendLine("post before=" + cd.renderPostProcessing);
            Shot(cam, O + "d11_play_base.png");
            cd.renderPostProcessing = false;
            Shot(cam, O + "d11_play_nopost.png");
            var waters = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.name.StartsWith("Water_")).ToList();
            sb.AppendLine("waters " + waters.Count);
            foreach (var w in waters) sb.AppendLine("  " + w.name + " mats=" + string.Join(";", w.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name + "/q" + m.renderQueue : "null")) + " pos=" + w.transform.position.ToString("F3"));
            foreach (var w in waters) w.enabled = false;
            Shot(cam, O + "d11_play_nowater.png");
            foreach (var w in waters) w.enabled = true;
        }
        catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText(O + "diag11.txt", sb.ToString());
        SessionState.SetBool("gb15d11", false);
        EditorApplication.Exit(0);
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb15d11", true);
        EditorApplication.EnterPlaymode();
    }
}
