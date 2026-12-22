// Internal verification renders of the Chapter 4 hospital test scene (not for sending).
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNHospitalShots
{
    const string OutDir = "/workspace/spiral-nightmares/_hosp/shots";
    static int frames;
    static int idx;
    // camera positions: (pos, lookAt)
    static readonly Vector3[] pos = {
        new Vector3(-14.5f, 6.2f, 8.5f), new Vector3(-7.5f, 5.6f, 7.5f), new Vector3(7.5f, 5.6f, 7.5f),
        new Vector3(22.5f, 5.6f, 7.5f), new Vector3(35f, 6.2f, 8.5f), new Vector3(-7.5f, 9f, 3f) };
    static readonly Vector3[] look = {
        new Vector3(-11.5f, 0.8f, -4.5f), new Vector3(-7.5f, 0.9f, -5.5f), new Vector3(7.5f, 0.9f, -5.5f),
        new Vector3(22.5f, 0.9f, -5.5f), new Vector3(32f, 0.8f, -4.5f), new Vector3(-7.5f, 0f, -8f) };
    static readonly string[] names = { "hosp_start", "hosp_seg0", "hosp_seg1", "hosp_seg2", "hosp_end", "hosp_top" };

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(SNHospitalTestBuilder.ScenePath);
        EditorApplication.EnterPlaymode();
        frames = 0; idx = 0;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 90) return;
        var rig = Object.FindAnyObjectByType<SpiralNightmares.SNCameraRig>();
        if (rig) rig.enabled = false;
        var cam = Camera.main;
        int f = frames - 90;
        int k = f / 8;
        if (k >= pos.Length) { EditorApplication.update -= Tick; EditorApplication.Exit(0); return; }
        if (f % 8 == 2)
        {
            cam.transform.position = pos[k];
            cam.transform.LookAt(look[k]);
            cam.fieldOfView = 45f;
        }
        if (f % 8 == 6) Save(names[k] + ".png");
    }

    static void Save(string name)
    {
        var cam = Camera.main;
        int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OutDir, name), tex.EncodeToPNG());
        Debug.Log("[SNHospitalShots] wrote " + name);
    }
}
