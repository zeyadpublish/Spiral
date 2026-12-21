using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class SNGB6DProbe
{
    static SNGB6DProbe() { EditorApplication.update += Tick; }
    static int frames;
    static StringBuilder sb = new StringBuilder();
    static void Tick()
    {
        if (!SessionState.GetBool("gb6dprobe", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 40) return;
        try { Dump(); } catch (System.Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb6d/probe.txt", sb.ToString());
        SessionState.SetBool("gb6dprobe", false);
        EditorApplication.Exit(0);
    }
    static Texture2D Grab(Camera cam, RenderTexture rt)
    {
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        return tex;
    }
    static void Dump()
    {
        var a = GameObject.Find("Timmy_Archer");
        var bowR = a.GetComponentsInChildren<Renderer>().First(x => x.name == "Held_Bow");
        var smr = bowR as SkinnedMeshRenderer;
        if (smr && smr.sharedMesh) for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++) sb.AppendLine("blendshape " + smr.sharedMesh.GetBlendShapeName(i) + " w=" + smr.GetBlendShapeWeight(i));
        var bt = bowR.transform;
        sb.AppendLine("bow pos " + bt.position.ToString("F3") + " rot " + bt.rotation.eulerAngles.ToString("F1") + " right " + bt.right.ToString("F2") + " up " + bt.up.ToString("F2") + " fwd " + bt.forward.ToString("F2"));
        var cam = Camera.main;
        sb.AppendLine("cam " + cam.transform.position.ToString("F2") + " rot " + cam.transform.rotation.eulerAngles.ToString("F1") + " fov " + cam.fieldOfView);
        var rt = new RenderTexture(1280, 720, 24);
        var on = Grab(cam, rt);
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb6d/probe_on.png", on.EncodeToPNG());
        bowR.enabled = false;
        var off = Grab(cam, rt);
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb6d/probe_off.png", off.EncodeToPNG());
        bowR.enabled = true;
        // diff highlight
        var p1 = on.GetPixels(); var p2 = off.GetPixels();
        var d = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var dp = new Color[p1.Length];
        int minx = 9999, miny = 9999, maxx = -1, maxy = -1;
        for (int i = 0; i < p1.Length; i++)
        {
            float diff = Mathf.Abs(p1[i].r - p2[i].r) + Mathf.Abs(p1[i].g - p2[i].g) + Mathf.Abs(p1[i].b - p2[i].b);
            if (diff > 0.04f) { dp[i] = Color.red; int x = i % 1280, y = i / 1280; minx = Mathf.Min(minx, x); maxx = Mathf.Max(maxx, x); miny = Mathf.Min(miny, y); maxy = Mathf.Max(maxy, y); }
            else dp[i] = p1[i];
        }
        d.SetPixels(dp); d.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb6d/probe_diff.png", d.EncodeToPNG());
        sb.AppendLine($"diff bbox x {minx}-{maxx} y {miny}-{maxy} (y from bottom)");
        // screen positions of bones
        var anim = a.GetComponentInChildren<Animator>();
        foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot })
        { var t = anim.GetBoneTransform(b); var s = cam.WorldToScreenPoint(t.position); sb.AppendLine($"screen {b} {s.ToString("F0")}"); }
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb6dprobe", true);
        EditorApplication.EnterPlaymode();
    }
}
