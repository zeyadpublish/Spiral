// Spiral Nightmares - interaction.
// Push-only objects (SNPushable, no handle) and pull-only objects (SNPullable, with handle) are separate.
// Pick up / carry / throw small props, use levers & valves.
// The only UI is one tiny white hand icon shown on approach; it vanishes once grabbed.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNInteractor : MonoBehaviour
    {
        public float reach = 1.1f;
        public Transform handSocket;
        SNPlayerMotor motor;
        SNPickup carried;
        SNPushable pushing;
        SNPullable pulling;
        public string LastAction { get; private set; } = "";
        SNHandPrompt prompt;

        void Awake() { motor = GetComponent<SNPlayerMotor>(); }

        void Update()
        {
            if (motor == null) return;
            if (motor.throwPressed) { motor.throwPressed = false; if (carried != null) { DropOrThrow(true); return; } }
            if (motor.interactPressed && carried == null && !NearGrip()) PressInteract();
            if (motor.interactHeld) HoldInteract();
            else ReleaseGrab();
            UpdatePrompt();
        }

        /// <summary>Press-interact (pickup / use). Public for tests and AI.</summary>
        public bool PressInteract()
        {
            if (carried != null) { DropOrThrow(false); return true; }
            var pick = FindClosest<SNPickup>(reach);
            if (pick != null && !pick.carried)
            {
                carried = pick;
                pick.Attach(handSocket ? handSocket : transform);
                motor.IsCarrying = true;
                motor.Trigger("PickUp");
                LastAction = "pickup:" + pick.name;
                return true;
            }
            var use = FindClosest<SNUsable>(reach + 0.3f);
            if (use != null) { use.Use(); LastAction = "use:" + use.name; return true; }
            return false;
        }

        bool NearGrip()
        {
            return FindClosest<SNPushable>(reach + 0.2f) != null || FindClosest<SNPullable>(reach + 0.2f) != null;
        }

        public void HoldInteract()
        {
            if (pushing != null) { TickPush(); return; }
            if (pulling != null) { TickPull(); return; }
            var p = FindClosest<SNPushable>(reach);
            var q = FindClosest<SNPullable>(reach);
            float dp = p ? Flat(p.transform.position - transform.position).magnitude : float.MaxValue;
            float dq = q ? Flat(HandlePos(q) - transform.position).magnitude : float.MaxValue;
            if (p == null && q == null) return;
            if (dp <= dq) { pushing = p; p.pusher = motor; LastAction = "grab-push:" + p.name; }
            else { pulling = q; q.puller = motor; LastAction = "grab-pull:" + q.name; }
        }

        // Push: only away from the child. Moving back or sideways never drags the object.
        void TickPush()
        {
            Vector3 toObj = Flat(pushing.transform.position - transform.position);
            if (toObj.sqrMagnitude < 0.0001f) return;
            Vector3 n = toObj.normalized;
            motor.SetGrip(SNGrip.Push, n);
            Vector3 dir = motor.DesiredPlanarDir; // intended move, not actual velocity (velocity drops to ~0 against the object)
            float toward = Vector3.Dot(dir, n);
            var rb = pushing.GetComponent<Rigidbody>();
            if (toward > 0.05f)
            {
                Vector3 v = n * pushing.pushSpeed;
                if (rb) rb.linearVelocity = new Vector3(v.x, rb.linearVelocity.y, v.z);
                else pushing.transform.position += v * Time.deltaTime;
                pushing.pushEvents++;
            }
            else if (rb) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            motor.SetPushPull(true);
        }

        // Pull: the child faces the object and steps backward; the object follows toward the child.
        void TickPull()
        {
            Vector3 toObj = Flat(HandlePos(pulling) - transform.position);
            if (toObj.sqrMagnitude < 0.0001f) return;
            Vector3 n = toObj.normalized;
            motor.SetGrip(SNGrip.Pull, n);
            Vector3 dir = motor.DesiredPlanarDir;
            float away = -Vector3.Dot(dir, n);
            var rb = pulling.GetComponent<Rigidbody>();
            if (away > 0.05f)
            {
                Vector3 v = -n * pulling.pullSpeed;
                if (pulling.slideAxis.sqrMagnitude > 0.001f)
                {
                    Vector3 ax = Flat(pulling.slideAxis).normalized;
                    v = ax * Vector3.Dot(v, ax);
                }
                if (rb) rb.linearVelocity = new Vector3(v.x, rb.linearVelocity.y, v.z);
                else pulling.transform.position += v * Time.deltaTime;
                pulling.pullEvents++;
            }
            else if (rb) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            motor.SetPushPull(false);
        }

        public void ReleasePush() { ReleaseGrab(); }

        public void ReleaseGrab()
        {
            if (pushing != null)
            {
                var rb = pushing.GetComponent<Rigidbody>();
                if (rb) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
                pushing.pusher = null;
                pushing = null;
            }
            if (pulling != null)
            {
                var rb = pulling.GetComponent<Rigidbody>();
                if (rb) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
                pulling.puller = null;
                pulling = null;
            }
            motor.SetGrip(SNGrip.None, Vector3.zero);
            motor.SetPushPull(null);
        }

        public bool IsGrabbing => pushing != null || pulling != null;
        public SNPushable CurrentPush => pushing;
        public SNPullable CurrentPull => pulling;

        void UpdatePrompt()
        {
            if (prompt == null) prompt = SNHandPrompt.Get();
            if (IsGrabbing || carried != null) { prompt.Hide(); return; }
            Transform t = null;
            var p = FindClosest<SNPushable>(reach + 0.6f);
            var q = FindClosest<SNPullable>(reach + 0.6f);
            var k = FindClosest<SNPickup>(reach + 0.6f);
            var u = FindClosest<SNUsable>(reach + 0.8f);
            if (p) t = p.transform;
            else if (q) t = q.transform;
            else if (k && !k.carried) t = k.transform;
            else if (u) t = u.transform;
            if (t == null) { prompt.Hide(); return; }
            var rs = t.GetComponentsInChildren<Renderer>();
            Vector3 pos = t.position + Vector3.up * 0.8f;
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); pos = new Vector3(b.center.x, b.max.y + 0.25f, b.center.z); }
            prompt.ShowAt(pos);
        }

        public void DropOrThrow(bool thrown)
        {
            if (carried == null) return;
            var c = carried; carried = null;
            motor.IsCarrying = false;
            c.transform.position = transform.position + transform.forward * 0.4f + Vector3.up * 0.8f;
            c.Throw(thrown ? transform.forward : Vector3.zero, Vector3.zero);
            if (thrown) motor.Trigger("Throw");
            LastAction = (thrown ? "throw:" : "drop:") + c.name;
        }

        static Vector3 HandlePos(SNPullable q) => q.handle ? q.handle.position : q.transform.position;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        T FindClosest<T>(float radius) where T : Component
        {
            T best = null; float bd = float.MaxValue;
            foreach (var c in Physics.OverlapSphere(transform.position + Vector3.up * 0.5f, radius))
            {
                var t = c.GetComponentInParent<T>();
                if (t == null || t.transform == transform) continue;
                float d = Vector3.Distance(transform.position, t.transform.position);
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        public SNPickup Carried => carried;
    }

    public static class SNMotorPushExt
    {
        public static void SetPushPull(this SNPlayerMotor m, bool? pushing)
        {
            var a = m.GetComponentInChildren<Animator>();
            if (a == null || a.runtimeAnimatorController == null) return;
            a.SetBool("Pushing", pushing == true);
            a.SetBool("Pulling", pushing == false);
        }
    }
}
