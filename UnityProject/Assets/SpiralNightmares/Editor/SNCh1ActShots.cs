// Internal verification renders of Chapter 1 Act 1 (not for sending).
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNCh1ActShots
{
    const string OutDir = "/workspace/spiral-nightmares/_ch1/shots";
    static int frames;
    static readonly float[] xs = { 6f, 22f, 38f, 52f, 68f, 82f, 97f, 116f };
    static int idx;
    static int Act = 2;

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        var args = System.Environment.GetCommandLineArgs();
        int act = 2;
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-snAct") int.TryParse(args[i + 1], out act);
        Act = act;
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + act + "_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
        frames = 0;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 120) return;
        var rig = Object.FindAnyObjectByType<SpiralNightmares.SNCameraRig>();
        if (rig) rig.enabled = false;
        var cam = Camera.main;
        if (frames == 120 + idx * 10 && idx < xs.Length)
        {
            float x = xs[idx];
            if (idx == 0)
            {
                // gameplay camera view (same offset as SNCameraRig start)
                var archer = GameObject.Find("Timmy_Archer");
                var ap = archer ? archer.transform.position : new Vector3(2f, 0f, -1f);
                cam.transform.position = ap + new Vector3(-6f, 7.5f, -17f);
                cam.transform.LookAt(ap + Vector3.up * 1.2f);
                cam.fieldOfView = 45f;
            }
            else
            {
                cam.transform.position = new Vector3(x - 1.5f, 2.8f, -7.6f);
                cam.transform.LookAt(new Vector3(x + 0.5f, 1.3f, 3f));
                cam.fieldOfView = 55f;
            }
        }
        if (frames == 124 + idx * 10 && idx < xs.Length) { Save($"act{Act}_room{idx + 1}.png"); idx++; }
        if (idx >= xs.Length && frames == 124 + (xs.Length - 1) * 10 + 4)
        {
            cam.transform.position = new Vector3(80f, 3.0f, -6.0f);
            cam.transform.LookAt(new Vector3(80f, 2.0f, 6f));
            cam.fieldOfView = 50f;
        }
        if (idx >= xs.Length && frames == 124 + (xs.Length - 1) * 10 + 8) Save($"act{Act}_cases_close.png");
        if (idx >= xs.Length && frames == 124 + (xs.Length - 1) * 10 + 12)
        {
            cam.transform.position = new Vector3(18.5f, 1.3f, 4.5f);
            cam.transform.LookAt(new Vector3(18.5f, 1.0f, 8.75f));
        }
        if (idx >= xs.Length && frames == 124 + (xs.Length - 1) * 10 + 16) Save($"act{Act}_chalk_close.png");
        if (idx >= xs.Length && frames == 124 + (xs.Length - 1) * 10 + 20)
        {
            cam.transform.position = new Vector3(104.5f, 2.6f, -4.5f);
            cam.transform.LookAt(new Vector3(111f, 1.8f, 0.2f));
        }
        if (idx >= xs.Length && frames == 124 + (xs.Length - 1) * 10 + 24) { Save($"act{Act}_gate_mirror.png"); EditorApplication.update -= Tick; EditorApplication.Exit(0); }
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
        Debug.Log("[SNCh1Shots] wrote " + name);
    }
}
