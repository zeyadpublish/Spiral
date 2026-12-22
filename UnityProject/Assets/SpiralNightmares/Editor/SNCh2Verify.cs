// Batch verification + preview renders for Chapter 2 Candy Factory acts.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Object = UnityEngine.Object;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNCh2Verify
{
    const string Scenes = "Assets/SpiralNightmares/Scenes/";
    const string Out = "/workspace/spiral-nightmares/_acts/ch2_preview";
    static StringBuilder rep;
    static int act, frames;
    static List<int> acts = new List<int> { 1, 2, 3, 4 };
    static int ai;
    static Vector3[] pos, look; static string[] names; static int shot;

    public static void Run() { rep = new StringBuilder(); ai = 0; StartAct(); }

    static string SP(int a) => Scenes + "SN_Ch2_Act" + a + "_CandyFactory.unity";

    static void StartAct()
    {
        act = acts[ai];
        EditorSceneManager.OpenScene(SP(act));
        Check(act);
        float[] xs = System.Environment.GetEnvironmentVariable("SN_BOSS") == "1" ? new[] { 70f, 84f, 100f } : new[] { 6f, 52f, 112f };
        pos = xs.Select(x => new Vector3(x - 6f, 7.5f, -17f)).ToArray();
        look = xs.Select(x => new Vector3(x, 1.2f, 0f)).ToArray();
        names = System.Environment.GetEnvironmentVariable("SN_BOSS") == "1" ? new[] { "boss_w", "boss_m", "boss_e" } : new[] { "start", "mid", "mirror" };
        if (System.Environment.GetEnvironmentVariable("SN_MAGENTA") == "1")
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor; Camera.main.backgroundColor = Color.magenta;
            RenderSettings.fog = false;
            foreach (var n in new[] { "start", "mid", "mirror" }) names = names;
            names = new[] { "start_magenta", "mid_magenta", "mirror_magenta" };
        }
        shot = 0; frames = 0;
        EditorApplication.EnterPlaymode();
        EditorApplication.update += Tick;
    }

    static void Check(int a)
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        int missingScripts = 0;
        foreach (var t in all) missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        int missingMats = 0, noTex = 0, rend = 0;
        var noTexNames = new HashSet<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            rend++;
            foreach (var m in r.sharedMaterials)
            {
                if (!m || !m.shader || m.shader.name == "Hidden/InternalErrorShader") { missingMats++; continue; }
                if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == null && !m.name.Contains("Mirror") && r.GetComponentInParent<SNPlayerMotor>() == null) { noTex++; noTexNames.Add(r.transform.root.name + "/" + r.name + ":" + m.name); }
            }
        }
        var timmy = all.FirstOrDefault(t => t.name == "Timmy_Archer");
        var kaya = all.FirstOrDefault(t => t.name == "Kaya_Tinkerer");
        var cam = Camera.main;
        int gates = Object.FindObjectsByType<SNActGate>(FindObjectsInactive.Include).Length;
        int levers = Object.FindObjectsByType<SNUsable>(FindObjectsInactive.Include).Length;
        int plates = Object.FindObjectsByType<SNPressurePlate>(FindObjectsInactive.Include).Length;
        int push = Object.FindObjectsByType<SNPushable>(FindObjectsInactive.Include).Length;
        var pulls = Object.FindObjectsByType<SNPullable>(FindObjectsInactive.Include);
        int pullNoHandle = pulls.Count(p => p.handle == null);
        int dolls = Object.FindObjectsByType<SNGiantDoll>(FindObjectsInactive.Include).Length;
        int boss = Object.FindObjectsByType<SNBossFight>(FindObjectsInactive.Include).Length;
        int rooms = Object.FindObjectsByType<SNRoomMarker>(FindObjectsInactive.Include).Length;
        int cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude).Length;
        var mirror = all.FirstOrDefault(t => t.name == "MagicMirror_Portal");
        var flow = Object.FindAnyObjectByType<SNActFlow>();
        var mt = Object.FindAnyObjectByType<SNMirrorTransition>();
        bool inBuild = EditorBuildSettings.scenes.Any(s => s.path == SP(a) && s.enabled);
        var crosses = all.Where(t => t.name.ToLower().Contains("cross")).Select(t => t.name).ToList();
        // gate references
        int badGate = Object.FindObjectsByType<SNActGate>(FindObjectsInactive.Include).Count(g => g.gate == null || (g.levers.Any(l => l == null)) || g.plates.Any(p => p == null));
        rep.AppendLine($"Act{a}: Timmy={(timmy ? "ok" : "MISSING")} Kaya={(kaya ? "ok" : "MISSING")} Camera={(cam ? cam.name : "MISSING")} Mirror={(mirror ? "ok" : "MISSING")} MirrorTransition={(mt ? "ok" : "MISSING")} nextScene={(flow ? flow.nextScene : (a == 4 ? "(none, end of chapter)" : "MISSING FLOW"))} gates={gates} badGateRefs={badGate} levers={levers} plates={plates} pushables={push} pullables={pulls.Length} pullNoHandle={pullNoHandle} dolls={dolls} bossFight={boss} roomMarkers={rooms} colliders={cols} renderers={rend} missingScripts={missingScripts} missingMaterials={missingMats} untexturedMatSlots={noTex} inBuildSettings={inBuild} crossNamed={crosses.Count}");
        if (noTexNames.Count > 0) rep.AppendLine("   untextured: " + string.Join("; ", noTexNames.Take(15)));
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 60) return;
        var rig = Object.FindAnyObjectByType<SNCameraRig>();
        if (rig) rig.enabled = false;
        int f = frames - 60;
        if (shot < pos.Length)
        {
            if (f % 6 == 1) { var cam = Camera.main; cam.transform.position = pos[shot]; cam.transform.LookAt(look[shot]); }
            if (f % 6 == 4) { Save($"act{act}_{names[shot]}.png"); shot++; }
            return;
        }
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.delayCall += Next;
    }
    static void Next()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Next; return; }
        ai++;
        if (ai < acts.Count) { StartAct(); return; }
        Directory.CreateDirectory(Out);
        File.WriteAllText(Out + "/verify.txt", rep.ToString());
        Debug.Log(rep.ToString());
        EditorApplication.Exit(0);
    }
    static void Save(string name)
    {
        Directory.CreateDirectory(Out);
        var cam = Camera.main;
        int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Out, name), tex.EncodeToPNG());
    }
}
