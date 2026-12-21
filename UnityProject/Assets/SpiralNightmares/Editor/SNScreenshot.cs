// Renders the Phase 1 scenes from their cameras to PNG (needs a graphics device; batch -nographics cannot render).
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNScreenshot
{
    const string OutDir = "/workspace/spiral-nightmares/Screenshots";
    static int frames;
    static string pending;

    public static void CaptureTemple()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Phase1_Temple.unity");
        EditorApplication.EnterPlaymode();
        frames = 0;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames == 150) Save("unity_phase1_final_temple_play.png");
        if (frames == 170)
        {
            // load annex additively to show streamed content
            UnityEngine.SceneManagement.SceneManager.LoadScene("SN_Phase1_StreamAnnex", UnityEngine.SceneManagement.LoadSceneMode.Additive);
        }
        if (frames == 260)
        {
            var rig = Object.FindAnyObjectByType<SpiralNightmares.SNCameraRig>();
            if (rig) rig.enabled = false;
            var cam = Camera.main;
            if (cam) { cam.transform.position = new Vector3(0f, 7.5f, 8.5f); cam.transform.LookAt(new Vector3(0f, 1.5f, 23f)); }
        }
        if (frames == 300) Save("unity_phase1_final_annex_streamed.png");
        if (frames == 310)
        {
            var cam = Camera.main;
            var k = GameObject.Find("Kaya_Tinkerer");
            var t = GameObject.Find("Timmy_Archer");
            if (cam && k && t) { var mid = (k.transform.position + t.transform.position) * 0.5f; cam.transform.position = mid + new Vector3(1.2f, 1.5f, -3.6f); cam.transform.LookAt(mid + Vector3.up * 0.9f); }
        }
        if (frames == 330) Save("unity_phase1_final_characters_close.png");
        if (frames == 350)
        {
            EditorApplication.update -= Tick;
            Debug.Log("[SNScreenshot] done");
            EditorApplication.Exit(0);
        }
    }

    static void Save(string name)
    {
        var cam = Camera.main;
        if (!cam) { Debug.LogError("[SNScreenshot] no camera"); return; }
        int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OutDir, name), tex.EncodeToPNG());
        Debug.Log("[SNScreenshot] wrote " + name + " gfx=" + SystemInfo.graphicsDeviceType);
    }
}
