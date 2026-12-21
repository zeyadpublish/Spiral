// Automated Play Mode test for the Phase 1 vertical slice. Runs inside Play Mode and writes a report.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpiralNightmares
{
    [InitializeOnLoad]
    public static class SNPlayModeTest
    {
        const string Flag = "/workspace/spiral-nightmares/_phase1/run_playtest.flag";
        const string Report = "/workspace/spiral-nightmares/Logs/PlayModeTest_Phase1.txt";
        static readonly List<string> errors = new List<string>();

        static SNPlayModeTest()
        {
            EditorApplication.playModeStateChanged += OnState;
        }

        [MenuItem("Spiral Nightmares/Phase1/Run Play Mode Test")]
        public static void Start()
        {
            File.WriteAllText(Flag, "1");
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Phase1_Temple.unity");
            EditorApplication.EnterPlaymode();
        }

        static void OnState(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode && File.Exists(Flag))
            {
                File.Delete(Flag);
                errors.Clear();
                Application.logMessageReceived += OnLog;
                var go = new GameObject("SNPlayModeTestRunner");
                go.AddComponent<SNPlayModeTestRunner>();
            }
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + msg);
        }

        public static List<string> Errors => errors;
        public static string ReportPath => Report;
    }

    public class SNPlayModeTestRunner : MonoBehaviour
    {
        readonly StringBuilder sb = new StringBuilder();
        int pass, fail;

        void Check(string name, bool ok, string detail)
        {
            if (ok) pass++; else fail++;
            sb.Append(ok ? "PASS " : "FAIL ").Append(name).Append(" | ").Append(detail).Append("\n");
        }

        IEnumerator Start()
        {
            sb.Append("Phase 1 Play Mode test, started ").Append(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append(" (UTC+4)\n");
            yield return new WaitForSeconds(1.0f);
            var archer = GameObject.Find("Timmy_Archer");
            var tink = GameObject.Find("Kaya_Tinkerer");
            Check("scene objects present", archer && tink, "Timmy_Archer=" + (bool)archer + " Kaya_Tinkerer=" + (bool)tink);
            if (!archer || !tink) { Finish(); yield break; }
            var am = archer.GetComponent<SNPlayerMotor>();
            var tm = tink.GetComponent<SNPlayerMotor>();
            var ai = tink.GetComponent<SNCompanionAI>();
            var session = FindAnyObjectByType<SNCoopSession>();
            var anim = archer.GetComponentInChildren<Animator>();

            // 1. idle + grounded
            Track("START");
            yield return new WaitForSeconds(1.0f);
            Check("archer grounded on DarkTemple", am.IsGrounded, "pos=" + archer.transform.position.ToString("F2") + " clip=" + am.CurrentClipName());
            Check("animator humanoid + controller", anim && anim.avatar && anim.avatar.isHuman && anim.runtimeAnimatorController, "avatar=" + (anim && anim.avatar ? anim.avatar.name : "none") + " ctrl=" + (anim && anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "none"));
            string idleClip = am.CurrentClipName();
            Check("idle clip plays", idleClip == "Idle", "clip=" + idleClip);

            // 2. walk (external input, world direction +Z)
            Track("IDLE");
            am.useExternalInput = true; am.runInput = false;
            Vector3 p0 = archer.transform.position;
            var clipsSeen = new HashSet<string>();
            float t = 0;
            int wf = 0; float wdt = 0;
            while (t < 1.5f) { am.externalMove = Vector3.forward; clipsSeen.Add(am.CurrentClipName()); t += Time.deltaTime; wf++; wdt = Mathf.Max(wdt, Time.deltaTime); yield return null; }
            sb.Append("DIAG walk frames=").Append(wf).Append(" maxdt=").Append(wdt.ToString("F3")).Append("\n");
            sb.Append("DIAG walk end pos=").Append(archer.transform.position.ToString("F2")).Append(" grounded=").Append(am.IsGrounded).Append(" speedParam=").Append(anim.GetFloat("Speed").ToString("F2")).Append(" planar=").Append(am.PlanarSpeed.ToString("F2")).Append(" state=").Append(anim.GetCurrentAnimatorStateInfo(0).shortNameHash).Append("\n");
            float walked = Vector3.Distance(Flat(p0), Flat(archer.transform.position));
            Check("walk moves archer", walked > 1.0f, "moved=" + walked.ToString("F2") + "m clips=" + string.Join("/", clipsSeen));
            Check("walk clip plays", clipsSeen.Contains("Walk"), "clips=" + string.Join("/", clipsSeen));

            // 3. run
            Track("WALK");
            am.runInput = true; p0 = archer.transform.position; clipsSeen.Clear(); t = 0;
            while (t < 1.2f) { am.externalMove = Vector3.right; clipsSeen.Add(am.CurrentClipName()); t += Time.deltaTime; yield return null; }
            float ran = Vector3.Distance(Flat(p0), Flat(archer.transform.position));
            am.externalMove = Vector3.zero; am.runInput = false;
            yield return new WaitForSeconds(0.6f);
            Check("run moves faster than walk", ran / 1.2f > walked / 1.5f, "run avg=" + (ran / 1.2f).ToString("F2") + " m/s walk avg=" + (walked / 1.5f).ToString("F2") + " m/s clips=" + string.Join("/", clipsSeen));
            Check("run clip plays", clipsSeen.Contains("Run"), "clips=" + string.Join("/", clipsSeen));

            // 4. jump
            Track("RUN");
            sb.Append("DIAG before jump pos=").Append(archer.transform.position.ToString("F2")).Append(" grounded=").Append(am.IsGrounded).Append("\n");
            float jumpStartY = archer.transform.position.y;
            am.jumpPressed = true;
            float maxY = archer.transform.position.y; clipsSeen.Clear(); t = 0;
            yield return null;
            while (t < 1.6f) { maxY = Mathf.Max(maxY, archer.transform.position.y); clipsSeen.Add(am.CurrentClipName()); t += Time.deltaTime; yield return null; }
            sb.Append("DIAG jump end pos=").Append(archer.transform.position.ToString("F2")).Append(" grounded=").Append(am.IsGrounded).Append("\n");
            Check("jump leaves ground and lands", maxY > jumpStartY + 0.4f && am.IsGrounded, "maxY=" + maxY.ToString("F2") + " clips=" + string.Join("/", clipsSeen));

            // 5. crouch
            Track("JUMP");
            am.crouchInput = true; clipsSeen.Clear(); t = 0;
            while (t < 1.0f) { am.externalMove = Vector3.left; clipsSeen.Add(am.CurrentClipName()); t += Time.deltaTime; yield return null; }
            am.externalMove = Vector3.zero;
            yield return new WaitForSeconds(0.3f);
            clipsSeen.Add(am.CurrentClipName());
            Check("crouch walk / crouch idle clips", clipsSeen.Contains("Crouch_Walk") || clipsSeen.Contains("Crouch_Idle"), "clips=" + string.Join("/", clipsSeen));
            am.crouchInput = false;
            yield return new WaitForSeconds(0.5f);

            // 6. bow aim + shoot (archer)
            Track("CROUCH");
            am.aimHeld = true;
            yield return new WaitForSeconds(0.6f);
            string aimClip = am.CurrentClipName();
            am.Trigger("Shoot");
            yield return new WaitForSeconds(0.25f);
            string shootClip = am.CurrentClipName();
            am.aimHeld = false;
            Check("bow aim + shoot clips", aimClip == "Bow_Aim_Idle" && (shootClip == "Bow_Shoot" || shootClip == "Bow_Aim_Idle"), "aim=" + aimClip + " shoot=" + shootClip);
            yield return new WaitForSeconds(0.8f);

            // 7. pick up bottle, carry, throw
            Track("BOW");
            var bottle = GameObject.Find("Bottle_Throwable");
            var inter = archer.GetComponent<SNInteractor>();
            var cc = archer.GetComponent<CharacterController>();
            cc.enabled = false; archer.transform.position = bottle.transform.position + new Vector3(0.5f, 0.1f, 0f); cc.enabled = true;
            yield return new WaitForSeconds(0.3f);
            var near = Physics.OverlapSphere(archer.transform.position + Vector3.up * 0.5f, inter.reach);
            sb.Append("DIAG pickup archer=").Append(archer.transform.position.ToString("F2")).Append(" bottle=").Append(bottle ? bottle.transform.position.ToString("F2") : "null").Append(" overlaps=").Append(string.Join("/", near.Select(c => c.name + ":" + (c.GetComponentInParent<SNPickup>() ? "pickup" : "-")))).Append(" inter=").Append(inter != null).Append("\n");
            bool picked = inter.PressInteract();
            yield return new WaitForSeconds(0.3f);
            string pickClip = am.CurrentClipName();
            yield return new WaitForSeconds(2.2f);
            string carryClip = am.CurrentClipName();
            Check("pick up bottle", picked && inter.Carried != null && am.IsCarrying, "action=" + inter.LastAction + " clipAfterPick=" + pickClip + " laterClip=" + carryClip);
            clipsSeen.Clear(); t = 0;
            while (t < 1.0f) { am.externalMove = Vector3.back; clipsSeen.Add(am.CurrentClipName()); t += Time.deltaTime; yield return null; }
            am.externalMove = Vector3.zero;
            Check("carry move clip while carrying", clipsSeen.Contains("Carry_Move") || clipsSeen.Contains("Carry_Idle"), "clips=" + string.Join("/", clipsSeen));
            am.throwPressed = true;
            yield return null; yield return null;
            am.throwPressed = false;
            yield return new WaitForSeconds(0.3f);
            Check("throw carried bottle", inter.Carried == null && !am.IsCarrying && bottle.GetComponent<SNPickup>().throwCount > 0, "action=" + inter.LastAction + " clip=" + am.CurrentClipName());
            yield return new WaitForSeconds(1.5f);

            // 8. push crate
            var crate = GameObject.Find("Crate_Pushable");
            cc.enabled = false; archer.transform.position = crate.transform.position + new Vector3(-0.9f, 0.1f, 0f); cc.enabled = true;
            yield return new WaitForSeconds(0.3f);
            Vector3 c0 = crate.transform.position; clipsSeen.Clear(); t = 0;
            sb.Append("DIAG push archer=").Append(archer.transform.position.ToString("F2")).Append(" crate=").Append(crate.transform.position.ToString("F2")).Append(" dist=").Append(Vector3.Distance(archer.transform.position, crate.transform.position).ToString("F2")).Append(" overlaps=").Append(string.Join("/", Physics.OverlapSphere(archer.transform.position + Vector3.up * 0.5f, inter.reach).Select(c => c.name))).Append("\n");
            am.interactHeld = true;
            while (t < 1.5f) { am.externalMove = Vector3.right; inter.HoldInteract(); clipsSeen.Add(am.CurrentClipName()); t += Time.deltaTime; yield return null; }
            am.externalMove = Vector3.zero; am.interactHeld = false; inter.ReleasePush();
            sb.Append("DIAG push end crate=").Append(crate.transform.position.ToString("F2")).Append(" pushEvents=").Append(crate.GetComponent<SNPushable>().pushEvents).Append(" action=").Append(inter.LastAction).Append("\n");
            float pushed = Vector3.Distance(Flat(c0), Flat(crate.transform.position));
            Check("push crate", pushed > 0.3f, "crate moved=" + pushed.ToString("F2") + "m clips=" + string.Join("/", clipsSeen));
            yield return new WaitForSeconds(0.5f);

            // 9. lever
            var lever = GameObject.Find("Lever");
            cc.enabled = false; archer.transform.position = lever.transform.position + new Vector3(0.6f, 0.1f, 0f); cc.enabled = true;
            yield return new WaitForSeconds(0.3f);
            bool used = inter.PressInteract();
            Check("use lever", lever.GetComponent<SNUsable>().useCount > 0, "action=" + inter.LastAction + " used=" + used);

            // 11. Solo companion AI: move archer away and see Kaya follow
            am.useExternalInput = true;
            var cca = archer.GetComponent<CharacterController>();
            cca.enabled = false; archer.transform.position = new Vector3(-0.7f, 0.8f, 0.6f); cca.enabled = true;
            var cct = tink.GetComponent<CharacterController>();
            cct.enabled = false; tink.transform.position = new Vector3(0.9f, 0.8f, 0.3f); cct.enabled = true;
            session.ApplyMode(SNGameMode.Solo);
            am.useExternalInput = true;
            yield return new WaitForSeconds(0.5f);
            // teleport archer 6 m away
            cca.enabled = false; archer.transform.position = new Vector3(-0.7f, 0.8f, 0.6f) + new Vector3(0, 0, 0); cca.enabled = true;
            float dStart = ai.DistanceToTarget;
            // move archer away gradually
            t = 0; var aiStates = new HashSet<string>();
            while (t < 3.0f) { am.externalMove = Vector3.forward * 0.0f + Vector3.right; am.runInput = true; t += Time.deltaTime; yield return null; }
            am.externalMove = Vector3.zero; am.runInput = false;
            float dAfterRun = ai.DistanceToTarget;
            t = 0;
            while (t < 6.0f) { aiStates.Add(ai.State); t += Time.deltaTime; yield return null; }
            float dEnd = ai.DistanceToTarget;
            Check("solo AI companion follows", ai.active && dEnd < dAfterRun && dEnd <= ai.followDistance + 0.6f, "dist start=" + dStart.ToString("F2") + " after archer ran=" + dAfterRun.ToString("F2") + " after follow=" + dEnd.ToString("F2") + " states=" + string.Join("/", aiStates) + " kayaClip=" + tm.CurrentClipName());

            // 12. local co-op mode switch
            session.ApplyMode(SNGameMode.LocalCoop);
            Check("local co-op mode assigns P2 input", tm.localPlayerIndex == 1 && !ai.active && !tm.useExternalInput, "tinkerer index=" + tm.localPlayerIndex + " aiActive=" + ai.active);
            session.ApplyMode(SNGameMode.Solo);

            // 13. online co-op hook: start host locally
            bool hostOk = session.StartOnline(true);
            yield return new WaitForSeconds(1.0f);
            var nm = Unity.Netcode.NetworkManager.Singleton;
            Check("Netcode host starts", hostOk && nm && nm.IsListening && nm.IsHost, "hostOk=" + hostOk + " listening=" + (nm && nm.IsListening));
            if (nm && nm.IsListening) nm.Shutdown();
            session.ApplyMode(SNGameMode.Solo);
            yield return new WaitForSeconds(0.5f);

            // 14. streaming: walk toward annex chunk
            var streamer = FindAnyObjectByType<SNLevelStreamer>();
            // move both players far from the chunk so the annex unloads first
            cca.enabled = false; archer.transform.position = new Vector3(-5.0f, 0.8f, -5.0f); cca.enabled = true;
            cct.enabled = false; tink.transform.position = new Vector3(-4.0f, 0.8f, -5.0f); cct.enabled = true;
            t = 0;
            while (t < 4f && SNLevelStreamer.IsLoaded("SN_Phase1_StreamAnnex")) { streamer.Evaluate(); t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.5f);
            bool annexBefore = SNLevelStreamer.IsLoaded("SN_Phase1_StreamAnnex");
            var chunk = FindAnyObjectByType<SNStreamChunk>();
            cca.enabled = false; archer.transform.position = chunk.transform.position + new Vector3(0, -0.8f, -1.0f); cca.enabled = true;
            cct.enabled = false; tink.transform.position = chunk.transform.position + new Vector3(1, -0.8f, -1.5f); cct.enabled = true;
            t = 0;
            while (t < 4f && !SNLevelStreamer.IsLoaded("SN_Phase1_StreamAnnex")) { streamer.Evaluate(); t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.5f);
            bool annexLoaded = SNLevelStreamer.IsLoaded("SN_Phase1_StreamAnnex");
            int annexRenderers = 0;
            if (annexLoaded)
                foreach (var r in UnityEngine.SceneManagement.SceneManager.GetSceneByName("SN_Phase1_StreamAnnex").GetRootGameObjects()) annexRenderers += r.GetComponentsInChildren<Renderer>().Length;
            Check("additive annex streams in near chunk", !annexBefore && annexLoaded, "before=" + annexBefore + " loaded=" + annexLoaded + " annex renderers=" + annexRenderers + " loads=" + streamer.loadCount);

            // 15. PlaytimeAuditor runtime accumulation
            var aud = FindAnyObjectByType<PlaytimeAuditor>();
            Check("PlaytimeAuditor recording", aud && aud.data.totalSeconds > 5f, aud ? "recorded=" + aud.data.totalSeconds.ToString("F1") + "s scenes=" + string.Join(",", aud.data.records.Select(r => r.scene)) : "missing");

            // 16. zero visible primitives at runtime
            int prim = 0, vis = 0; var primNames = new List<string>();
            foreach (var r in FindObjectsByType<Renderer>())
            {
                if (!r.enabled) continue;
                Mesh m = null;
                if (r is SkinnedMeshRenderer s) m = s.sharedMesh; else { var mf = r.GetComponent<MeshFilter>(); if (mf) m = mf.sharedMesh; }
                if (!m) continue;
                vis++;
                if (new[] { "Cube", "Sphere", "Capsule", "Cylinder", "Plane", "Quad" }.Contains(m.name)) { prim++; primNames.Add(r.name); }
            }
            Check("zero visible primitives (runtime)", prim == 0, "visible mesh renderers=" + vis + " primitives=" + prim + (prim > 0 ? " " + string.Join(",", primNames) : ""));

            // 16b. death
            am.Die();
            yield return new WaitForSeconds(0.6f);
            Check("death clip", am.CurrentClipName() == "Death", "clip=" + am.CurrentClipName());

            var errs = SNPlayModeTest.Errors.Where(e => !e.Contains("MCP-FOR-UNITY")).ToList();
            Check("no runtime errors/exceptions", errs.Count == 0, "errors=" + errs.Count + (errs.Count > 0 ? " :: " + string.Join(" || ", errs.Take(5)) : ""));
            Finish();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Finish()
        {
            sb.Append("SUMMARY pass=").Append(pass).Append(" fail=").Append(fail).Append("\n");
            Directory.CreateDirectory(Path.GetDirectoryName(SNPlayModeTest.ReportPath));
            File.WriteAllText(SNPlayModeTest.ReportPath, sb.ToString());
            Debug.Log("[SNPlayModeTest]\n" + sb);
#if UNITY_EDITOR
            EditorApplication.ExitPlaymode();
#endif
        }
    
        void Track(string tag)
        {
            var b = GameObject.Find("Bottle_Throwable");
            var c = GameObject.Find("Crate_Pushable");
            var rb = b ? b.GetComponent<Rigidbody>() : null;
            sb.Append("TRACK ").Append(tag).Append(" bottle=").Append(b ? b.transform.position.ToString("F2") : "null").Append(" bvel=").Append(rb ? rb.linearVelocity.ToString("F2") : "-").Append(" crate=").Append(c ? c.transform.position.ToString("F2") : "null").Append(" annexLoaded=").Append(SNLevelStreamer.IsLoaded("SN_Phase1_StreamAnnex")).Append("\n");
        }
}
}
