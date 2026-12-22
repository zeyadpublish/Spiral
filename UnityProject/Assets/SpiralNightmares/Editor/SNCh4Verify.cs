// Batch edit-mode verification + preview renders for Chapter 4 Abandoned Institute acts (no play mode).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Object = UnityEngine.Object;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNCh4Verify
{
    const string Scenes = "Assets/SpiralNightmares/Scenes/";
    const string Out = "/workspace/spiral-nightmares/_acts/ch4_preview";
    static StringBuilder rep;

    static string SP(int a) => Scenes + "SN_Ch4_Act" + a + "_AbandonedInstitute.unity";

    public static void Run()
    {
        try
        {
            rep = new StringBuilder();
            Directory.CreateDirectory(Out);
            for (int a = 1; a <= 4; a++) VerifyAct(a);
            File.WriteAllText(Out + "/verify.txt", rep.ToString());
            Debug.Log(rep.ToString());
        }
        catch (Exception ex) { Debug.LogException(ex); try { File.AppendAllText(Out + "/verify.txt", "EXCEPTION " + ex + "\n" + (rep != null ? rep.ToString() : "")); } catch {} EditorApplication.Exit(1); }
        EditorApplication.Exit(0);
    }

    static void VerifyAct(int a)
    {
        EditorSceneManager.OpenScene(SP(a));
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        int missingScripts = 0;
        foreach (var t in all) missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        int missingMats = 0, noTex = 0, rend = 0, prims = 0;
        var noTexNames = new HashSet<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            rend++;
            var mf = r.GetComponent<MeshFilter>();
            if (mf && mf.sharedMesh && new[] { "Cube", "Sphere", "Cylinder", "Capsule", "Plane", "Quad" }.Contains(mf.sharedMesh.name)) prims++;
            foreach (var m in r.sharedMaterials)
            {
                if (!m || !m.shader || m.shader.name == "Hidden/InternalErrorShader") { missingMats++; continue; }
                bool hasTex = (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) || (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null);
                if (!hasTex && !m.name.Contains("Mirror") && r.GetComponentInParent<SNPlayerMotor>() == null) { noTex++; noTexNames.Add(r.transform.root.name + "/" + r.name + ":" + m.name); }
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
        var bosses = Object.FindObjectsByType<SNBossFight>(FindObjectsInactive.Include);
        int rooms = Object.FindObjectsByType<SNRoomMarker>(FindObjectsInactive.Include).Length;
        var mirror = all.FirstOrDefault(t => t.name == "MagicMirror_Portal");
        var flow = Object.FindAnyObjectByType<SNActFlow>();
        var mt = Object.FindAnyObjectByType<SNMirrorTransition>();
        bool inBuild = EditorBuildSettings.scenes.Any(s => s.path == SP(a) && s.enabled);
        var crosses = all.Where(t => t.name.ToLower().Contains("cross")).Select(t => t.name).ToList();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)) if (mf.sharedMesh && mf.sharedMesh.name.ToLower().Contains("cross")) crosses.Add("mesh:" + mf.sharedMesh.name);
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) foreach (var m in r.sharedMaterials) if (m && m.name.ToLower().Contains("cross")) crosses.Add("mat:" + m.name);
        int badGate = Object.FindObjectsByType<SNActGate>(FindObjectsInactive.Include).Count(g => g.gate == null || g.levers.Any(l => l == null) || g.plates.Any(p => p == null));
        string bossInfo = "";
        if (bosses.Length > 0) { var b = bosses[0]; bossInfo = $" bossLocks={(b.locks != null ? b.locks.Count(x => x != null) : 0)} bossBlock={(b.block ? "ok" : "null")} bossPlate={(b.plate ? "ok" : "null")} bossExitGate={(b.exitGate ? "ok" : "null")} bossDoll={(b.doll ? "ok" : "null")}"; }
        long size = new FileInfo(SP(a)).Length;
        rep.AppendLine($"Act{a}: Timmy={(timmy ? "ok" : "MISSING")} Kaya={(kaya ? "ok" : "MISSING")} Camera={(cam ? cam.name : "MISSING")} Mirror={(mirror ? "ok" : "MISSING")} MirrorTransition={(mt ? "ok" : "MISSING")} nextScene={(flow ? flow.nextScene : (a == 4 ? "(none, end of chapter)" : "MISSING FLOW"))} gates={gates} badGateRefs={badGate} levers={levers} plates={plates} pushables={push} pullables={pulls.Length} pullNoHandle={pullNoHandle} dolls={dolls} bossFight={bosses.Length}{bossInfo} roomMarkers={rooms} objects={all.Length} renderers={rend} primitives={prims} missingScripts={missingScripts} missingMaterials={missingMats} untexturedMatSlots={noTex} inBuildSettings={inBuild} crossNamed={crosses.Count} sceneMB={size / 1048576.0:F2} fog={RenderSettings.fogColor} fogDensity={RenderSettings.fogDensity}");
        if (noTexNames.Count > 0) rep.AppendLine("   untextured: " + string.Join("; ", noTexNames.Take(20)));
        if (crosses.Count > 0) rep.AppendLine("   cross: " + string.Join("; ", crosses));

        var rig = Object.FindAnyObjectByType<SNCameraRig>();
        if (rig) rig.enabled = false;
        // camera on +Z (open dollhouse side)
        Shot(cam, a, "start", 6f);
        Shot(cam, a, "mid", 52f);
        Shot(cam, a, "mirror", 112f);
        if (a == 4) Shot(cam, a, "boss", 84f);
    }

    static void Shot(Camera cam, int a, string name, float x)
    {
        cam.transform.position = new Vector3(x - 4f, 6.0f, 9.5f);
        cam.transform.LookAt(new Vector3(x + 1f, 0.8f, -5.2f));
        int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        cam.targetTexture = null; RenderTexture.active = prev;
        File.WriteAllBytes(Path.Combine(Out, $"act{a}_{name}.png"), tex.EncodeToPNG());
        rt.Release();
    }
}
