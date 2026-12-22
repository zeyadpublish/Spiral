// Internal verification renders of the other-chapter test scenes (not for sending).
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNOtherMapsShots
{
    static string OutDir;
    static Vector3[] pos, look;
    static string[] names;
    static int frames, idx;

    static void Setup(string scene, string outDir, Vector3[] p, Vector3[] l, string[] n)
    {
        OutDir = outDir;
        Mode = File.Exists("/workspace/spiral-nightmares/_maps2/NOSHADOW") ? "noshadow" : "";
        if (Mode == "noshadow") OutDir += "_noshadow";
        if (File.Exists("/workspace/spiral-nightmares/_maps2/UNLIT")) OutDir += "_unlit";
        if (File.Exists("/workspace/spiral-nightmares/_maps2/SOLID")) OutDir += "_solid";
        if (File.Exists("/workspace/spiral-nightmares/_maps2/NOPOST")) OutDir += "_nopost";
        if (File.Exists("/workspace/spiral-nightmares/_maps2/MAGENTA")) OutDir += "_magenta";
        if (File.Exists("/workspace/spiral-nightmares/_maps2/ONLY")) OutDir += "_only_" + File.ReadAllText("/workspace/spiral-nightmares/_maps2/ONLY").Trim();
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(scene);
        pos = p; look = l; names = n;
        EditorApplication.EnterPlaymode();
        frames = 0; idx = 0;
        EditorApplication.update += Tick;
    }

    public static void Candy()
    {
        Setup(SNOtherMapsTestBuilder.CandyScene, "/workspace/spiral-nightmares/_maps2/shots_candy",
            new[] { new Vector3(0f, 6.5f, 11f), new Vector3(11f, 5.8f, 10f), new Vector3(22f, 5.8f, 10f), new Vector3(33f, 5.8f, 10f), new Vector3(43f, 6.5f, 11f), new Vector3(22f, 16f, 6f) },
            new[] { new Vector3(4f, 1f, -4f), new Vector3(11f, 1f, -4.5f), new Vector3(22f, 1f, -4.5f), new Vector3(33f, 1f, -4.5f), new Vector3(39f, 1f, -4f), new Vector3(22f, 0f, -6f) },
            new[] { "candy_start", "candy_a", "candy_b", "candy_c", "candy_end", "candy_top" });
    }

    public static void Carnival()
    {
        Setup(SNOtherMapsTestBuilder.CarnivalScene, "/workspace/spiral-nightmares/_maps2/shots_carnival",
            new[] { new Vector3(0f, 6.5f, 11f), new Vector3(11f, 5.8f, 10f), new Vector3(22f, 5.8f, 10f), new Vector3(33f, 5.8f, 10f), new Vector3(43f, 6.5f, 11f), new Vector3(22f, 16f, 6f) },
            new[] { new Vector3(4f, 1f, -4f), new Vector3(11f, 1f, -4.5f), new Vector3(22f, 1f, -4.5f), new Vector3(33f, 1f, -4.5f), new Vector3(39f, 1f, -4f), new Vector3(22f, 0f, -6f) },
            new[] { "carnival_start", "carnival_a", "carnival_b", "carnival_c", "carnival_end", "carnival_top" });
    }


    public static void Foundry()
    {
        Setup(SNFoundryCoastBuilder.FoundryScene, "/workspace/spiral-nightmares/_maps2/shots_foundry",
            new[] { new Vector3(0f, 6.5f, 11f), new Vector3(11f, 5.8f, 10f), new Vector3(22f, 5.8f, 10f), new Vector3(33f, 5.8f, 10f), new Vector3(43f, 6.5f, 11f), new Vector3(22f, 16f, 6f) },
            new[] { new Vector3(4f, 1f, -4f), new Vector3(11f, 1f, -4.5f), new Vector3(22f, 1f, -4.5f), new Vector3(33f, 1f, -4.5f), new Vector3(39f, 1f, -4f), new Vector3(22f, 0f, -6f) },
            new[] { "foundry_start", "foundry_a", "foundry_b", "foundry_c", "foundry_end", "foundry_top" });
    }

    public static void Coast()
    {
        Setup(SNFoundryCoastBuilder.CoastScene, "/workspace/spiral-nightmares/_maps2/shots_coast",
            new[] { new Vector3(-1f, 8.5f, 19f), new Vector3(11f, 8f, 19f), new Vector3(22f, 8f, 19f), new Vector3(33f, 8f, 19f), new Vector3(45f, 8.5f, 19f), new Vector3(22f, 26f, 16f) },
            new[] { new Vector3(4f, 0.5f, -6f), new Vector3(11f, 0.5f, -6f), new Vector3(22f, 0.5f, -6f), new Vector3(33f, 0.5f, -6f), new Vector3(40f, 0.5f, -6f), new Vector3(22f, 0f, -6f) },
            new[] { "coast_start", "coast_a", "coast_b", "coast_c", "coast_end", "coast_top" });
    }

    public static string Mode = "";
    static void Tick()
    {
        if (File.Exists("/workspace/spiral-nightmares/_maps2/ONLY") && frames == 80)
        {
            string keep = File.ReadAllText("/workspace/spiral-nightmares/_maps2/ONLY").Trim();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (t.parent == null && t.name == keep) { }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                bool ok = false;
                for (var t = r.transform; t != null; t = t.parent) if (t.name == keep) ok = true;
                if (!ok && r.GetComponent<Camera>() == null) r.enabled = false;
            }
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = Color.magenta;
            RenderSettings.fog = false;
        }
        if (File.Exists("/workspace/spiral-nightmares/_maps2/MAGENTA") && frames == 80)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = Color.magenta;
            RenderSettings.fog = false;
        }
        if (File.Exists("/workspace/spiral-nightmares/_maps2/NOPOST") && frames == 80)
        {
            var cd = Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (cd) cd.renderPostProcessing = false;
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude)) v.enabled = false;
        }
        if (File.Exists("/workspace/spiral-nightmares/_maps2/SOLID") && frames == 80)
        {
            var sh2 = Shader.Find("Universal Render Pipeline/Unlit");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) { var nm = new Material(sh2); nm.SetColor("_BaseColor", new Color(1f, 0.6f, 0.7f)); ms[i] = nm; }
                r.sharedMaterials = ms;
            }
        }
        if (File.Exists("/workspace/spiral-nightmares/_maps2/UNLIT") && frames == 80)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i]) { var t = ms[i].HasProperty("_BaseMap") ? ms[i].GetTexture("_BaseMap") : null; var nm = new Material(sh); if (t) nm.SetTexture("_BaseMap", t); ms[i] = nm; }
                r.sharedMaterials = ms;
            }
        }
        if (File.Exists("/workspace/spiral-nightmares/_maps2/NOSHADOW") && frames == 80)
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.shadows = LightShadows.None;
        }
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
        if (f % 8 == 6) { Debug.Log("CAMLOG " + names[k] + " " + cam.transform.position.ToString("F2") + " " + cam.transform.eulerAngles.ToString("F1") + " fov " + cam.fieldOfView + " rig " + (rig ? rig.enabled.ToString() : "none")); Save(names[k] + ".png"); }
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
        Debug.Log("[SNOtherMapsShots] wrote " + name);
    }
}
