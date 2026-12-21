// Recording-only gameplay capture for Spiral Nightmares (GB-4). Runs in Play Mode, never saved into scenes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SpiralNightmares
{
    public static class SNRecordGameplay
    {
        public const string OutDir = "/workspace/spiral-nightmares/Recordings/gb4/frames";
        public const string LogPath = "/workspace/spiral-nightmares/Recordings/gb4/record_log.txt";
        public const string DonePath = "/workspace/spiral-nightmares/Recordings/gb4/DONE";
        static double start;

        public static void Run()
        {
            Directory.CreateDirectory(OutDir);
            foreach (var f in Directory.GetFiles(OutDir)) File.Delete(f);
            if (File.Exists(DonePath)) File.Delete(DonePath);
            File.WriteAllText(LogPath, "record start " + DateTime.Now + "\n");
            start = EditorApplication.timeSinceStartup;
            EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Phase1_Temple.unity");
            EditorApplication.playModeStateChanged += OnState;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void OnState(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                var go = new GameObject("SNRecordingRunner_Temp");
                go.AddComponent<SNRecordingRunner>();
            }
        }

        static void Tick()
        {
            if (File.Exists(DonePath) && !EditorApplication.isPlaying) { EditorApplication.Exit(0); }
            if (EditorApplication.timeSinceStartup - start > 800) { File.AppendAllText(LogPath, "TIMEOUT\n"); EditorApplication.Exit(2); }
        }
    }

    public class SNRecordingRunner : MonoBehaviour
    {
        const int W = 1280, H = 720, FPS = 30;
        StringBuilder log = new StringBuilder();
        SNPlayerMotor am, tm;
        SNInteractor inter;
        GameObject archer, tink;
        int frame;
        RenderTexture rt;
        Texture2D tex;
        Text label;
        string action = "Idle";
        HashSet<string> clips = new HashSet<string>();
        Dictionary<string, int> clipFrames = new Dictionary<string, int>();
        List<GameObject> overlay = new List<GameObject>();

        void L(string s) { log.AppendLine($"[{frame / (float)FPS:F2}s f{frame}] {s}"); File.WriteAllText(SNRecordGameplay.LogPath, log.ToString()); }

        IEnumerator Start()
        {
            Time.captureFramerate = FPS;
            Application.targetFrameRate = -1;
            yield return null; yield return null;
            archer = GameObject.Find("Timmy_Archer");
            tink = GameObject.Find("Kaya_Tinkerer");
            am = archer.GetComponent<SNPlayerMotor>(); tm = tink.GetComponent<SNPlayerMotor>();
            inter = archer.GetComponent<SNInteractor>();
            am.useExternalInput = true;
            var rig = UnityEngine.Object.FindAnyObjectByType<SNCameraRig>(); if (rig) rig.enabled = false;
            var ai = tink.GetComponent<SNCompanionAI>(); if (ai) ai.active = true;
            tm.useExternalInput = true; tm.externalMove = Vector3.zero;
            camFollow = true;
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            LoadRoute();
            BuildColliderOverlay();
            BuildLabel();
            var cols = FindObjectsByType<Collider>(FindObjectsInactive.Exclude);
            L("scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " colliders=" + cols.Length + " types=" + string.Join(",", cols.GroupBy(c => c.GetType().Name).Select(g => g.Key + ":" + g.Count())) + " overlayObjects=" + overlay.Count);
            L("particles=" + FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include).Length + " vfxGraphs=" + FindObjectsByType<UnityEngine.VFX.VisualEffect>(FindObjectsInactive.Include).Length);
            L("archer=" + archer.transform.position.ToString("F2") + " kaya=" + tink.transform.position.ToString("F2") + " bottle=" + Pos("Bottle_Throwable") + " crate=" + Pos("Crate_Pushable") + " lever=" + Pos("Lever") + " cart=" + Pos("Cart_Pushable"));
            L("gfx=" + SystemInfo.graphicsDeviceType);

            yield return Hold(1.2f, "Idle");
            // walk
            yield return MoveDir(Vector3.forward, false, 3.0f, "Walk");
            // run
            yield return MoveDir(Vector3.right, true, 2.6f, "Run");
            Stop(); yield return Hold(0.5f, "Idle");
            // jump
            action = "Jump"; am.jumpPressed = true; yield return null;
            yield return Hold(1.3f, "Jump");
            // crouch walk
            am.crouchInput = true;
            yield return MoveDir(Vector3.left, false, 2.2f, "Crouch walk");
            Stop(); am.crouchInput = false; yield return Hold(0.6f, "Idle");
            // bow
            am.aimHeld = true; yield return Hold(1.2f, "Bow aim");
            am.Trigger("Shoot"); yield return Hold(1.0f, "Bow shoot");
            am.aimHeld = false; yield return Hold(0.4f, "Idle");
            // pickup bottle: go around via waypoints
            var bottle = GameObject.Find("Bottle_Throwable");
            foreach (var wp in waypointsToBottle) yield return MoveToPoint(wp, 0.35f, false, 5f, "Walk to bottle");
            yield return MoveTo(bottle.transform, 0.7f, false, 5f, "Walk to bottle");
            Stop(); Face(bottle.transform.position); yield return Hold(0.3f, "Idle");
            bool picked = inter.PressInteract(); yield return Hold(1.2f, "Pick up");
            L("pickup=" + picked + " action=" + inter.LastAction + " carried=" + (inter.Carried ? inter.Carried.name : "none"));
            yield return MoveDir(Vector3.left, false, 1.8f, "Carry");
            Stop(); yield return Hold(0.4f, "Carry idle");
            am.throwPressed = true; yield return null; yield return null; am.throwPressed = false;
            yield return Hold(1.4f, "Throw");
            L("after throw carrying=" + am.IsCarrying + " action=" + inter.LastAction);
            // push crate
            var crate = GameObject.Find("Crate_Pushable");
            foreach (var wp in waypointsToCrate) yield return MoveToPoint(wp, 0.35f, false, 5f, "Walk to crate");
            yield return MoveToPoint(crate.transform.position + crateApproach, 0.25f, false, 5f, "Walk to crate");
            Stop(); yield return Hold(0.3f, "Idle");
            Vector3 c0 = crate.transform.position;
            Vector3 pushDir = crate.transform.position - archer.transform.position; pushDir.y = 0; pushDir.Normalize();
            am.interactHeld = true;
            float t = 0;
            while (t < 2.2f) { am.externalMove = pushDir; inter.HoldInteract(); action = "Push crate"; yield return Step(); t += 1f / FPS; }
            am.externalMove = Vector3.zero; am.interactHeld = false; inter.ReleasePush();
            L("crate moved " + Vector3.Distance(c0, crate.transform.position).ToString("F2") + "m action=" + inter.LastAction);
            yield return Hold(0.6f, "Idle");
            // lever
            var lever = GameObject.Find("Lever");
            if (lever)
            {
                yield return MoveTo(lever.transform, 0.8f, false, 6f, "Walk to lever");
                Stop(); Face(lever.transform.position); yield return Hold(0.2f, "Idle");
                bool used = inter.PressInteract(); yield return Hold(1.0f, "Use lever");
                L("lever used=" + used + " action=" + inter.LastAction);
            }
            foreach (var wp in endWaypoints) yield return MoveToPoint(wp, 0.35f, true, 4f, "Run");
            Stop(); yield return Hold(1.2f, "Idle");

            L("END frames=" + frame + " duration=" + (frame / (float)FPS).ToString("F2") + "s");
            L("clips seen: " + string.Join(", ", clipFrames.OrderByDescending(k => k.Value).Select(k => k.Key + "=" + k.Value)));
            L("kaya final clip=" + tm.CurrentClipName() + " pos=" + tink.transform.position.ToString("F2"));
            // leave play mode without saving
            File.WriteAllText(SNRecordGameplay.DonePath, "ok");
            EditorApplication.Exit(0);
        }

        public static Vector3[] waypointsToBottle = new Vector3[0];
        public static Vector3[] waypointsToCrate = new Vector3[0];
        public static Vector3 crateApproach = new Vector3(-0.9f, 0, 0);
        public static Vector3[] endWaypoints = new Vector3[0];

        IEnumerator MoveToPoint(Vector3 p, float stopDist, bool run, float maxSecs, string a)
        {
            action = a; am.runInput = run; float t = 0;
            Vector3 prev = archer.transform.position; float stuck = 0;
            while (t < maxSecs)
            {
                Vector3 d = p - archer.transform.position; d.y = 0;
                if (d.magnitude <= stopDist) break;
                am.externalMove = d.normalized;
                yield return Step(); t += 1f / FPS;
                if (Vector3.Distance(prev, archer.transform.position) < 0.005f) stuck += 1f / FPS; else stuck = 0;
                prev = archer.transform.position;
                if (stuck > 1.0f) { L("stuck going to point " + p.ToString("F2") + " at " + archer.transform.position.ToString("F2")); break; }
            }
            Stop();
            L("waypoint " + p.ToString("F2") + " reached? dist=" + Vector3.Distance(Flat(p), Flat(archer.transform.position)).ToString("F2") + " after " + t.ToString("F2") + "s");
        }

        static Vector3 ParseV(string s) { var p = s.Split(','); return new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); }
        static Vector3[] ParseList(string s) { var l = new List<Vector3>(); foreach (var part in s.Split(';')) if (part.Trim().Length > 0) l.Add(ParseV(part.Trim())); return l.ToArray(); }
        void LoadRoute()
        {
            const string rp = "/workspace/spiral-nightmares/Recordings/gb4/route.txt";
            if (!File.Exists(rp)) return;
            foreach (var line in File.ReadAllLines(rp))
            {
                var kv = line.Split('='); if (kv.Length != 2) continue;
                if (kv[0] == "bottle") waypointsToBottle = ParseList(kv[1]);
                if (kv[0] == "crate") waypointsToCrate = ParseList(kv[1]);
                if (kv[0] == "end") endWaypoints = ParseList(kv[1]);
                if (kv[0] == "crateApproach") crateApproach = ParseV(kv[1]);
            }
            L("route bottle=" + waypointsToBottle.Length + " crate=" + waypointsToCrate.Length);
        }

        string Pos(string n) { var g = GameObject.Find(n); return g ? g.transform.position.ToString("F2") : "null"; }

        void Stop() { am.externalMove = Vector3.zero; am.runInput = false; }

        void Face(Vector3 p) { var d = p - archer.transform.position; d.y = 0; if (d.sqrMagnitude > 0.001f) archer.transform.rotation = Quaternion.LookRotation(d); }

        IEnumerator Hold(float secs, string a)
        {
            action = a; float t = 0;
            while (t < secs) { yield return Step(); t += 1f / FPS; }
        }

        IEnumerator MoveDir(Vector3 dir, bool run, float secs, string a)
        {
            action = a; am.runInput = run; float t = 0; dir.y = 0; dir.Normalize();
            while (t < secs) { am.externalMove = dir; yield return Step(); t += 1f / FPS; }
            Stop();
        }

        IEnumerator MoveTo(Transform target, float stopDist, bool run, float maxSecs, string a)
        {
            action = a; am.runInput = run; float t = 0;
            Vector3 prev = archer.transform.position; float stuck = 0;
            while (t < maxSecs)
            {
                Vector3 d = target.position - archer.transform.position; d.y = 0;
                if (d.magnitude <= stopDist) break;
                am.externalMove = d.normalized;
                yield return Step(); t += 1f / FPS;
                if (Vector3.Distance(prev, archer.transform.position) < 0.005f) stuck += 1f / FPS; else stuck = 0;
                prev = archer.transform.position;
                if (stuck > 1.0f) { L("stuck going to " + target.name + " at " + archer.transform.position.ToString("F2")); break; }
            }
            Stop();
            L("arrived near " + target.name + " dist=" + Vector3.Distance(Flat(target.position), Flat(archer.transform.position)).ToString("F2") + " after " + t.ToString("F2") + "s");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        IEnumerator Step()
        {
            yield return null; // let Update/LateUpdate run for this frame
            if (frame % 15 == 0) L("pos timmy=" + archer.transform.position.ToString("F2") + " kaya=" + tink.transform.position.ToString("F2") + " grounded=" + am.IsGrounded + " action=" + action + " clip=" + am.CurrentClipName());
            string clip = am.CurrentClipName();
            if (!clipFrames.ContainsKey(clip)) clipFrames[clip] = 0;
            clipFrames[clip]++;
            Capture(clip);
            frame++;
        }

        bool camFollow;
        void UpdateCamera()
        {
            var cam = Camera.main; if (!cam || !camFollow) return;
            Vector3 focus = archer.transform.position + Vector3.up * 0.55f;
            Vector3 want = focus + new Vector3(1.6f, 1.1f, -3.4f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, want, 0.15f);
            cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position);
        }
        void LateUpdate() { }

        void Capture(string clip)
        {
            var cam = Camera.main;
            if (!cam) return;
            UpdateCamera();
            if (label) label.text = $"Action: {action}\nTimmy clip: {clip}    Kaya clip: {tm.CurrentClipName()}\nCollider overlay: green = box/sphere, cyan = mesh, yellow = character capsule";
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(SNRecordGameplay.OutDir, $"f_{frame:D5}.jpg"), tex.EncodeToJPG(92));
        }

        // ---------- overlay ----------
        Material lineMat;
        Material LineMat()
        {
            if (lineMat) return lineMat;
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            lineMat = new Material(sh);
            return lineMat;
        }

        LineRenderer NewLine(string name, Color c, float width)
        {
            var go = new GameObject("REC_ColliderOverlay_" + name);
            overlay.Add(go);
            var lr = go.AddComponent<LineRenderer>();
            var m = new Material(LineMat());
            m.SetColor("_BaseColor", c);
            lr.material = m;
            lr.startColor = lr.endColor = c;
            lr.startWidth = lr.endWidth = width;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 0;
            return lr;
        }

        void BuildColliderOverlay()
        {
            foreach (var col in FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (!col.enabled) continue;
                if (col is BoxCollider b) DrawBox(b);
                else if (col is SphereCollider s) DrawSphere(s);
                else if (col is CapsuleCollider cp) DrawCapsule(cp.transform, cp.center, cp.radius, cp.height, cp.direction, new Color(0.2f, 1f, 0.3f));
                else if (col is MeshCollider mc && mc.sharedMesh) DrawMeshCol(mc);
            }
            foreach (var cc in FindObjectsByType<CharacterController>(FindObjectsInactive.Exclude))
                DrawCapsule(cc.transform, cc.center, cc.radius, cc.height, 1, new Color(1f, 0.9f, 0.1f));
        }

        static readonly int[,] boxEdges = { {0,1},{1,3},{3,2},{2,0},{4,5},{5,7},{7,6},{6,4},{0,4},{1,5},{2,6},{3,7} };

        void DrawBox(BoxCollider b)
        {
            var pts = new List<Vector3>();
            for (int e = 0; e < 12; e++)
            {
                for (int k = 0; k < 2; k++)
                {
                    int i = boxEdges[e, k];
                    var lp = b.center + new Vector3((i & 1) == 0 ? -b.size.x : b.size.x, (i & 2) == 0 ? -b.size.y : b.size.y, (i & 4) == 0 ? -b.size.z : b.size.z) * 0.5f;
                    pts.Add(b.transform.TransformPoint(lp));
                }
            }
            var lr = NewLine(b.name, new Color(0.2f, 1f, 0.3f), 0.025f);
            SetSegments(lr, pts);
        }

        void SetSegments(LineRenderer lr, List<Vector3> pts)
        {
            // LineRenderer draws a strip; use degenerate segments
            var strip = new List<Vector3>();
            for (int i = 0; i < pts.Count; i += 2)
            {
                if (strip.Count > 0) { strip.Add(strip[strip.Count - 1]); strip.Add(pts[i]); }
                strip.Add(pts[i]); strip.Add(pts[i + 1]);
            }
            lr.positionCount = strip.Count;
            lr.SetPositions(strip.ToArray());
        }

        void DrawSphere(SphereCollider s)
        {
            float r = s.radius * Mathf.Max(s.transform.lossyScale.x, s.transform.lossyScale.y, s.transform.lossyScale.z);
            var c = s.transform.TransformPoint(s.center);
            for (int p = 0; p < 3; p++)
            {
                var lr = NewLine(s.name, new Color(0.2f, 1f, 0.3f), 0.02f);
                lr.loop = true; lr.positionCount = 32;
                for (int i = 0; i < 32; i++)
                {
                    float a = i / 32f * Mathf.PI * 2;
                    Vector3 v = p == 0 ? new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) : p == 1 ? new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) : new Vector3(0, Mathf.Cos(a), Mathf.Sin(a));
                    lr.SetPosition(i, c + v * r);
                }
            }
        }

        void DrawCapsule(Transform t, Vector3 center, float radius, float height, int dir, Color col)
        {
            var go = new GameObject("REC_ColliderOverlay_Capsule_" + t.name);
            overlay.Add(go);
            go.transform.SetParent(t, false);
            var pts = new List<Vector3>();
            float h = Mathf.Max(height * 0.5f - radius, 0);
            Vector3 up = dir == 0 ? Vector3.right : dir == 1 ? Vector3.up : Vector3.forward;
            Vector3 ax = dir == 0 ? Vector3.up : Vector3.right;
            Vector3 az = dir == 2 ? Vector3.up : Vector3.forward;
            // rings
            foreach (float y in new[] { h, -h })
                for (int i = 0; i < 24; i++)
                {
                    float a0 = i / 24f * Mathf.PI * 2, a1 = (i + 1) / 24f * Mathf.PI * 2;
                    pts.Add(center + up * y + (ax * Mathf.Cos(a0) + az * Mathf.Sin(a0)) * radius);
                    pts.Add(center + up * y + (ax * Mathf.Cos(a1) + az * Mathf.Sin(a1)) * radius);
                }
            // vertical lines
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2;
                var o = (ax * Mathf.Cos(a) + az * Mathf.Sin(a)) * radius;
                pts.Add(center + up * h + o); pts.Add(center - up * h + o);
                // caps
                for (int k = 0; k < 8; k++)
                {
                    float b0 = k / 8f * Mathf.PI, b1 = (k + 1) / 8f * Mathf.PI;
                    Vector3 side = ax * Mathf.Cos(a) + az * Mathf.Sin(a);
                    pts.Add(center + up * h + (side * Mathf.Cos(b0) + up * Mathf.Sin(b0)) * radius);
                    pts.Add(center + up * h + (side * Mathf.Cos(b1) + up * Mathf.Sin(b1)) * radius);
                    pts.Add(center - up * h + (side * Mathf.Cos(b0) - up * Mathf.Sin(b0)) * radius);
                    pts.Add(center - up * h + (side * Mathf.Cos(b1) - up * Mathf.Sin(b1)) * radius);
                }
            }
            var lr = go.AddComponent<LineRenderer>();
            var m = new Material(LineMat()); m.SetColor("_BaseColor", col); lr.material = m;
            lr.startColor = lr.endColor = col; lr.startWidth = lr.endWidth = 0.02f;
            lr.useWorldSpace = false; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetSegments(lr, pts);
        }

        void DrawMeshCol(MeshCollider mc)
        {
            var mesh = mc.sharedMesh;
            if (!mesh.isReadable) { L("mesh not readable " + mc.name); return; }
            var v = mesh.vertices; var tri = mesh.triangles;
            var edges = new HashSet<long>();
            var pts = new List<Vector3>();
            for (int i = 0; i < tri.Length; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    int a = tri[i + k], b = tri[i + (k + 1) % 3];
                    long key = ((long)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
                    if (edges.Add(key)) { pts.Add(mc.transform.TransformPoint(v[a])); pts.Add(mc.transform.TransformPoint(v[b])); }
                }
            if (pts.Count > 60000) { L("mesh collider too big " + mc.name + " edges=" + pts.Count / 2); }
            var lr = NewLine(mc.name, new Color(0.05f, 0.6f, 0.75f, 1f), 0.012f);
            SetSegments(lr, pts);
        }

        void BuildLabel()
        {
            var cam = Camera.main;
            var cgo = new GameObject("REC_LabelCanvas");
            overlay.Add(cgo);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 0.05f;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            var bg = new GameObject("bg"); bg.transform.SetParent(cgo.transform, false);
            var img = bg.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0.55f);
            var brt = img.rectTransform; brt.anchorMin = new Vector2(0, 1); brt.anchorMax = new Vector2(0, 1); brt.pivot = new Vector2(0, 1);
            brt.anchoredPosition = new Vector2(12, -12); brt.sizeDelta = new Vector2(760, 92);
            var tgo = new GameObject("label"); tgo.transform.SetParent(bg.transform, false);
            label = tgo.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 22; label.color = Color.white; label.alignment = TextAnchor.UpperLeft;
            var lrt = label.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = new Vector2(10, 4); lrt.offsetMax = new Vector2(-6, -6);
        }
    }
}
