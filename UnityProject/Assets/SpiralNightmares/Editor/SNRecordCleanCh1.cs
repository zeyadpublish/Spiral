// Clean gameplay recording for Spiral Nightmares Chapter 1 (all four acts). Recording-only; draws nothing on screen.
// The children are driven by the same movement routines as the passing SNCh1ActsTest runs (copied verbatim below).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

public static class SNRecordCleanCh1
{
    public const string Flag = "/workspace/spiral-nightmares/_rec_ch1/run_record.flag";
    public const string Dir = "/workspace/spiral-nightmares/_rec_ch1";
    public static string OutDir = Dir + "/frames";
    public static void Run()
    {
        var args = System.Environment.GetCommandLineArgs();
        string tag = "take";
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-snTag") tag = args[i + 1];
        OutDir = Dir + "/frames_" + tag;
        if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
        Directory.CreateDirectory(OutDir);
        File.WriteAllText(Flag, tag);
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
    }
}

[InitializeOnLoad]
public static class SNRecordCleanCh1Hook
{
    static SNRecordCleanCh1Hook() { EditorApplication.playModeStateChanged += OnPlay; }
    static void OnPlay(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !File.Exists(SNRecordCleanCh1.Flag)) return;
        string tag = File.ReadAllText(SNRecordCleanCh1.Flag).Trim();
        File.Delete(SNRecordCleanCh1.Flag);
        var t = new GameObject("SNRecordCleanCh1").AddComponent<SNCleanRecorder>();
        t.tag = tag;
    }
}

public class SNCleanRecorder : MonoBehaviour
{
    public string tag = "take";
    public static bool Act1Only = true; // GB-6: record Act 1 only
    const int W = 1280, H = 720, FPS = 30;
    StringBuilder log = new StringBuilder();
    int pass, fail;
    List<string> errors = new List<string>();
    GameObject archer, tink;
    SNPlayerMotor am, tm;
    SNInteractor inter;
    SNCompanionAI ai;
    int act;
    int frame;
    RenderTexture rt;
    Texture2D tex;
    float fade = 1f; // 1 = black
    bool capturing;
    string Dir => SNRecordCleanCh1.Dir;
    string OutDir => Dir + "/frames_" + tag;
    string LogPath => Dir + "/record_" + tag + ".log";

    void Check(string n, bool ok, string d) { if (ok) pass++; else fail++; L((ok ? "PASS " : "FAIL ") + n + " | " + d); }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static GameObject Find(string n) => GameObject.Find(n);
    // GB-14: where the stowed bow actually is on screen
    string BowTel()
    {
        if (!archer || !recCam) return "";
        Transform bow = null;
        foreach (var t in archer.GetComponentsInChildren<Transform>(true)) if (t.name == "Held_Bow") { bow = t; break; }
        if (!bow) return " BOWTEL none";
        var rs = bow.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return " BOWTEL norenderer";
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        Vector3 mn = new Vector3(9, 9, 9), mx = new Vector3(-9, -9, -9);
        for (int c = 0; c < 8; c++)
        {
            Vector3 p = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
            Vector3 v = recCam.WorldToViewportPoint(p);
            mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v);
        }
        if (frame % 30 == 0 || frame % 30 == 29) { try { DumpBow(bow); } catch (System.Exception e) { L("BOWDUMP EX " + e.Message); } }
        var bc = archer.GetComponent<SNBowCarry>();
        var smr = bow.GetComponentInChildren<SkinnedMeshRenderer>(true);
        return $" BOWTEL parent={bow.parent.name} onBack={(bc ? bc.OnBack : false)} en={rs[0].enabled} act={bow.gameObject.activeInHierarchy} size={b.size:F2} vp=({mn.x:F3},{mn.y:F3})-({mx.x:F3},{mx.y:F3}) scale={bow.lossyScale:F2} blend={(smr && smr.sharedMesh && smr.sharedMesh.blendShapeCount > 0 ? smr.GetBlendShapeWeight(0) : -1):F0} fwd={archer.transform.forward:F2}";
    }


    static string PP(Transform t) { string s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    static Bounds VB(Renderer r) {
        // bounds of what is actually drawn: baked skinned vertices in world space, or mesh vertices for MeshRenderer
        Mesh m = null; var sm = r as SkinnedMeshRenderer;
        if (sm) { m = new Mesh(); sm.BakeMesh(m, true); var vs = m.vertices; if (vs.Length == 0) return r.bounds; var b = new Bounds(sm.transform.TransformPoint(vs[0]), Vector3.zero); foreach (var v in vs) b.Encapsulate(sm.transform.TransformPoint(v)); return b; }
        var mf = r.GetComponent<MeshFilter>();
        if (mf && mf.sharedMesh && mf.sharedMesh.isReadable) { var vs = mf.sharedMesh.vertices; var b = new Bounds(r.transform.TransformPoint(vs[0]), Vector3.zero); foreach (var v in vs) b.Encapsulate(r.transform.TransformPoint(v)); return b; }
        return r.bounds;
    }
    void DumpBow(Transform bow) {
        var sb = new StringBuilder();
        sb.Append("BOWDUMP archerPos=" + archer.transform.position.ToString("F2") + " kayaPos=" + (tink ? tink.transform.position.ToString("F2") : "?") + " bowPos=" + bow.position.ToString("F2") + " bowParent=" + PP(bow.parent) + " cam=" + recCam.transform.position.ToString("F2"));
        foreach (var t in bow.GetComponentsInChildren<Transform>(true)) {
            var r = t.GetComponent<Renderer>();
            sb.Append("\n   NODE " + PP(t) + " act=" + t.gameObject.activeInHierarchy + " wp=" + t.position.ToString("F2") + " ls=" + t.lossyScale.ToString("F2"));
            if (r) { var vb = VB(r); sb.Append(" R=" + r.GetType().Name + " en=" + r.enabled + " rb.c=" + r.bounds.center.ToString("F2") + " rb.s=" + r.bounds.size.ToString("F2") + " drawn.c=" + vb.center.ToString("F2") + " drawn.s=" + vb.size.ToString("F2") + " vp=" + recCam.WorldToViewportPoint(vb.center).ToString("F3")); var sm = r as SkinnedMeshRenderer; if (sm) sb.Append(" rootBone=" + (sm.rootBone ? PP(sm.rootBone) : "null") + " bones=" + sm.bones.Length + " mesh=" + (sm.sharedMesh ? sm.sharedMesh.name : "null")); var mf = t.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) sb.Append(" mesh=" + mf.sharedMesh.name); }
        }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) {
            Mesh mm = null; var sm = r as SkinnedMeshRenderer; if (sm) mm = sm.sharedMesh; else { var mf = r.GetComponent<MeshFilter>(); if (mf) mm = mf.sharedMesh; }
            bool bowish = r.name.ToLower().Contains("bow") || (mm && mm.name.ToLower().Contains("bow")) || r.name == "Cube";
            if (bowish) { var vb = VB(r); sb.Append("\n   BOWISH " + PP(r.transform) + " act=" + r.gameObject.activeInHierarchy + " en=" + r.enabled + " mesh=" + (mm ? mm.name : "null") + " drawn.c=" + vb.center.ToString("F2") + " drawn.s=" + vb.size.ToString("F2") + " vp=" + recCam.WorldToViewportPoint(vb.center).ToString("F3")); }
        }
        sb.Append("\n   CAM rot=" + recCam.transform.rotation.eulerAngles.ToString("F1") + " fov=" + recCam.fieldOfView + " aspect=" + recCam.aspect + " main=" + (Camera.main == recCam) + " cams=" + string.Join("|", Camera.allCameras.Select(c => c.name + "@" + c.transform.position.ToString("F1") + " en=" + c.enabled + " depth=" + c.depth + " tt=" + (c.targetTexture ? c.targetTexture.name : "-"))));
        foreach (var an in new[] { archer, tink }) {
            foreach (var mr in an.GetComponentsInChildren<MeshRenderer>()) { var vb = VB(mr); sb.Append("\n   MR " + PP(mr.transform) + " en=" + mr.enabled + " drawn.c=" + vb.center.ToString("F2") + " drawn.s=" + vb.size.ToString("F2") + " vp=" + recCam.WorldToViewportPoint(vb.center).ToString("F3")); }
            foreach (var bn in new[] { HumanBodyBones.Head, HumanBodyBones.Hips }) { var a2 = an.GetComponentInChildren<Animator>(); var bt = a2 && a2.isHuman ? a2.GetBoneTransform(bn) : null; if (bt) sb.Append("\n   BONE " + an.name + " " + bn + " " + bt.position.ToString("F2") + " vp=" + recCam.WorldToViewportPoint(bt.position).ToString("F3")); }
            if (!an) continue;
            foreach (var sm in an.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (sm.transform.IsChildOf(bow) ) continue; var vb = VB(sm); sb.Append("\n   BODY " + an.name + "/" + sm.name + " drawn.c=" + vb.center.ToString("F2") + " drawn.s=" + vb.size.ToString("F2") + " vp=" + recCam.WorldToViewportPoint(vb.center).ToString("F3")); }
        }
        L(sb.ToString());
    }
    void L(string s) { log.AppendLine($"[f{frame} {frame / (float)FPS:F2}s act{act}] " + s); File.WriteAllText(LogPath, log.ToString()); }

    // ---------- capture (nothing is drawn on top of the game image) ----------
    void SetupCapture()
    {
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        tex = new Texture2D(W, H, TextureFormat.RGB24, false);
    }

    void Capture()
    {
        var cam = Camera.main;
        if (!cam) return;
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        var mtFade = FindAnyObjectByType<SNMirrorTransition>();
        float fadeAll = Mathf.Max(fade, mtFade ? mtFade.FadeAmount : 0f);
        if (fadeAll > 0.001f)
        {
            var px = tex.GetPixels32();
            float k = 1f - Mathf.Clamp01(fadeAll);
            for (int i = 0; i < px.Length; i++) { px[i].r = (byte)(px[i].r * k); px[i].g = (byte)(px[i].g * k); px[i].b = (byte)(px[i].b * k); }
            tex.SetPixels32(px);
            tex.Apply();
        }
        File.WriteAllBytes(Path.Combine(OutDir, $"f_{frame:D5}.jpg"), tex.EncodeToJPG(90));
        frame++;
        var sf = System.Environment.GetEnvironmentVariable("SN_STOPFRAME");
        if (!string.IsNullOrEmpty(sf) && frame >= int.Parse(sf)) { L("GB14 debug early stop"); Finish(0); EditorApplication.Exit(0); }
    }

    // telemetry for later review: positions, grounding, clips
    float lastTel;
    int lowY, airborne;
    void Telemetry()
    {
        if (!archer || !tink) return;
        if (archer.transform.position.y < -0.6f || tink.transform.position.y < -0.6f) { lowY++; L($"WARN below floor archer={archer.transform.position:F2} kaya={tink.transform.position:F2}"); }
        if (Time.time - lastTel >= 1f)
        {
            lastTel = Time.time;
            var rooms = SNRoomMarker.All.Where(r => r.visitors.Contains("Timmy_Archer")).Select(r => r.roomIndex).OrderBy(v => v);
            L($"TEL archer={archer.transform.position:F2} g={(am ? am.IsGrounded : false)} crouch={(am ? am.IsCrouching : false)} clip={(am ? am.CurrentClipName() : "")} kaya={tink.transform.position:F2} kg={(tm ? tm.IsGrounded : false)} ai={(ai ? ai.State.ToString() : "")} cam={Camera.main?.transform.position:F1} rooms={string.Join(",", rooms)} dolls={DollStr()} fade={fade:F2}" + BowTel());
        }
    }

    IEnumerator Frames(float seconds)
    {
        int n = Mathf.RoundToInt(seconds * FPS);
        for (int i = 0; i < n; i++) { yield return null; }
    }

    IEnumerator FadeTo(float target, float seconds)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(seconds * FPS));
        float f0 = fade;
        for (int i = 1; i <= n; i++) { fade = Mathf.Lerp(f0, target, i / (float)n); yield return null; }
        fade = target;
    }

    bool Bind()
    {
        archer = Find("Timmy_Archer"); tink = Find("Kaya_Tinkerer");
        if (!archer || !tink) return false;
        am = archer.GetComponent<SNPlayerMotor>(); tm = tink.GetComponent<SNPlayerMotor>();
        ai = tink.GetComponent<SNCompanionAI>(); inter = archer.GetComponent<SNInteractor>();
        am.useExternalInput = true;
        return true;
    }

    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        Application.logMessageReceived += (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + msg); };
        SNActFlow.autoAdvance = false;
        Time.captureFramerate = FPS;
        Application.targetFrameRate = -1;
        SetupCapture();
        capturing = true;
        L("clean recording start " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (UTC+4) gfx=" + SystemInfo.graphicsDeviceType);
        yield return null;
        int lastAct = Act1Only ? 1 : 4;
        int firstAct = 1;
        { var sa = System.Environment.GetEnvironmentVariable("SN_STARTACT"); int v; if (!string.IsNullOrEmpty(sa) && int.TryParse(sa, out v) && v >= 2 && v <= 4) { firstAct = v; lastAct = v; } }
        if (firstAct > 1)
        {
            SNActFlow.autoAdvance = false;
            SceneManager.LoadScene("SN_Ch1_Act" + firstAct + "_SunkenNecropolis");
            yield return null; yield return null;
            SNActFlow.autoAdvance = false;
        }
        for (act = firstAct; act <= lastAct; act++)
        {
            if (act > firstAct)
            {
                // already faded to black: load the next act
                SNActFlow.autoAdvance = false;
                SceneManager.LoadScene("SN_Ch1_Act" + act + "_SunkenNecropolis");
                yield return null; yield return null;
                SNActFlow.autoAdvance = false;
            }
            L("scene=" + SceneManager.GetActiveScene().name);
            float t = Time.time;
            while (!Bind() && Time.time - t < 10f) { yield return null; }
            if (!archer || !tink) { L("ERROR children not found"); Finish(4); yield break; }
            yield return new WaitForSeconds(1.0f);
            // fade in from black
            fade = 1f;
            yield return FadeTo(0f, 0.8f);
            yield return Frames(0.8f);
            L($"act {act} begin archer={archer.transform.position:F2} kaya={tink.transform.position:F2}");
            if (act == 1) yield return Act1();
            if (act == 2) yield return Act2();
            if (act == 3) yield return Act3();
            if (act == 4) yield return Act4();
            yield return ActEnd();
            if ((act == 1 && Act1Only) || act == firstAct && firstAct > 1)
            {
                // Act 1 only: hold on the mirror transition (glow, children drawn in, fade) and stop.
                var mt = FindAnyObjectByType<SNMirrorTransition>();
                float tw = Time.time;
                while (mt && !mt.Finished && Time.time - tw < 20f) { yield return null; }
                Check("mirror transition played (glow, children drawn into the mirror, fade)", mt && mt.Finished, "transition=" + (mt ? (mt.Started ? "started" : "not started") : "missing") + " finished=" + (mt ? mt.Finished : false));
                var bc = archer ? archer.GetComponent<SNBowCarry>() : null;
                Check("bow rides on the archer's back", bc && bc.OnBack, "bowCarry=" + (bc != null) + " onBack=" + (bc ? bc.OnBack : false));
                yield return Frames(1.0f);
            }
            else if (act < 4) yield return FadeTo(1f, 0.8f);
            else { yield return Frames(2.0f); yield return FadeTo(1f, 1.2f); }
        }
        Finish(fail == 0 ? 0 : 3);
    }

    IEnumerator ActEnd()
    {
        var rooms = SNRoomMarker.All.OrderBy(r => r.roomIndex).ToList();
        var exit = FindAnyObjectByType<SNActExit>();
        float tw = Time.time;
        while (exit && !exit.BothArrived && Time.time - tw < 30f) { yield return null; }
        var visitedA = rooms.Where(r => r.visitors.Contains("Timmy_Archer")).Select(r => r.roomIndex).OrderBy(v => v).ToList();
        var visitedK = rooms.Where(r => r.visitors.Contains("Kaya_Tinkerer")).Select(r => r.roomIndex).OrderBy(v => v).ToList();
        Check("all 8 rooms visited by the archer", visitedA.Count == 8, "rooms=" + string.Join(",", visitedA));
        Check("all 8 rooms visited by Kaya", visitedK.Count == 8, "rooms=" + string.Join(",", visitedK));
        Check("both reach the mirror exit", exit && exit.BothArrived, "arrived=" + (exit ? string.Join(",", exit.arrived) : "none") + $" archer={archer.transform.position:F2} kaya={tink.transform.position:F2}");
        yield return Frames(1.5f);
    }

    void Finish(int code)
    {
        capturing = false;
        L($"END frames={frame} duration={frame / (float)FPS:F2}s pass={pass} fail={fail} errors={errors.Count} belowFloorEvents={lowY}" + (errors.Count > 0 ? " first=" + errors[0] : ""));
        File.WriteAllText(Dir + "/DONE_" + tag, code.ToString());
        EditorApplication.Exit(code);
    }

    IEnumerator GoTo(Vector3 target, float timeout, bool run = false)
    {
        float t = Time.time;
        Vector3 last = archer.transform.position; float stuck = 0;
        while (Time.time - t < timeout)
        {
            Vector3 d = Flat(target - archer.transform.position);
            if (d.magnitude < 0.4f) break;
            Vector3 dir = d.normalized;
            if (stuck > 1.5f) dir = Quaternion.Euler(0, 60f, 0) * dir; // sidestep around obstacles
            am.externalMove = dir; am.runInput = run;
            yield return null;
            if (Vector3.Distance(Flat(archer.transform.position), Flat(last)) < 0.003f) stuck += Time.deltaTime; else stuck = 0;
            last = archer.transform.position;
            if (stuck > 4f) stuck = 0;
        }
        am.externalMove = Vector3.zero; am.runInput = false;
        yield return new WaitForSeconds(0.2f);
    }

    // ---------- stealth travel (Act 4 boss hall) ----------
    // Plays like a player would: crouch (harder to spot), hide behind the nearest cover and wait while the doll is
    // close or chasing, move on only when it has moved away. Movement is normal motor input; nothing is teleported.
    SNGiantDoll bossDoll;
    // glass-case stands are not hiding spots: their far side is a pocket against the case where the child gets wedged
    static readonly string[] coverNames = { "Cover_Sarcophagus_1", "Cover_Pillar_1", "Cover_Sarcophagus_2", "Cover_Pillar_2" };

    Vector3 HideSpot(Vector3 from, Vector3 dollPos)
    {
        Vector3 best = from; float bestScore = float.MaxValue;
        foreach (var n in coverNames)
        {
            var c = Find(n);
            if (!c) continue;
            Vector3 cp = Flat(c.transform.position);
            Vector3 away = Flat(cp - dollPos);
            if (away.sqrMagnitude < 0.01f) continue;
            Vector3 spot = cp + away.normalized * 1.7f;
            spot.z = Mathf.Clamp(spot.z, -8.2f, 8.2f);
            spot.x = Mathf.Clamp(spot.x, 61f, 108f);
            float score = Flat(spot - from).magnitude + (Flat(cp - dollPos).magnitude < 3f ? 20f : 0f);
            if (score < bestScore) { bestScore = score; best = spot; }
        }
        return best;
    }

    bool DollThreat(float nearDist)
    {
        if (!bossDoll || bossDoll.mood == SNGiantDoll.Mood.Stunned || bossDoll.mood == SNGiantDoll.Mood.Defeated || bossDoll.mood == SNGiantDoll.Mood.Dormant) return false;
        // only the archer's own danger matters here: the companion is often chased near the checkpoint, and counting it
        // kept the archer hiding forever while the doll hunted Kaya at the west end
        float d = Flat(bossDoll.transform.position - archer.transform.position).magnitude;
        if (bossDoll.mood == SNGiantDoll.Mood.Chase) return d < nearDist + 5f;
        return d < nearDist;
    }

    float lastTr4;
    void Tr4(string tag, Vector3 target)
    {
        if (Time.time - lastTr4 < 2f) return; lastTr4 = Time.time;
        log.AppendLine($"TR4 {tag} t={Time.time:F0} target={target:F1} archer={archer.transform.position:F2} crouch={am.IsCrouching} move={am.externalMove:F2} kaya={tink.transform.position:F2} threat={DollThreat(7.5f)} dolls={DollStr()}");
    }

    // Crouched leg to a point: steers with normal motor input, sidesteps when wedged, and backs off to the south lane
    // to hide if the doll is hunting the archer nearby.
    IEnumerator CrouchLeg(Vector3 target, float timeout, bool flee)
    {
        float t = Time.time;
        am.crouchInput = true;
        Vector3 last = archer.transform.position; float stuck = 0;
        float fleeUntil = 0;
        while (Time.time - t < timeout)
        {
            Vector3 to = Flat(target - archer.transform.position);
            if (to.magnitude < 0.45f) break;
            Tr4("leg", target);
            Vector3 d = to.normalized;
            bool hunted = flee && bossDoll && (bossDoll.mood == SNGiantDoll.Mood.Chase || bossDoll.mood == SNGiantDoll.Mood.Investigate)
                          && Flat(bossDoll.transform.position - archer.transform.position).magnitude < 6f;
            if (hunted) fleeUntil = Time.time + 1.5f;
            if (Time.time < fleeUntil)
            {
                // slip away to the south lane, away from the doll
                Vector3 safe = new Vector3(archer.transform.position.x + (bossDoll.transform.position.x > archer.transform.position.x ? -2f : 2f), 0, -7.6f);
                d = Flat(safe - archer.transform.position).normalized;
            }
            else if (escapeT > 0f) { escapeT -= Time.deltaTime; d = escapeDir; }
            else if (stuck > 1.0f) { escapeT = 1.4f; escapeSign = -escapeSign; escapeDir = new Vector3(d.z, 0, -d.x) * escapeSign + d * 0.3f; escapeDir.Normalize(); d = escapeDir; stuck = 0; }
            am.externalMove = d; am.runInput = false;
            yield return null;
            if (Vector3.Distance(Flat(archer.transform.position), Flat(last)) < 0.003f) stuck += Time.deltaTime; else stuck = 0;
            last = archer.transform.position;
        }
        am.externalMove = Vector3.zero;
    }

    // Stealth route across the boss hall: the boss doll gets stuck against the cover sarcophagus on its patrol line,
    // so waiting for it to walk away never ends. A player instead crouches along the south lane behind the cover.
    IEnumerator SneakTo(Vector3 target, float timeout, float nearDist = 7.5f)
    {
        float t = Time.time;
        const float lane = -7.6f;
        if (Flat(target - archer.transform.position).magnitude > 3f)
        {
            yield return CrouchLeg(new Vector3(archer.transform.position.x, 0, lane), 14f, false);
            yield return CrouchLeg(new Vector3(target.x, 0, lane), timeout * 0.6f, true);
        }
        yield return CrouchLeg(target, Mathf.Max(8f, timeout - (Time.time - t)), true);
        yield return new WaitForSeconds(0.2f);
    }

    float escapeT, escapeSign = 1f;
    Vector3 escapeDir;

    // wait crouched until the doll is far from a spot (used before pulling a lock, since pulling means standing up)
    IEnumerator WaitForDollAway(Vector3 spot, float minDist, float timeout)
    {
        float t = Time.time;
        am.crouchInput = true;
        while (Time.time - t < timeout && bossDoll && bossDoll.mood != SNGiantDoll.Mood.Stunned && bossDoll.mood != SNGiantDoll.Mood.Defeated
               && (Flat(bossDoll.transform.position - spot).magnitude < minDist || bossDoll.mood == SNGiantDoll.Mood.Chase))
        {
            Vector3 hide = HideSpot(archer.transform.position, bossDoll.transform.position);
            Vector3 hd = Flat(hide - archer.transform.position);
            Tr4("wait", spot);
            bool dollNear = Flat(bossDoll.transform.position - archer.transform.position).magnitude < minDist;
            am.externalMove = (dollNear && hd.magnitude > 0.5f) ? hd.normalized : Vector3.zero;
            yield return null;
        }
        am.externalMove = Vector3.zero;
    }

    IEnumerator WalkEastUntil(float stopX, float timeout, float laneZ = 0f)
    {
        float t = Time.time; float stuck = 0;
        // Stuck is judged by how far the child moved over a 0.5 s window, not by the per-frame x change: in batch mode
        // frames are ~1 ms, so a walking child moves < 0.002 m per frame and used to be treated as stuck. The old sidestep
        // also flipped sides every time z crossed the lane, so the child jittered in place (e.g. against the Act 1 room 5 altar).
        Vector3 winPos = archer.transform.position; float winT = Time.time;
        float detourUntil = 0f, detourSide = 0f;
        while (Time.time - t < timeout && archer.transform.position.x < stopX)
        {
            float z = archer.transform.position.z;
            Vector3 dir = new Vector3(1f, 0, Mathf.Clamp((laneZ - z) * 0.4f, -0.7f, 0.7f)).normalized;
            if (Time.time - winT >= 0.5f)
            {
                float moved = Flat(archer.transform.position - winPos).magnitude;
                if (moved < 0.15f) stuck += Time.time - winT; else { stuck = 0f; if (moved > 0.5f) detourUntil = 0f; }
                winPos = archer.transform.position; winT = Time.time;
                if (stuck > 1.2f && Time.time >= detourUntil)
                {
                    // go around the obstacle on one side and keep that side for 3 s
                    detourSide = detourSide == 0f ? (z > laneZ + 0.3f ? -1f : 1f) : -detourSide;
                    if (stuck < 1.8f) detourSide = -1f; // first try the south side (the room 5 altar sits north of the lane)
                    detourUntil = Time.time + 3f;
                }
            }
            if (Time.time < detourUntil) dir = new Vector3(0.35f, 0, detourSide).normalized;
            am.externalMove = dir; am.runInput = false;
            yield return null;
        }
        am.externalMove = Vector3.zero;
        yield return new WaitForSeconds(0.2f);
    }

    IEnumerator UseLever(string name)
    {
        var lever = Find(name);
        if (!lever) { Check("lever exists " + name, false, "missing"); yield break; }
        yield return GoTo(lever.transform.position + new Vector3(-0.7f, 0, -0.7f), 14f);
        if (Flat(lever.transform.position - archer.transform.position).magnitude > 1.6f) yield return GoTo(lever.transform.position + new Vector3(0.7f, 0, -0.7f), 8f);
        bool used = inter.PressInteract();
        log.AppendLine($"INFO use {name}: used={used} action={inter.LastAction} dist={Flat(lever.transform.position - archer.transform.position).magnitude:F2}");
        yield return new WaitForSeconds(3.5f);
    }

    SNActGate Gate(string name) { var g = Find(name); return g ? g.GetComponent<SNActGate>() : null; }

    // Push a pushable by holding interact and walking into it toward a target spot.
    IEnumerator PushTo(string crateName, Vector3 spot, float timeout)
    {
        var crate = Find(crateName);
        if (!crate) { Check("pushable exists " + crateName, false, "missing"); yield break; }
        float t = Time.time;
        Vector3 c0 = crate.transform.position;
        float pd = 0;
        while (Time.time - t < timeout)
        {
            Vector3 c = crate.transform.position;
            if (Time.time - t >= pd) { pd += 2f; var prb = crate.GetComponent<Rigidbody>(); var ps = crate.GetComponent<SNPushable>(); var pbc = crate.GetComponent<BoxCollider>();
                var sb = new StringBuilder();
                sb.Append($"DBG push {crateName} t={Time.time - t:F1} crate={c:F2} archer={archer.transform.position:F2} kaya={tink.transform.position:F2} grab={inter.IsGrabbing} act={inter.LastAction} grip={am.Grip} des={am.DesiredPlanarDir:F2} held={am.interactHeld} vel={(prb ? prb.linearVelocity.ToString("F2") : "")} kin={(prb ? prb.isKinematic : false)} cons={(prb ? prb.constraints.ToString() : "")} pushEvents={(ps ? ps.pushEvents : -1)} slide={(crate.GetComponent<SNSlideBody>() != null)} bc={(pbc ? pbc.center.ToString("F2") + "/" + pbc.size.ToString("F2") : "")} bounds={(pbc ? pbc.bounds.min.ToString("F2") + ".." + pbc.bounds.max.ToString("F2") : "")}");
                if (pbc) foreach (var oc in Physics.OverlapBox(pbc.bounds.center, pbc.bounds.extents + new Vector3(0.1f, 0.1f, 0.1f), crate.transform.rotation, ~0, QueryTriggerInteraction.Ignore)) if (oc.transform != crate.transform && !oc.transform.IsChildOf(crate.transform)) sb.Append($" | near {oc.name}");
                log.AppendLine(sb.ToString()); }
            if (Flat(spot - c).magnitude < 0.45f) break;
            Vector3 pushDir = Flat(spot - c).normalized;
            Vector3 stand = c - pushDir * 1.25f;
            // misaligned while pushing (the crate slides away from the child, so a sideways child sends it off course):
            // let go and walk back to the spot behind the crate
            bool misaligned = false;
            if (inter.IsGrabbing && inter.CurrentPush == crate.GetComponent<SNPushable>())
            {
                Vector3 n = Flat(c - archer.transform.position).normalized;
                misaligned = Vector3.Dot(n, pushDir) < 0.94f;
            }
            if (misaligned) { am.interactHeld = false; inter.ReleaseGrab(); }
            if ((Flat(stand - archer.transform.position).magnitude > 0.35f && !inter.IsGrabbing) || misaligned)
            {
                // walk to the spot behind the crate without grabbing; circle around the crate if it blocks the way
                am.interactHeld = false;
                Vector3 a = archer.transform.position;
                Vector3 goal = stand;
                Vector3 side = new Vector3(-pushDir.z, 0f, pushDir.x);
                float lat = Vector3.Dot(Flat(a - c), side);
                float behindAmt = Vector3.Dot(Flat(a - c), -pushDir);
                if (behindAmt < 0.2f && Flat(c - a).magnitude < 2.6f)
                    goal = c + side * (lat >= 0f ? 1f : -1f) * 2.0f - pushDir * 1.6f; // swing around the side
                Vector3 d = Flat(goal - a);
                am.externalMove = d.normalized;
                yield return null;
                continue;
            }
            am.interactHeld = true;
            am.externalMove = Flat(c - archer.transform.position).normalized; // walk straight into the crate
            yield return null;
        }
        am.interactHeld = false; am.externalMove = Vector3.zero;
        inter.ReleaseGrab();
        yield return new WaitForSeconds(0.4f);
        log.AppendLine($"INFO push {crateName}: from {c0:F2} to {crate.transform.position:F2} target {spot:F2}");
    }

    // Pull a pullable: stand at its handle, hold interact, walk away from it.
    IEnumerator PullAway(string name, Vector3 awayDir, float seconds)
    {
        var obj = Find(name);
        if (!obj) { Check("pullable exists " + name, false, "missing"); yield break; }
        var q = obj.GetComponent<SNPullable>();
        Vector3 hp = q && q.handle ? q.handle.position : obj.transform.position;
        Vector3 c0 = obj.transform.position;
        // stand on the side the handle faces, i.e. opposite to away? The child stands next to the object on the side it will step back toward.
        Vector3 stand = obj.transform.position + awayDir.normalized * 1.3f;
        yield return GoTo(stand, 12f);
        log.AppendLine($"DBG pull {name}: obj={obj.transform.position:F2} handle={hp:F2} stand={stand:F2} archer={archer.transform.position:F2} kaya={tink.transform.position:F2} slideAxis={q?.slideAxis}");
        float t = Time.time; float nd = 0;
        while (Time.time - t < seconds)
        {
            if (Time.time - t >= nd) { nd += 0.5f; log.AppendLine($"DBG   t={Time.time - t:F1} obj={obj.transform.position:F2} archer={archer.transform.position:F2} kaya={tink.transform.position:F2} grip={am.Grip} act={inter.LastAction} des={am.DesiredPlanarDir:F2} held={am.interactHeld}"); }
            am.interactHeld = true;
            am.externalMove = awayDir.normalized;
            yield return null;
        }
        {
            var rb = obj.GetComponent<Rigidbody>(); var bc = obj.GetComponent<Collider>();
            var sb = new StringBuilder();
            sb.Append($"DBG end pull {name}: obj={obj.transform.position:F2} archer={archer.transform.position:F2} vel={(rb ? rb.linearVelocity.ToString("F2") : "")} sleeping={(rb ? rb.IsSleeping() : false)} kin={(rb ? rb.isKinematic : false)} fixedDt={Time.fixedDeltaTime} frame={Time.frameCount} simMode={Physics.simulationMode}");
            if (bc) foreach (var c in Physics.OverlapBox(bc.bounds.center, bc.bounds.extents + new Vector3(0.15f, 0.15f, 0.15f), obj.transform.rotation, ~0, QueryTriggerInteraction.Collide))
                if (c.transform != obj.transform && !c.transform.IsChildOf(obj.transform)) sb.Append($" | near {c.name} trig={c.isTrigger} b={c.bounds.min:F2}..{c.bounds.max:F2}");
            sb.Append($" | own bounds {bc.bounds.min:F2}..{bc.bounds.max:F2}");
            log.AppendLine(sb.ToString());
        }
        am.interactHeld = false; am.externalMove = Vector3.zero;
        inter.ReleaseGrab();
        yield return new WaitForSeconds(0.3f);
        log.AppendLine($"INFO pull {name}: moved {Vector3.Distance(Flat(c0), Flat(obj.transform.position)):F2} m, pullEvents={(q ? q.pullEvents : -1)}");
    }

    IEnumerator ToMirror()
    {
        var mirror = Find("MagicMirror_Portal");
        yield return GoTo(mirror.transform.position + new Vector3(-0.3f, 0, -1.6f), 18f);
    }

    // ---------- Act 1: design-rule checks ----------
    IEnumerator Act1()
    {
        // facing: move +X, then -Z, check forward aligns with movement
        am.externalMove = Vector3.right;
        float t = Time.time; while (Time.time - t < 1.5f) { yield return null; }
        float a1 = Vector3.Angle(Flat(archer.transform.forward), Vector3.right);
        am.externalMove = Vector3.back;
        t = Time.time; while (Time.time - t < 1.5f) { yield return null; }
        float a2 = Vector3.Angle(Flat(archer.transform.forward), Vector3.back);
        am.externalMove = Vector3.zero;
        Check("archer faces movement direction (east, then toward camera)", a1 < 15f && a2 < 15f, $"angleEast={a1:F1} angleTowardCamera={a2:F1}");

        // wall sliding: push diagonally into the back wall, should slide along it, no bounce back
        yield return GoTo(new Vector3(8f, 0, 6.5f), 10f);
        Vector3 p0 = archer.transform.position;
        am.externalMove = new Vector3(1f, 0, 1f).normalized;
        float maxZ = p0.z; float minX = p0.x;
        t = Time.time; while (Time.time - t < 3f) { yield return null; maxZ = Mathf.Max(maxZ, archer.transform.position.z); }
        Vector3 p1 = archer.transform.position;
        am.externalMove = Vector3.zero;
        Check("wall: slides along the wall instead of stopping or bouncing", p1.x - p0.x > 1.5f && p1.z < 8.6f, $"from {p0:F2} to {p1:F2}");

        // pullable: drawer cabinet in room 4
        var cab = Find("DrawerCabinet_Pullable_R4");
        Check("pullable with handle exists in Act 1", cab && cab.GetComponent<SNPullable>() && cab.GetComponent<SNPullable>().handle, "cabinet=" + (cab != null));
        if (cab)
        {
            yield return GoTo(new Vector3(52f, 0, -3f), 30f);
            Vector3 c0 = cab.transform.position;
            // approach from the west (handle side): pull west
            yield return PullAway("DrawerCabinet_Pullable_R4", Vector3.left, 4f);
            float moved = Vector3.Distance(Flat(c0), Flat(cab.transform.position));
            Check("pullable slides when pulled", moved > 0.5f, $"moved={moved:F2}");
        }
        var crate = Find("Crate_Pushable");
        Check("pushable crate exists in Act 1", crate && crate.GetComponent<SNPushable>(), "crate=" + (crate != null));

        // finish the act like the original test
        yield return WalkEastUntil(109.3f, 150f);
        Check("archer reaches the closed portcullis", archer.transform.position.x > 108.5f, "x=" + archer.transform.position.x.ToString("F2"));
        var pc = Find("Portcullis");
        yield return UseLever("Lever_Portcullis");
        var link = Find("Lever_Portcullis").GetComponent<SNGateLink>();
        Check("lever raises portcullis", link && link.IsOpen, "open=" + (link ? link.IsOpen : false));
        yield return WalkEastUntil(115.5f, 30f);
        yield return ToMirror();
        yield return ActEnd();
    }
    // ---------- Act 2: mechanisms ----------
    IEnumerator Act2()
    {
        yield return WalkEastUntil(28.5f, 60f);
        var g1 = Gate("Portcullis_A2R2");
        Check("gate 1 (room 2) closed before lever", g1 && !g1.IsOpen && archer.transform.position.x < 29.8f, $"x={archer.transform.position.x:F2} open={(g1 ? g1.IsOpen : false)}");
        yield return UseLever("Lever_Gate_A2R2");
        Check("lever opens gate 1", g1 && g1.IsOpen, "open=" + (g1 ? g1.IsOpen : false));
        yield return WalkEastUntil(43.8f, 40f);

        var g2 = Gate("IronGate_A2R3");
        Check("gate 2 (room 3) closed before plate", g2 && !g2.IsOpen && archer.transform.position.x < 44.8f, $"x={archer.transform.position.x:F2} open={(g2 ? g2.IsOpen : false)}");
        var plate = Find("Plate_A2R3");
        yield return PushTo("Crate_Pushable_A2R3", plate.transform.position, 40f);
        yield return new WaitForSeconds(3.5f);
        var pl = plate.GetComponent<SNPressurePlate>();
        Check("crate pushed onto plate opens gate 2", g2 && g2.IsOpen && pl.Pressed, $"gateOpen={(g2 ? g2.IsOpen : false)} platePressed={pl.Pressed} by={pl.PressedBy}");
        yield return WalkEastUntil(58.5f, 40f);

        var g3 = Gate("Portcullis_A2R4");
        Check("gate 3 (room 4) closed before lever", g3 && !g3.IsOpen && archer.transform.position.x < 59.8f, $"x={archer.transform.position.x:F2}");
        var cab = Find("DrawerCabinet_Pullable_A2R4");
        Vector3 cab0 = cab ? cab.transform.position : Vector3.zero;
        yield return PullAway("DrawerCabinet_Pullable_A2R4", Vector3.back, 4f);
        log.AppendLine($"INFO cabinet moved {(cab ? Vector3.Distance(Flat(cab0), Flat(cab.transform.position)) : -1):F2}");
        yield return UseLever("Lever_Gate_A2R4");
        Check("lever opens gate 3", g3 && g3.IsOpen, "open=" + (g3 ? g3.IsOpen : false));
        yield return WalkEastUntil(81.5f, 50f);

        var g4 = Gate("StoneDoor_A2R6");
        Check("stone door (room 6) closed before plates", g4 && !g4.IsOpen && archer.transform.position.x < 82.8f, $"x={archer.transform.position.x:F2}");
        var pa = Find("Plate_A2R6a"); var pb = Find("Plate_A2R6b");
        yield return PushTo("Crate_Pushable_A2R6", pa.transform.position, 40f);
        yield return GoTo(pb.transform.position, 12f);
        yield return new WaitForSeconds(3.5f);
        Check("crate on plate A + child on plate B opens stone door", g4 && g4.IsOpen, $"doorOpen={(g4 ? g4.IsOpen : false)} plateA={pa.GetComponent<SNPressurePlate>().Pressed}({pa.GetComponent<SNPressurePlate>().PressedBy}) plateB={pb.GetComponent<SNPressurePlate>().Pressed}({pb.GetComponent<SNPressurePlate>().PressedBy})");
        yield return WalkEastUntil(109.3f, 60f);
        var g5 = Gate("Portcullis");
        Check("exit portcullis closed before lever", g5 && !g5.IsOpen, "open=" + (g5 ? g5.IsOpen : false));
        yield return UseLever("Lever_Portcullis");
        Check("lever opens exit portcullis", g5 && g5.IsOpen, "open=" + (g5 ? g5.IsOpen : false));
        yield return WalkEastUntil(115.5f, 30f);
        yield return ToMirror();
    }

    IEnumerator TraceA3()
    {
        float t0 = Time.time;
        while (Time.time - t0 < 125f && am.crouchInput)
        {
            log.AppendLine($"TR3 t={Time.time - t0:F0} archer={archer.transform.position:F2} crouch={am.IsCrouching} move={am.externalMove:F2} kaya={tink.transform.position:F2} ai={(ai ? ai.State : "")} grounded={am.IsGrounded} ts={Time.timeScale} dolls={DollStr()}");
            yield return new WaitForSeconds(3f);
        }
    }

    // ---------- Act 3: gauntlet ----------
    IEnumerator Act3()
    {
        var dolls = FindObjectsByType<SNGiantDoll>();
        Check("giant dolls placed in the gauntlet", dolls.Length >= 3, "dolls=" + dolls.Length + " " + string.Join(",", dolls.Select(d => d.name)));
        // sneak: crouch through rooms 2-4
        am.crouchInput = true;
        StartCoroutine(TraceA3());
        yield return WalkEastUntil(60.5f, 120f);
        am.crouchInput = false;
        int catchesBefore = dolls.Sum(d => d.catches);
        log.AppendLine($"INFO after stealth section x={archer.transform.position.x:F2} dollCatches={catchesBefore} moods=" + string.Join(",", dolls.Select(d => d.name + ":" + d.mood)));
        Check("crouched archer crosses the doll rooms 2-4", archer.transform.position.x > 59f, "x=" + archer.transform.position.x.ToString("F2"));
        // chase
        yield return WalkEastUntil(75.5f, 40f, 0f);
        var chase = dolls.FirstOrDefault(d => d.name.Contains("Chase"));
        log.AppendLine($"INFO chase doll mood={(chase ? chase.mood.ToString() : "none")} pos={(chase ? chase.transform.position.ToString("F2") : "")} catches={(chase ? chase.catches : -1)}");
        Check("chase doll woke and pursued", chase && chase.mood != SNGiantDoll.Mood.Dormant, "mood=" + (chase ? chase.mood.ToString() : "none"));
        Check("archer reaches the refuge (room 6)", archer.transform.position.x > 75f, "x=" + archer.transform.position.x.ToString("F2"));
        yield return WalkEastUntil(109.3f, 80f);
        var g5 = Gate("Portcullis");
        yield return UseLever("Lever_Portcullis");
        Check("lever opens exit portcullis", g5 && g5.IsOpen, "open=" + (g5 ? g5.IsOpen : false));
        yield return WalkEastUntil(115.5f, 30f);
        yield return ToMirror();
        log.AppendLine("INFO total doll catches=" + dolls.Sum(d => d.catches));
    }

    // ---------- Act 4: boss ----------
    IEnumerator Act4()
    {
        var bf = FindAnyObjectByType<SNBossFight>();
        Check("boss fight present", bf != null && bf.doll != null, "boss=" + (bf != null));
        if (!bf) yield break;
        bossDoll = bf.doll;
        yield return WalkEastUntil(62.5f, 120f);
        Check("archer reaches the boss hall", archer.transform.position.x > 61f, "x=" + archer.transform.position.x.ToString("F2"));
        var exitGate = Gate("Portcullis");
        Check("boss exit gate locked at start", exitGate && exitGate.locked, "locked=" + (exitGate ? exitGate.locked : false));
        // phase 1: pull the three case locks
        var lockStart = new Vector3[4];
        for (int i = 1; i <= 3; i++) { var l0 = Find("CaseLock_Pullable_" + i); lockStart[i] = l0 ? l0.transform.position : Vector3.zero; }
        for (int i = 1; i <= 3; i++)
        {
            var lk = Find("CaseLock_Pullable_" + i);
            if (!lk) continue;
            // the doll may catch the child on the way and put it back at the checkpoint; retry like a player would
            Vector3 lstand = lockStart[i] + new Vector3(0, 0, -1.3f);
            for (int attempt = 0; attempt < 10; attempt++)
            {
                if (Vector3.Distance(Flat(lk.transform.position), Flat(lockStart[i])) >= 1.2f) break;
                yield return SneakTo(lstand + new Vector3(0, 0, -1.5f), 45f);
                yield return WaitForDollAway(lstand, 7f, 10f);
                am.crouchInput = false;
                yield return GoTo(lk.transform.position + new Vector3(0, 0, -1.6f), 8f);
                if (Flat(lk.transform.position + new Vector3(0, 0, -1.3f) - archer.transform.position).magnitude > 1.2f) { log.AppendLine($"INFO lock {i} attempt {attempt}: not at lock, archer={archer.transform.position:F2}"); continue; }
                yield return PullAway("CaseLock_Pullable_" + i, Vector3.back, 4.5f);
                if (Vector3.Distance(Flat(lk.transform.position), Flat(lockStart[i])) >= 1.2f) break;
            }
            log.AppendLine($"INFO boss phase={bf.Phase} locksOpened={bf.LocksOpened} dollMood={bf.doll.mood} catches={bf.doll.catches}");
        }
        Check("phase 1: three case locks pulled", bf.LocksOpened >= 3 || bf.Phase >= 2, $"locksOpened={bf.LocksOpened} phase={bf.Phase}");
        // phase 2: push the stone block onto the plate (retry if the doll carried the child off mid-push)
        var plate = Find("Plate_Boss");
        am.crouchInput = false;
        var bfPlate = plate.GetComponent<SNPressurePlate>();
        // push, and if the doll carried the child off or the push ran out of time, go back and keep pushing (like a player)
        float pushBudget = Time.time + 260f;
        for (int pushTry = 0; pushTry < 4 && Time.time < pushBudget; pushTry++)
        {
            yield return PushTo("StoneBlock_Pushable_Boss", plate.transform.position, Mathf.Min(120f, pushBudget - Time.time));
            yield return new WaitForSeconds(1.0f);
            if (bf.Defeated || bfPlate.Pressed) break;
            log.AppendLine($"INFO push retry {pushTry}: block={Find("StoneBlock_Pushable_Boss").transform.position:F2} dolls={DollStr()}");
        }
        yield return new WaitForSeconds(1.0f);
        Check("phase 2: block on plate pins the doll (boss defeated)", bf.Defeated, $"phase={bf.Phase} defeated={bf.Defeated} dollMood={bf.doll.mood} plate={plate.GetComponent<SNPressurePlate>().Pressed}");
        Check("boss exit gate unlocked after defeat", exitGate && exitGate.IsOpen, "open=" + (exitGate ? exitGate.IsOpen : false));
        yield return WalkEastUntil(115.5f, 40f);
        yield return ToMirror();
        log.AppendLine($"INFO boss catches={bf.doll.catches} handled={bf.CatchesHandled}");
    }
    string DollStr()
    {
        var ds = FindObjectsByType<SNGiantDoll>();
        return string.Join(",", ds.Select(d => $"{d.name}{d.transform.position:F1}:{d.mood}:c{d.catches}"));
    }

    float traceStart;

    // ---------- recording camera: same 3/4 angle as the game camera, moved closer so the children read clearly ----------
    SNCameraRig rig;
    Camera recCam;
    Vector3 camPos, camLook;
    bool camInit;
    public static Vector3 CamOffset = new Vector3(-3.2f, 4.0f, -9.0f);
    void UpdateCamera()
    {
        if (!recCam) { recCam = Camera.main; camInit = false; fgHidden = false; if (!recCam) return; }
        if (!rig || rig.gameObject != recCam.gameObject) { rig = recCam.GetComponent<SNCameraRig>(); }
        if (rig && rig.enabled) rig.enabled = false;
        if (!fgHidden)
        {
            // recording-only: the camera-attached out-of-focus foreground silhouettes (dead tree, broken pillar, rocks)
            // were placed for the far game camera; with the closer recording camera they cover the children.
            var fg = recCam.transform.Find("Foreground_OutOfFocus");
            if (fg) { fg.gameObject.SetActive(false); L("recording camera: hid Foreground_OutOfFocus"); }
            fgHidden = true;
            GB13Visuals();
        }
        if (!archer || !tink) return;
        Vector3 c = (archer.transform.position + tink.transform.position) * 0.5f;
        float spread = Vector3.Distance(Flat(archer.transform.position), Flat(tink.transform.position));
        Vector3 want = c + CamOffset * (1f + Mathf.Clamp01((spread - 3f) / 8f) * 0.5f);
        if (want.z < -8.3f) want.z = -8.3f; // stay inside the south front wall (at z=-9.05)
        Vector3 lt = c + Vector3.up * 0.8f;
        float dt = 1f / FPS;
        if (!camInit) { camPos = want; camLook = lt; camInit = true; camVel = Vector3.zero; lookVel = Vector3.zero; avoid = Vector3.zero; avoidVel = Vector3.zero; avoidTarget = Vector3.zero; }
        // critically damped follow with a speed cap, so a child returned to a checkpoint after a doll catch
        // makes the camera glide after them instead of whipping
        camPos = Vector3.SmoothDamp(camPos, want, ref camVel, 0.7f, 7f, dt);

        // occlusion avoidance: if tall foreground geometry (lychgate roof, room divider walls) sits close in front of the
        // lens or hides a child, lift the camera up and/or shift it to the children's side (+x) to the nearest clear spot.
        // Low props along the bottom edge of the frame (graves, front rails) do not trigger a move.
        bool plainClear = IsClear(camPos, c);
        if (plainClear) avoidTarget = Vector3.zero;
        else if (!(avoidTarget.sqrMagnitude > 0.0001f && IsClear(camPos + avoidTarget, c)))
        {
            Vector3 best = avoidTarget; float bestCost = float.MaxValue; bool found = false;
            float[] dys = { 1.5f, 3f, 4.5f, 6f };
            float[] dxs = { 0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, -1f, -2f, -3f, -4f, -5f, -6f };
            // pass 0: lift / shift right only; pass 1: allow shifting left
            for (int pass = 0; pass < 2 && !found; pass++)
            foreach (float dy in dys)
            foreach (float dx in dxs)
            {
                if (pass == 0 && dx < 0f) continue;
                Vector3 off = new Vector3(dx, dy, 0f);
                Vector3 p = camPos + off;
                if (p.x < -0.2f || p.x > 119.6f) continue;
                if (!IsClear(p, c)) continue;
                float cost = Mathf.Abs(dx) * 1.0f + 0.8f * dy + (dx < 0f ? 4f : 0f) + 0.3f * (off - avoidTarget).magnitude;
                if (cost < bestCost) { bestCost = cost; best = off; found = true; }
            }
            if (found && best != avoidTarget) L($"camera avoid -> ({best.x:F1},{best.y:F1})");
            if (found) avoidTarget = best;
        }
        avoid = Vector3.SmoothDamp(avoid, avoidTarget, ref avoidVel, 0.6f, 5f, dt);
        // never let the smoothed path cut through an occluder: if an in-between position is blocked, lift upward
        Vector3 trial = camPos + avoid;
        if (!IsClear(trial, c) && (avoid - avoidTarget).magnitude > 0.05f)
        {
            Vector3 up = avoid; bool ok = false;
            for (int k = 1; k <= 8 && !ok; k++) { up = avoid + Vector3.up * 0.75f * k; if (IsClear(camPos + up, c)) ok = true; }
            if (ok) avoid = Vector3.MoveTowards(avoid, up, 5f * dt);
            else avoid = Vector3.MoveTowards(avoid, avoidTarget, 5f * dt);
        }

        camLook = Vector3.SmoothDamp(camLook, lt, ref lookVel, 0.7f, 7f, dt);
        Vector3 finalPos = camPos + avoid;
        // GB-6: while the children pass the room 8 divider wall (x=111), rise above the wall and move onto the
        // mirror side so the divider never hides them.
        if (act == 1)
        {
            float cx = c.x;
            float w = Mathf.Clamp01((cx - 105.5f) / 2.5f) * Mathf.Clamp01((117.5f - cx) / 2.0f);
            if (w > 0f)
            {
                Vector3 over = new Vector3(Mathf.Max(finalPos.x, 112.6f), Mathf.Max(finalPos.y, 10.5f), Mathf.Max(finalPos.z, -6.2f));
                finalPos = Vector3.Lerp(finalPos, over, w);
            }
        }
        // GB-14: at the mirror, push the camera in toward the glass so the children are clearly seen being drawn in and shrinking.
        var mtCam = FindAnyObjectByType<SNMirrorTransition>();
        if (mtCam && mtCam.Started)
        {
            if (mirrorCamT < 0f) { mirrorCamT = 0f; mirrorCamFrom = finalPos; mirrorLookFrom = camLook; }
            mirrorCamT += dt;
            float mk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(mirrorCamT / 2.2f));
            Vector3 mc = (archer.transform.position + tink.transform.position) * 0.5f;
            Vector3 mTarget = new Vector3(mc.x - 1.2f, 2.6f, mc.z - 5.2f);
            finalPos = Vector3.Lerp(mirrorCamFrom, mTarget, mk);
            camLook = Vector3.Lerp(mirrorLookFrom, new Vector3(mc.x + 0.6f, 1.3f, mc.z + 1.2f), mk);
        }
        recCam.transform.position = finalPos;
        recCam.transform.rotation = Quaternion.LookRotation(camLook - finalPos);
    }
    bool fgHidden;
    float mirrorCamT = -1f; Vector3 mirrorCamFrom, mirrorLookFrom;
    Vector3 camVel, lookVel;
    Vector3 avoid, avoidVel, avoidTarget;

    static bool Ignored(Collider col)
    {
        if (!col) return true;
        string n = col.transform.name;
        if (n.StartsWith("Floor") || n.StartsWith("Water") || n.StartsWith("Diorama") || n.StartsWith("Bound_")) return true;
        string root = col.transform.root.name;
        if (root.StartsWith("Timmy") || root.StartsWith("Kaya")) return true;
        return false;
    }
    static bool LowProp(Collider col)
    {
        var r = col.GetComponent<Renderer>() ?? col.GetComponentInParent<Renderer>() ?? col.GetComponentInChildren<Renderer>();
        if (!r) return col.bounds.max.y < 1.6f;
        return r.bounds.max.y < 1.6f;
    }
    static readonly RaycastHit[] hitBuf = new RaycastHit[32];
    static readonly Collider[] colBuf = new Collider[32];
    bool IsClear(Vector3 pos, Vector3 center)
    {
        int n = Physics.OverlapSphereNonAlloc(pos, 0.45f, colBuf, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (!Ignored(colBuf[i])) return false;
        Quaternion rot = Quaternion.LookRotation(center + Vector3.up * 0.8f - pos);
        int blocked = 0;
        const int NX = 20, NY = 12;
        for (int iy = 0; iy < NY; iy++) for (int ix = 0; ix < NX; ix++)
        {
            var ray = recCam.ViewportPointToRay(new Vector3((ix + 0.5f) / NX, (iy + 0.5f) / NY, 0));
            ray = new Ray(pos, rot * Quaternion.Inverse(recCam.transform.rotation) * ray.direction);
            int hc = Physics.RaycastNonAlloc(ray, hitBuf, 6.5f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hc; i++) if (!Ignored(hitBuf[i].collider))
            {
                if (iy <= 2 && LowProp(hitBuf[i].collider)) break; // bottom band: low foreground props are fine
                blocked++; break;
            }
        }
        if (blocked > 3) return false;
        // each child must be visible (chest and head)
        foreach (var kid in new[] { archer, tink })
        {
            foreach (float hy in new[] { 0.7f, 1.35f })
            {
                Vector3 tgt = kid.transform.position + Vector3.up * hy;
                Vector3 d = tgt - pos;
                int hc = Physics.RaycastNonAlloc(pos, d.normalized, hitBuf, d.magnitude - 0.35f, ~0, QueryTriggerInteraction.Ignore);
                int b = 0;
                for (int i = 0; i < hc; i++) if (!Ignored(hitBuf[i].collider)) b++;
                if (b > 0 && hy > 1f) return false;
                if (b > 1) return false;
            }
        }
        return true;
    }

    void LateUpdate()
    {
        if (!capturing || rt == null) return;
        UpdateCamera();
        Telemetry();
        Capture();
    }

    bool gb13Done;
    // GB-13 recording-time visual fixes: no depth-of-field haze, readable backdrop stone, lychgate roof without shadow speckle,
    // and the cross on the lychgate roof removed from the rendered mesh.
    void GB13Visuals()
    {
        if (gb13Done) return;
        gb13Done = true;
        foreach (var v in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include))
        {
            var prof = v.profile;
            if (!prof) continue;
            if (prof.TryGet(out UnityEngine.Rendering.Universal.DepthOfField dof)) { dof.active = false; L("GB13: depth of field off"); }
            // GB-14: the pale blurred band along the bottom of the frame is a post-processing pass (probe: turning the
            // camera's post-processing off removes it, switching off single volume effects does not). Record without it.
            if (recCam) { var cd = recCam.GetUniversalAdditionalCameraData(); if (cd) { cd.renderPostProcessing = false; L("GB14: camera post-processing off"); } }
        }
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            string path = r.transform.name; var t = r.transform.parent;
            while (t) { path = t.name + "/" + path; t = t.parent; }
            if (path.Contains("VoidBackdrop_OutsideSet"))
            {
                foreach (var m in r.materials)
                {
                    if (!m) continue;
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0.95f, 0.9f, 0.82f));
                    var bt = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    if (bt && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", bt);
                }
            }
        }
        var lg = GameObject.Find("Lychgate");
        if (lg)
        {
            foreach (var r in lg.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            foreach (var mf in lg.GetComponentsInChildren<MeshFilter>())
            {
                var src = mf.sharedMesh;
                if (!src) continue;
                var mesh = Instantiate(src);
                var vs = mesh.vertices;
                float top = float.MinValue;
                foreach (var v in vs) top = Mathf.Max(top, v.y);
                // model top: roof ridge ~3.3, cross rises above it. Drop triangles whose centre is above the ridge top.
                var wv = new Vector3[vs.Length];
                for (int i = 0; i < vs.Length; i++) wv[i] = mf.transform.TransformPoint(vs[i]);
                float wtop = float.MinValue; foreach (var v in wv) wtop = Mathf.Max(wtop, v.y);
                int removed = 0;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var tris = mesh.GetTriangles(sm);
                    var keep = new List<int>();
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        float cy = (wv[tris[i]].y + wv[tris[i + 1]].y + wv[tris[i + 2]].y) / 3f;
                        if (cy > wtop - 0.62f) { removed++; continue; }
                        keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                    }
                    mesh.SetTriangles(keep, sm);
                }
                mf.sharedMesh = mesh;
                L($"GB13: lychgate {mf.name} top={wtop:F2} removedCrossTris={removed} shadowCastOff");
            }
        }
    }
}
