// Play Mode verification for Chapter 1 Acts 1-4 (scripted input through the external-input path, solo AI companion).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNCh1ActsTest
{
    public const string Flag = "/workspace/spiral-nightmares/_ch1/run_acttest.flag";
    public static void Run()
    {
        var args = System.Environment.GetCommandLineArgs();
        int act = 1;
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-snAct") int.TryParse(args[i + 1], out act);
        File.WriteAllText(Flag, act.ToString());
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + act + "_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
    }
}

[InitializeOnLoad]
public static class SNCh1ActsTestHook
{
    static SNCh1ActsTestHook() { EditorApplication.playModeStateChanged += OnPlay; }
    static void OnPlay(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !File.Exists(SNCh1ActsTest.Flag)) return;
        int act = int.Parse(File.ReadAllText(SNCh1ActsTest.Flag).Trim());
        File.Delete(SNCh1ActsTest.Flag);
        var t = new GameObject("SNCh1ActsTest").AddComponent<SNCh1ActsTestRunner>();
        t.act = act;
    }
}

public class SNCh1ActsTestRunner : MonoBehaviour
{
    public int act;
    StringBuilder log = new StringBuilder();
    int pass, fail;
    List<string> errors = new List<string>();
    GameObject archer, tink;
    SNPlayerMotor am, tm;
    SNInteractor inter;
    SNCompanionAI ai;
    string Report => $"/workspace/spiral-nightmares/Logs/PlayModeTest_Ch1_Act{act}.txt";

    void Check(string n, bool ok, string d) { if (ok) pass++; else fail++; log.AppendLine((ok ? "PASS " : "FAIL ") + n + " | " + d); }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static GameObject Find(string n) => GameObject.Find(n);

    IEnumerator Start()
    {
        Application.logMessageReceived += (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + msg); };
        SNActFlow.autoAdvance = false;
        log.AppendLine($"Chapter 1 Act {act} Play Mode test, started " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (UTC+4)");
        double start = EditorApplication.timeSinceStartup;
        traceStart = Time.realtimeSinceStartup;
        StartCoroutine(Watchdog());
        yield return new WaitForSeconds(1.5f);
        archer = Find("Timmy_Archer"); tink = Find("Kaya_Tinkerer");
        Check("scene objects present", archer && tink, $"Timmy_Archer={archer != null} Kaya_Tinkerer={tink != null}");
        if (!archer || !tink) { Finish(); yield break; }
        am = archer.GetComponent<SNPlayerMotor>(); tm = tink.GetComponent<SNPlayerMotor>();
        ai = tink.GetComponent<SNCompanionAI>(); inter = archer.GetComponent<SNInteractor>();
        am.useExternalInput = true;
        yield return new WaitForSeconds(0.5f);
        Check("archer grounded", am.IsGrounded, "pos=" + archer.transform.position.ToString("F2"));
        var rooms = SNRoomMarker.All.OrderBy(r => r.roomIndex).ToList();
        Check("8 room triggers present", rooms.Count == 8, "count=" + rooms.Count + " names=" + string.Join(",", rooms.Select(r => r.roomName)));

        if (act == 1) yield return Act1Rules();
        if (act == 2) yield return Act2();
        if (act == 3) yield return Act3();
        if (act == 4) yield return Act4();
        if (act != 1) yield return CommonEnd();

        // shared checks
        var chalk = Find("Ren_Chalk_Handprints");
        int chalkCount = chalk ? chalk.GetComponentsInChildren<UnityEngine.Rendering.Universal.DecalProjector>().Length : 0;
        Check("chalk handprint trail placed", chalkCount >= 12, "decals=" + chalkCount);
        int vis = 0, prim = 0; var primNames = new List<string>();
        foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (!mr || !mr.enabled) continue;
            vis++;
            var mesh = mf.sharedMesh;
            string path = mesh ? AssetDatabase.GetAssetPath(mesh) : "";
            if (mesh == null || string.IsNullOrEmpty(path) || path.StartsWith("Library/unity default resources") || path == "Resources/unity_builtin_extra") { prim++; primNames.Add(mf.name); }
        }
        Check("zero visible primitives", prim == 0, $"visible mesh renderers={vis} primitives={prim} {string.Join(",", primNames.Take(10))}");
        int missing = 0;
        foreach (var g in FindObjectsByType<GameObject>(FindObjectsInactive.Include)) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g);
        Check("no missing scripts", missing == 0, "missing=" + missing);
        Check("no runtime errors/exceptions", errors.Count == 0, "errors=" + errors.Count + (errors.Count > 0 ? " first=" + errors[0] : ""));
        Finish();
    }

    // ---------- helpers ----------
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

    IEnumerator CommonEnd()
    {
        var rooms = SNRoomMarker.All.OrderBy(r => r.roomIndex).ToList();
        var exit = FindAnyObjectByType<SNActExit>();
        var visitedA = rooms.Where(r => r.visitors.Contains("Timmy_Archer")).Select(r => r.roomIndex).OrderBy(v => v).ToList();
        var visitedK = rooms.Where(r => r.visitors.Contains("Kaya_Tinkerer")).Select(r => r.roomIndex).OrderBy(v => v).ToList();
        Check("all 8 rooms visited by the archer", visitedA.Count == 8, "rooms=" + string.Join(",", visitedA));
        log.AppendLine("INFO rooms visited by Kaya: " + string.Join(",", visitedK));
        Check("archer reaches the mirror exit", exit && exit.arrived.Contains("Timmy_Archer"), "archer=" + archer.transform.position.ToString("F2"));
        float tw = Time.time;
        while (exit && !exit.arrived.Contains("Kaya_Tinkerer") && Time.time - tw < 30f) { yield return null; }
        Check("companion reaches the mirror exit", exit && exit.arrived.Contains("Kaya_Tinkerer"), "arrived=" + (exit ? string.Join(",", exit.arrived) : "none") + " kaya=" + tink.transform.position.ToString("F2"));
        Check("both children stay on the floor at the end", archer.transform.position.y > -0.6f && archer.transform.position.y < 2.5f && tink.transform.position.y > -0.6f, $"archerY={archer.transform.position.y:F2} kayaY={tink.transform.position.y:F2}");
    }

    IEnumerator ToMirror()
    {
        var mirror = Find("MagicMirror_Portal");
        yield return GoTo(mirror.transform.position + new Vector3(-0.3f, 0, -1.6f), 18f);
    }

    // ---------- Act 1: design-rule checks ----------
    IEnumerator Act1Rules()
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
        yield return CommonEnd();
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

    void Flush() { File.WriteAllText(Report + ".partial", log.ToString()); }
    IEnumerator Watchdog()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(5f);
            Flush();
            if (Time.realtimeSinceStartup - traceStart > 860f) { log.AppendLine("INFO watchdog: test exceeded 860 s, writing partial report"); Finish(); yield break; }
        }
    }
    float traceStart;
    string DollStr()
    {
        var ds = FindObjectsByType<SNGiantDoll>();
        return string.Join(",", ds.Select(d => $"{d.name}{d.transform.position:F1}:{d.mood}:c{d.catches}"));
    }

    void Finish()
    {
        log.AppendLine($"SUMMARY pass={pass} fail={fail}");
        File.WriteAllText(Report, log.ToString());
        EditorApplication.Exit(fail == 0 ? 0 : 3);
    }
}
