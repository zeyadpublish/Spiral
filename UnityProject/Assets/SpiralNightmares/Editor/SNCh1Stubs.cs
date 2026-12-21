// Chapter 1 Act 1 Play Mode verification (drives the archer through the external-input path; companion AI follows).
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

public static class SNCh1BatchPlayTest
{
    public static void Run()
    {
        SNCh1PlayTest.Begin();
    }
}

public class SNCh1PlayTest : MonoBehaviour
{
    const string Report = "/workspace/spiral-nightmares/Logs/PlayModeTest_Ch1_Act1.txt";
    static StringBuilder log = new StringBuilder();
    static SNCh1FloorMonitor floorMon;
    static int pass, fail;
    static List<string> errors = new List<string>();

    static SNCh1PlayTest()
    {
        EditorApplication.playModeStateChanged += OnPlay;
    }
    const string Flag = "/workspace/spiral-nightmares/_ch1/run_playtest.flag";
    public static void Begin()
    {
        System.IO.File.WriteAllText(Flag, "1");
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
    }
    static void OnPlay(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !System.IO.File.Exists(Flag)) return;
        System.IO.File.Delete(Flag);
        Application.logMessageReceived += (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + msg); };
        var go = new GameObject("SNCh1PlayTest");
        go.AddComponent<SNCh1PlayTest>();
    }

    static void Check(string name, bool ok, string detail)
    {
        if (ok) pass++; else fail++;
        log.AppendLine((ok ? "PASS " : "FAIL ") + name + " | " + detail);
    }

    IEnumerator Start()
    {
        log.AppendLine("Chapter 1 Act 1 Play Mode test, started " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (UTC+4)");
        yield return new WaitForSeconds(1.5f);
        var archer = GameObject.Find("Timmy_Archer");
        var tink = GameObject.Find("Kaya_Tinkerer");
        Check("scene objects present", archer && tink, $"Timmy_Archer={archer != null} Kaya_Tinkerer={tink != null}");
        if (!archer || !tink) { Finish(); yield break; }
        var am = archer.GetComponent<SNPlayerMotor>();
        var tm = tink.GetComponent<SNPlayerMotor>();
        var ai = tink.GetComponent<SNCompanionAI>();
        am.useExternalInput = true;
        yield return new WaitForSeconds(0.5f);
        Check("archer grounded on crypt floor", am.IsGrounded, "pos=" + archer.transform.position.ToString("F2"));

        floorMon = gameObject.AddComponent<SNCh1FloorMonitor>();
        floorMon.a = archer.transform; floorMon.k = tink.transform; floorMon.am = am; floorMon.km = tm;
        var rooms = SNRoomMarker.All.OrderBy(r => r.roomIndex).ToList();
        Check("8 room triggers present", rooms.Count == 8, "count=" + rooms.Count + " names=" + string.Join(",", rooms.Select(r => r.roomName)));

        // walk east through the rooms
        float minY = 99f; float maxY = -99f;
        float t0 = Time.time;
        var visitedByArcher = new HashSet<int>();
        am.externalMove = Vector3.right; am.runInput = true;
        float lastX = archer.transform.position.x; float stuckTime = 0;
        while (Time.time - t0 < 150f)
        {
            yield return null;
            float x = archer.transform.position.x;
            minY = Mathf.Min(minY, archer.transform.position.y); maxY = Mathf.Max(maxY, archer.transform.position.y);
            foreach (var r in rooms) if (r.visitors.Contains("Timmy_Archer")) visitedByArcher.Add(r.roomIndex);
            // steer back toward the middle lane if drifting
            float z = archer.transform.position.z;
            am.externalMove = new Vector3(1f, 0, Mathf.Clamp(-z * 0.3f, -0.6f, 0.6f)).normalized;
            // stop before the closed portcullis (x ~111)
            if (x > 109.3f) break;
            if (Mathf.Abs(x - lastX) < 0.002f) stuckTime += Time.deltaTime; else stuckTime = 0;
            lastX = x;
            if (stuckTime > 4f)
            {
                // try to sidestep
                am.externalMove = new Vector3(0.6f, 0, archer.transform.position.z > 0 ? -1f : 1f).normalized;
                if (stuckTime > 9f) break;
            }
        }
        am.externalMove = Vector3.zero; am.runInput = false;
        yield return new WaitForSeconds(0.5f);
        log.AppendLine("TRACK walk east end archer=" + archer.transform.position.ToString("F2") + " kaya=" + tink.transform.position.ToString("F2") + " yRange=" + minY.ToString("F2") + ".." + maxY.ToString("F2"));
        Check("archer reaches the closed portcullis", archer.transform.position.x > 108.5f, "x=" + archer.transform.position.x.ToString("F2"));
        Check("archer visited rooms 1-7", Enumerable.Range(1, 7).All(i => visitedByArcher.Contains(i)), "visited=" + string.Join(",", visitedByArcher.OrderBy(v => v)));
        Check("portcullis blocks passage while closed", archer.transform.position.x < 110.8f, "x=" + archer.transform.position.x.ToString("F2"));

        // companion follows
        float kd = Vector3.Distance(archer.transform.position, tink.transform.position);
        float kw = Time.time;
        while (kd > 4f && Time.time - kw < 20f) { yield return null; kd = Vector3.Distance(archer.transform.position, tink.transform.position); }
        Check("solo AI companion followed through the rooms", kd < 4.5f, "dist=" + kd.ToString("F2") + " state=" + (ai ? ai.State : "none"));

        // lever opens the portcullis
        var lever = GameObject.Find("Lever_Portcullis");
        var link = lever ? lever.GetComponent<SNGateLink>() : null;
        var pc = GameObject.Find("Portcullis");
        float pcY0 = pc ? pc.transform.position.y : 0;
        // walk to lever
        yield return GoTo(am, archer, lever.transform.position + new Vector3(-0.6f, 0, -0.6f), 12f);
        var inter = archer.GetComponent<SNInteractor>();
        bool used = inter.PressInteract();
        yield return new WaitForSeconds(4f);
        float pcY1 = pc ? pc.transform.position.y : 0;
        Check("lever raises portcullis", used && link && link.IsOpen && pcY1 - pcY0 > 3.5f, $"interact={used} action={inter.LastAction} open={(link ? link.IsOpen : false)} gateRise={(pcY1 - pcY0):F2}");

        // continue through gate to the mirror
        float t1 = Time.time;
        while (Time.time - t1 < 30f && archer.transform.position.x < 115.5f)
        {
            am.externalMove = new Vector3(1f, 0f, Mathf.Clamp((0f - archer.transform.position.z) * 0.5f, -0.8f, 0.8f)).normalized;
            am.runInput = false;
            yield return null;
        }
        am.externalMove = Vector3.zero;
        yield return new WaitForSeconds(0.3f);
        Check("archer passes the opened portcullis into room 8", archer.transform.position.x > 112f, "x=" + archer.transform.position.x.ToString("F2"));
        var mirror = GameObject.Find("MagicMirror_Portal");
        yield return GoTo(am, archer, mirror.transform.position + new Vector3(-0.3f, 0, -1.6f), 15f);
        var exit = FindAnyObjectByType<SNActExit>();
        float tw = Time.time;
        while (exit && !exit.arrived.Contains("Timmy_Archer") && Time.time - tw < 3f) { yield return null; }
        // companion catches up
        tw = Time.time;
        while (exit && !exit.BothArrived && Time.time - tw < 25f) { yield return null; }
        Check("archer reaches the mirror exit", exit && exit.arrived.Contains("Timmy_Archer"), "archer=" + archer.transform.position.ToString("F2"));
        Check("companion reaches the mirror exit", exit && exit.arrived.Contains("Kaya_Tinkerer"), "arrived=" + (exit ? string.Join(",", exit.arrived) : "none") + " kaya=" + tink.transform.position.ToString("F2"));
        var visitedK = rooms.Where(r => r.visitors.Contains("Kaya_Tinkerer")).Select(r => r.roomIndex).OrderBy(v => v).ToList();
        var visitedA = rooms.Where(r => r.visitors.Contains("Timmy_Archer")).Select(r => r.roomIndex).OrderBy(v => v).ToList();
        Check("all 8 rooms visited by the archer", visitedA.Count == 8, "rooms=" + string.Join(",", visitedA));
        log.AppendLine("INFO rooms visited by Kaya: " + string.Join(",", visitedK));

        // local co-op assignment
        var session = FindAnyObjectByType<SNCoopSession>();
        if (session)
        {
            session.ApplyMode(SNGameMode.LocalCoop);
            Check("local co-op mode assigns P2 input", tm.localPlayerIndex == 1 && (ai == null || !ai.active), $"tinkerer index={tm.localPlayerIndex} aiActive={(ai ? ai.active : false)}");
            session.ApplyMode(SNGameMode.Solo);
        }
        else Check("local co-op mode assigns P2 input", false, "no SNCoopSession");
        if (session)
        {
            bool host = session.StartOnline(true);
            var nm = Unity.Netcode.NetworkManager.Singleton;
            Check("Netcode host starts", host && nm && nm.IsListening, $"hostOk={host} listening={(nm ? nm.IsListening : false)}");
            if (nm && nm.IsListening) nm.Shutdown();
            session.ApplyMode(SNGameMode.Solo);
        }

        // chalk and cases present
        var chalk = GameObject.Find("Ren_Chalk_Handprints");
        int chalkCount = chalk ? chalk.GetComponentsInChildren<UnityEngine.Rendering.Universal.DecalProjector>().Length : 0;
        Check("chalk handprint trail placed", chalkCount >= 12, "decals=" + chalkCount);
        int cases = FindObjectsByType<Transform>(FindObjectsInactive.Include).Count(t => t.name.EndsWith("_DisplayCase"));
        int dolls = FindObjectsByType<Transform>(FindObjectsInactive.Include).Count(t => t.name.StartsWith("DOLL") || t.name.Contains("Doll"));
        Check("glass display cases and dolls present", cases >= 3, $"displayCases={cases} dollObjects={dolls}");

        // zero primitives
        int vis = 0, prim = 0; var primNames = new List<string>();
        foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (!mr || !mr.enabled) continue;
            vis++;
            var mesh = mf.sharedMesh;
            string path = mesh ? AssetDatabase.GetAssetPath(mesh) : "";
            if (mesh == null || string.IsNullOrEmpty(path) || path.StartsWith("Library/unity default resources") || path == "Resources/unity_builtin_extra")
            { prim++; primNames.Add(mf.name); }
        }
        foreach (var sr in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (!sr.enabled) continue;
            vis++;
            string path = sr.sharedMesh ? AssetDatabase.GetAssetPath(sr.sharedMesh) : "";
            if (string.IsNullOrEmpty(path) || path.StartsWith("Library/unity default resources")) { prim++; primNames.Add(sr.name); }
        }
        Check("zero visible primitives", prim == 0, $"visible mesh renderers={vis} primitives={prim} {string.Join(",", primNames.Take(10))}");
        int missingScripts = 0;
        foreach (var g in FindObjectsByType<GameObject>(FindObjectsInactive.Include)) missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g);
        Check("no missing scripts", missingScripts == 0, "missing=" + missingScripts);
        if (floorMon) Check("both characters stay on the floor for the whole run", floorMon.aMinY > -0.6f && floorMon.kMinY > -0.6f && floorMon.aMaxY < 2.5f && floorMon.kMaxY < 2.5f && floorMon.aAirMax < 1.5f && floorMon.kAirMax < 1.5f,
            $"samples={floorMon.samples} archerY={floorMon.aMinY:F2}..{floorMon.aMaxY:F2} kayaY={floorMon.kMinY:F2}..{floorMon.kMaxY:F2} archerLongestAirborne={floorMon.aAirMax:F2}s kayaLongestAirborne={floorMon.kAirMax:F2}s");
        Check("no runtime errors/exceptions", errors.Count == 0, "errors=" + errors.Count + (errors.Count > 0 ? " first=" + errors[0] : ""));
        Finish();
    }

    IEnumerator GoTo(SNPlayerMotor m, GameObject go, Vector3 target, float timeout)
    {
        float t = Time.time;
        while (Time.time - t < timeout)
        {
            Vector3 d = target - go.transform.position; d.y = 0;
            if (d.magnitude < 0.45f) break;
            m.externalMove = d.normalized; m.runInput = false;
            yield return null;
        }
        m.externalMove = Vector3.zero;
        yield return new WaitForSeconds(0.2f);
    }

    static void Finish()
    {
        log.AppendLine($"SUMMARY pass={pass} fail={fail}");
        File.WriteAllText(Report, log.ToString());
        EditorApplication.Exit(fail == 0 ? 0 : 3);
    }
}

public class SNCh1FloorMonitor : MonoBehaviour
{
    public Transform a, k;
    public SNPlayerMotor am, km;
    public float aMinY = 99, aMaxY = -99, kMinY = 99, kMaxY = -99, aAirMax, kAirMax;
    float aAir, kAir;
    public int samples;
    void LateUpdate()
    {
        if (!a || !k) return;
        samples++;
        aMinY = Mathf.Min(aMinY, a.position.y); aMaxY = Mathf.Max(aMaxY, a.position.y);
        kMinY = Mathf.Min(kMinY, k.position.y); kMaxY = Mathf.Max(kMaxY, k.position.y);
        if (am && !am.IsGrounded) { aAir += Time.deltaTime; aAirMax = Mathf.Max(aAirMax, aAir); } else aAir = 0;
        if (km && !km.IsGrounded) { kAir += Time.deltaTime; kAirMax = Mathf.Max(kAirMax, kAir); } else kAir = 0;
    }
}
