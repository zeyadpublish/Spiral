// Spiral Nightmares - Little Nightmares style act exit at the mirror.
// GB-15: the glass is a real (hazy) mirror: a reflection camera renders the room and the children into it, blurred.
// The children take each other's hands, walk together into the mirror with the Mixamo walk, shrink into the haze, and the shot fades out.
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpiralNightmares
{
    public class SNMirrorTransition : MonoBehaviour
    {
        public SNActExit exit;
        public Transform mirror;
        public float glowTime = 1.0f;
        public float drawTime = 4.2f;
        public float fadeTime = 1.2f;
        public bool Finished { get; private set; }
        public bool Started => started;
        public float FadeAmount => fade;
        bool started;
        float fade;
        static Texture2D white;

        readonly List<Material> glassMats = new List<Material>();
        Light glow;
        Vector3 glassCenter;
        Vector3 glassNormal = Vector3.back;

        void Update()
        {
            if (!started && exit != null && exit.BothArrived) { started = true; StartCoroutine(Play()); }
        }

        Renderer glassRenderer;
        Vector2 glassTiling = Vector2.one;

        // reflection
        Camera reflCam;
        RenderTexture reflRT, blurA, blurB;
        Material blurMat;
        Transform reflQuad;
        Texture2D nextWorld;

        void FindGlass()
        {
            if (!mirror) { var m = GameObject.Find("MagicMirror_Portal"); if (m) mirror = m.transform; }
            if (!mirror) return;
            var rs = mirror.GetComponentsInChildren<Renderer>();
            Renderer best = null; float bestArea = -1f;
            foreach (var r in rs)
            {
                bool isGlass = false;
                foreach (var sm in r.sharedMaterials) if (sm && sm.name.StartsWith("Mirror")) isGlass = true;
                if (!isGlass) continue;
                var s = r.bounds.size;
                float area = Mathf.Max(s.x, s.z) * s.y;
                if (area > bestArea) { bestArea = area; best = r; }
            }
            if (!best)
            {
                foreach (var r in rs)
                {
                    var s = r.bounds.size;
                    float thin = Mathf.Min(s.x, s.z);
                    float area = Mathf.Max(s.x, s.z) * s.y / Mathf.Max(0.01f, thin);
                    if (area > bestArea) { bestArea = area; best = r; }
                }
            }
            glassRenderer = best;
            var ml = GameObject.Find("MirrorLight");
            if (ml) { var l = ml.GetComponent<Light>(); if (l) l.intensity = Mathf.Min(l.intensity, 0.12f); }
            Bounds all = rs[0].bounds; foreach (var r in rs) all.Encapsulate(r.bounds);
            glassCenter = best ? best.bounds.center : all.center;
            glassNormal = Vector3.back;
            if (best)
                foreach (var m in best.materials)
                {
                    m.EnableKeyword("_EMISSION");
                    glassMats.Add(m);
                }
            var lg = new GameObject("MirrorGlowLight");
            lg.transform.position = glassCenter + glassNormal * 1.2f;
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = new Color(0.6f, 0.85f, 1f); glow.range = 7f; glow.intensity = 0f;
            SetupReflection();
        }

        // GB-15: hazy mirror. The glass gets an unlit quad showing a blurred planar reflection of the room in front of it.
        void SetupReflection()
        {
            if (!glassRenderer) return;
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (!unlit) { Debug.Log("GB15 mirror: URP Unlit shader missing"); return; }
            reflRT = new RenderTexture(768, 768, 16) { name = "MirrorReflection" };
            blurA = new RenderTexture(384, 512, 0) { name = "MirrorBlurA" };
            blurB = new RenderTexture(384, 512, 0) { name = "MirrorBlurB" };
            blurA.filterMode = blurB.filterMode = FilterMode.Bilinear;
            var cg = new GameObject("MirrorReflectionCamera");
            reflCam = cg.AddComponent<Camera>();
            var main = Camera.main;
            if (main) reflCam.CopyFrom(main);
            reflCam.enabled = false;
            reflCam.targetTexture = reflRT;   // GB-15d: set AFTER CopyFrom, which copies the main camera's (null) target and left the reflection rendering to the screen
            var bs = Shader.Find("Hidden/SNMirrorBlur");
            if (bs) blurMat = new Material(bs);

            // quad just in front of the glass, facing the room
            var b = glassRenderer.bounds;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "MirrorReflectionQuad";
            float w = Mathf.Max(b.size.x, b.size.z) * 0.98f;
            float frontZ = b.min.z;
            if (mirror) foreach (var mr in mirror.GetComponentsInChildren<Renderer>()) { frontZ = Mathf.Min(frontZ, mr.bounds.min.z); Debug.Log($"GB15F mirror renderer {mr.name} bounds c={mr.bounds.center:F3} s={mr.bounds.size:F3} mats={string.Join("|", mr.sharedMaterials.Select(mm => mm ? mm.name + ":" + mm.shader.name + ":q" + mm.renderQueue : "null"))}"); }
            q.transform.position = new Vector3(b.center.x, b.center.y, frontZ - 0.05f);   // GB-15f: in front of the frame too
            q.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            q.transform.localScale = new Vector3(w, b.size.y * 0.98f, 1f);
            var qm = new Material(unlit);
            qm.SetTexture("_BaseMap", blurA);
            qm.SetColor("_BaseColor", new Color(1.9f, 1.95f, 1.9f, 1f));   // GB-15o: lift the next-world image   // GB-15d: lift the dim reflected room so the haze reads
            if (qm.HasProperty("_Cull")) qm.SetFloat("_Cull", 0f);   // GB-15: quad faces the room whichever way the primitive faces
            qm.doubleSidedGI = true;
            q.GetComponent<Renderer>().sharedMaterial = qm;
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            reflQuad = q.transform;
            foreach (var m in glassMats) { if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black); }
            Debug.Log($"GB15 mirror reflection set up glass bounds c={b.center:F2} s={b.size:F2} blurShader={(bs != null)}");
        }

        void LateUpdate()
        {
            if (!reflCam || !glassRenderer) return;
            var main = Camera.main;
            if (!main) return;
            // planar reflection: mirror the main camera across the glass plane (z = glassCenter.z)
            float zp = glassRenderer.bounds.min.z;
            Vector3 p = main.transform.position;
            reflCam.transform.position = new Vector3(p.x, p.y, 2f * zp - p.z);
            Vector3 f = main.transform.forward; f.z = -f.z;
            Vector3 u = main.transform.up; u.z = -u.z;
            reflCam.transform.rotation = Quaternion.LookRotation(f, u);
            reflCam.fieldOfView = main.fieldOfView;
            reflCam.nearClipPlane = 0.05f;
            reflCam.farClipPlane = main.farClipPlane;
            // oblique near plane so nothing behind the glass is drawn
            Vector4 clipPlane = CameraSpacePlane(reflCam, new Vector3(0, 0, zp - 0.01f), Vector3.back);
            reflCam.projectionMatrix = reflCam.CalculateObliqueMatrix(clipPlane);
            var qr = reflQuad ? reflQuad.GetComponent<Renderer>() : null;
            if (qr) qr.enabled = false;
            // GB-15e: the reflection camera sits behind the mirror, so the mirror's own back faces it and filled the
            // reflection with the pale glass. Hide the whole mirror while the reflection is rendered.
            var hidden = new List<Renderer>();
            if (mirror) foreach (var mr in mirror.GetComponentsInChildren<Renderer>()) if (mr.enabled) { mr.enabled = false; hidden.Add(mr); }
            bool oldCull = GL.invertCulling;
            GL.invertCulling = true;
            reflCam.Render();
            GL.invertCulling = oldCull;
            foreach (var mr in hidden) if (mr) mr.enabled = true;
            if (qr) qr.enabled = true;
            // GB-15o: the glass shows the next world (Act 2), softly blurred, not a reflection of this room.
            if (!nextWorld)
            {
                // GB-all: each act's mirror shows the world of the next act.
                string sn = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                string nw = sn.Contains("Act2") ? "SN_NextWorld_Act3" : (sn.Contains("Act3") || sn.Contains("Act4")) ? "SN_NextWorld_Act4" : "SN_NextWorld_Act2";
                nextWorld = Resources.Load<Texture2D>(nw);
                if (!nextWorld) nextWorld = Resources.Load<Texture2D>("SN_NextWorld_Act2");
            }
            RenderTexture src = nextWorld ? null : reflRT;
            if (nextWorld)
            {
                // cover-fit the portrait image onto the square target
                Graphics.Blit(nextWorld, reflRT);
            }
            if (blurMat)
            {
                blurMat.SetVector("_Dir", new Vector4(0.9f, 0, 0, 0));
                Graphics.Blit(reflRT, blurA, blurMat);
                blurMat.SetVector("_Dir", new Vector4(0, 0.9f, 0, 0));
                Graphics.Blit(blurA, blurB, blurMat);
                Graphics.Blit(blurB, blurA);
            }
            else
            {
                Graphics.Blit(reflRT, blurB);
                Graphics.Blit(blurB, blurA);
            }
            DumpReflection();
        }

        int dumpCount;
        void DumpReflection()
        {
            if (dumpCount >= 3 || Time.frameCount % 20 != 0 || !blurA) return;
            dumpCount++;
            var prev = RenderTexture.active;
            RenderTexture.active = blurA;
            var tex = new Texture2D(blurA.width, blurA.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, blurA.width, blurA.height), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes($"/workspace/spiral-nightmares/_gb15/refl_{dumpCount}.png", tex.EncodeToPNG());
            var prev2 = RenderTexture.active; RenderTexture.active = reflRT;
            var t2 = new Texture2D(reflRT.width, reflRT.height, TextureFormat.RGB24, false);
            t2.ReadPixels(new Rect(0, 0, reflRT.width, reflRT.height), 0, 0); t2.Apply(); RenderTexture.active = prev2;
            System.IO.File.WriteAllBytes($"/workspace/spiral-nightmares/_gb15/reflraw_{dumpCount}.png", t2.EncodeToPNG());
            var qr = reflQuad ? reflQuad.GetComponent<Renderer>() : null;
            Debug.Log($"GB15D dump {dumpCount} quad={(qr != null)} quadEn={(qr && qr.enabled)} quadPos={(reflQuad ? reflQuad.position.ToString("F2") : "-")} quadScale={(reflQuad ? reflQuad.localScale.ToString("F2") : "-")} reflTarget={(reflCam.targetTexture ? reflCam.targetTexture.name : "null")} reflPos={reflCam.transform.position:F2} mainPos={Camera.main.transform.position:F2}");
        }

        static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal)
        {
            Matrix4x4 m = cam.worldToCameraMatrix;
            Vector3 cpos = m.MultiplyPoint(pos);
            Vector3 cnormal = m.MultiplyVector(normal).normalized;
            return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
        }

        static void SetSpeed(Transform kid, float speed)
        {
            var a = kid.GetComponentInChildren<Animator>();
            if (a) a.SetFloat("Speed", speed);
        }

        IEnumerator Play()
        {
            FindGlass();
            var motors = FindObjectsByType<SNPlayerMotor>();
            var kids = new List<Transform>();
            foreach (var m in motors)
            {
                m.inputEnabled = false; m.externalMove = Vector3.zero;
                m.enabled = false;
                var ai = m.GetComponent<SNCompanionAI>(); if (ai) ai.active = false;
                var cc = m.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                kids.Add(m.transform);
            }
            // left child first (smaller x)
            kids.Sort((p, q2) => p.position.x.CompareTo(q2.position.x));
            var rends = new List<Renderer[]>();
            foreach (var k in kids) rends.Add(k.GetComponentsInChildren<Renderer>());

            // 1) the mirror wakes
            float t = 0f;
            while (t < glowTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / glowTime);
                SetGlow(k * (0.3f + 0.15f * Mathf.Sin(t * 9f)), k, t);
                yield return null;
            }

            float glassZ = glassRenderer ? glassRenderer.bounds.min.z : glassCenter.z;
            float side = -1f;   // room side is -z

            // 2) GB-15: the children step together and take each other's hands
            var hh = new List<SNMirrorHoldHands>();
            for (int i = 0; i < kids.Count; i++)
            {
                var a = kids[i].GetComponentInChildren<Animator>();
                SNMirrorHoldHands h = null;
                if (a) { h = a.GetComponent<SNMirrorHoldHands>(); if (!h) h = a.gameObject.AddComponent<SNMirrorHoldHands>(); }
                if (h && kids.Count == 2) { h.partner = kids[1 - i]; h.isLeftOfPartner = i == 0; h.weight = 0f; }
                hh.Add(h);
            }
            var s0 = new List<Vector3>(); var r0 = new List<Quaternion>();
            foreach (var k in kids) { s0.Add(k.position); r0.Add(k.rotation); }
            float meetX = 0f; foreach (var k in kids) meetX += k.position.x; meetX /= Mathf.Max(1, kids.Count);
            float meetZ = glassZ + side * 1.35f;
            float gather = 0.8f;
            t = 0f;
            while (t < gather)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / gather));
                for (int i = 0; i < kids.Count; i++)
                {
                    float tx = meetX + (kids.Count == 2 ? (i == 0 ? -0.33f : 0.33f) : 0f);   // GB-15o: stand apart so both and the joined hands read
                    Vector3 goal = new Vector3(tx, s0[i].y, meetZ);
                    kids[i].position = Vector3.Lerp(s0[i], goal, k);
                    kids[i].rotation = Quaternion.Slerp(r0[i], Quaternion.LookRotation(Vector3.forward), Mathf.Clamp01(t / 0.5f));
                    SetSpeed(kids[i], 0.35f * (1f - k) + 0.05f);
                    if (hh[i]) hh[i].weight = Mathf.Clamp01((t - 0.6f) / 0.6f);
                }
                SetGlow(0.35f + 0.2f * Mathf.Sin(t * 7f), 1f, t);
                yield return null;
            }

            // 3) holding hands, they walk into the mirror together and shrink into the hazy reflection
            var w0 = new List<Vector3>(); var sc0 = new List<Vector3>();
            foreach (var k in kids) { w0.Add(k.position); sc0.Add(k.localScale); }
            float walk = 3.2f;
            t = 0f;
            while (t < walk)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / walk);
                for (int i = 0; i < kids.Count; i++)
                {
                    Vector3 goal = new Vector3(w0[i].x, w0[i].y, glassZ - 0.22f);   // GB-15: stop just in front of the glass and shrink there
                    // GB-15g: children scale about their feet, so shrinking dropped them to the floor at the bottom edge of the glass.
                    // Lift them as they shrink so they stay in front of the middle of the hazy glass and read as being drawn in.
                    float shrink = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.72f) / 0.26f));   // GB-15o: stay full size while walking in holding hands
                    kids[i].localScale = sc0[i] * Mathf.Lerp(1f, 0.08f, shrink);
                    float hgt = 1.5f * sc0[i].y;
                    goal.y += (1f - Mathf.Lerp(1f, 0.08f, shrink)) * hgt * 0.55f + 0.25f * shrink;
                    float km = Mathf.SmoothStep(0f, 1f, k);
                    kids[i].position = Vector3.Lerp(w0[i], goal, km);
                    SetSpeed(kids[i], 0.4f);
                    if (hh[i]) hh[i].weight = 1f;
                    if (k > 0.985f) foreach (var r in rends[i]) if (r) r.enabled = false;
                }
                if (Time.frameCount % 10 == 0) Debug.Log($"GB15O walk k={k:F2} " + string.Join(" | ", kids.Select(kk => kk.name + " " + kk.position.ToString("F2") + " s=" + kk.localScale.x.ToString("F2"))));
                SetGlow(0.5f + 0.25f * Mathf.Sin(t * 7f) + 0.3f * k, 1f, glowTime + t);
                yield return null;
            }
            foreach (var rr in rends) foreach (var r in rr) if (r) r.enabled = false;
            // 4) the hazy mirror stays, then the shot fades out
            t = 0f;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                fade = Mathf.Clamp01(t / fadeTime);
                SetGlow(0.6f, 1f, glowTime + walk + t);
                yield return null;
            }
            fade = 1f;
            Finished = true;
        }

        void SetGlow(float intensity, float k, float time)
        {
            if (glow) glow.intensity = Mathf.Max(0f, intensity) * 0.35f;
            // GB-15: keep a faint green haze in the glass itself, under the reflection quad
            float ripple = 0.5f + 0.5f * Mathf.Sin(time * 5f);
            Color e = new Color(0.10f, 0.40f, 0.30f) * Mathf.Max(0f, intensity) * (0.75f + 0.25f * ripple) * 0.3f;
            foreach (var m in glassMats)
            {
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
            }
        }

        void OnGUI()
        {
            if (fade <= 0.001f) return;
            if (!white) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.depth = -1000;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
            GUI.color = prev;
        }
    }
}
