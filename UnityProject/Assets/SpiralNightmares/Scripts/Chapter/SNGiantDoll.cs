// Spiral Nightmares - the Giant Doll of the Sunken Necropolis (Chapter 1 threat / boss).
// The doll is the downloaded Ichimatsu doll model, scaled up. It is not rigged, so it moves as a stiff puppet:
// slow gliding steps with a small sway, head turning toward sound. No combat: it catches, it never fights.
// States: dormant (still as an exhibit) -> patrol -> investigate -> chase -> searching -> return.
// Children are safe while hidden (crouched behind cover, out of sight) or frozen still outside its view.
using System.Collections.Generic;
using UnityEngine;

namespace SpiralNightmares
{
    public class SNGiantDoll : MonoBehaviour
    {
        public enum Mood { Dormant, Patrol, Investigate, Chase, Search, Stunned, Defeated }
        public Mood mood = Mood.Patrol;
        public Transform[] waypoints = new Transform[0];
        public float patrolSpeed = 1.3f;
        public float chaseSpeed = 3.0f;
        public float viewDistance = 13f;
        public float viewAngle = 70f;
        public float hearRunDistance = 7f;
        public float catchDistance = 1.6f;
        public bool active = true;
        public float eyeHeight = 5.5f;
        public int catches;
        float catchCooldown;
        public System.Action<SNPlayerMotor> onCatch;

        int wp;
        int dir = 1;
        Vector3 target;
        float searchTimer, stunTimer;
        Transform chaseTarget;
        Vector3 lastKnown;
        float sway;
        Quaternion modelFix = Quaternion.identity;
        float yaw;
        public Transform Head => transform;

        void Start()
        {
            // keep the imported model's own axis correction; only yaw changes while it walks
            yaw = transform.eulerAngles.y;
            modelFix = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * transform.rotation;
            if (waypoints.Length > 0) target = waypoints[0].position;
        }
        Quaternion Facing(float swayDeg) => Quaternion.Euler(0, yaw, 0) * modelFix * Quaternion.Euler(0, 0, swayDeg);

        public List<SNPlayerMotor> Children()
        {
            var l = new List<SNPlayerMotor>();
            foreach (var m in FindObjectsByType<SNPlayerMotor>()) if (!m.IsDead) l.Add(m);
            return l;
        }

        public bool CanSee(SNPlayerMotor m)
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 to = m.transform.position + Vector3.up * 0.6f - eye;
            float d = new Vector3(to.x, 0, to.z).magnitude;
            float vd = m.IsCrouching ? viewDistance * 0.55f : viewDistance;
            if (d > vd) return false;
            // frozen still: standing players that do not move are hard to notice beyond close range
            if (m.PlanarSpeed < 0.08f && d > 3.5f && mood != Mood.Chase) return false;
            Vector3 flat = new Vector3(to.x, 0, to.z);
            Vector3 fwd = transform.forward; fwd.y = 0;
            if (Vector3.Angle(fwd, flat) > viewAngle) return false;
            if (Physics.Raycast(eye, to.normalized, out var hit, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<SNPlayerMotor>() == null) return false; // hidden behind scenery
            }
            return true;
        }

        bool CanHear(SNPlayerMotor m)
        {
            float d = Vector3.Distance(Flat(m.transform.position), Flat(transform.position));
            if (m.PlanarSpeed > 2.2f) return d < hearRunDistance;
            return false;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Update()
        {
            if (!active || mood == Mood.Defeated) return;
            float dt = Time.deltaTime;
            sway += dt;

            if (mood == Mood.Stunned)
            {
                stunTimer -= dt;
                transform.rotation = Facing(Mathf.Sin(sway * 18f) * 3f);
                if (stunTimer <= 0) mood = Mood.Search;
                return;
            }
            if (mood == Mood.Dormant) return;

            // perception
            SNPlayerMotor seen = null;
            foreach (var c in Children())
            {
                if (CanSee(c)) { seen = c; break; }
                if (CanHear(c) && mood != Mood.Chase) { lastKnown = c.transform.position; if (mood == Mood.Patrol) mood = Mood.Investigate; }
            }
            if (seen != null) { chaseTarget = seen.transform; lastKnown = seen.transform.position; mood = Mood.Chase; searchTimer = 4f; }

            float speed = patrolSpeed;
            Vector3 goal = target;
            switch (mood)
            {
                case Mood.Patrol:
                    if (waypoints.Length > 0)
                    {
                        goal = waypoints[wp].position;
                        if (Flat(goal - transform.position).magnitude < 0.6f)
                        {
                            wp += dir;
                            if (wp >= waypoints.Length) { wp = waypoints.Length - 2; dir = -1; }
                            if (wp < 0) { wp = waypoints.Length > 1 ? 1 : 0; dir = 1; }
                            wp = Mathf.Clamp(wp, 0, waypoints.Length - 1);
                        }
                    }
                    break;
                case Mood.Investigate:
                    goal = lastKnown; speed = patrolSpeed * 1.3f;
                    if (Flat(goal - transform.position).magnitude < 1f) { mood = Mood.Search; searchTimer = 3f; }
                    break;
                case Mood.Chase:
                    if (chaseTarget != null)
                    {
                        var cm = chaseTarget.GetComponent<SNPlayerMotor>();
                        if (cm != null && CanSee(cm)) { lastKnown = chaseTarget.position; searchTimer = 4f; }
                        else { searchTimer -= dt; if (searchTimer <= 0) { mood = Mood.Search; searchTimer = 3.5f; } }
                    }
                    goal = lastKnown; speed = chaseSpeed;
                    break;
                case Mood.Search:
                    goal = lastKnown; speed = patrolSpeed;
                    searchTimer -= dt;
                    yaw = Mathf.MoveTowardsAngle(yaw, yaw + Mathf.Sin(sway * 1.2f) * 2f, 60f * dt);
                    transform.rotation = Facing(0f);
                    if (searchTimer <= 0) mood = Mood.Patrol;
                    return;
            }

            Vector3 d = Flat(goal - transform.position);
            if (d.magnitude > 0.15f)
            {
                Vector3 step = d.normalized * speed * dt;
                // don't walk through walls: slide
                if (Physics.SphereCast(transform.position + Vector3.up * 1.5f, 0.8f, step.normalized, out var hit, step.magnitude + 0.9f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<SNPlayerMotor>() == null && hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform))
                {
                    Vector3 slide = Vector3.ProjectOnPlane(step, Flat(hit.normal).normalized);
                    step = slide;
                }
                transform.position += step;
                float wantYaw = Quaternion.LookRotation(d.normalized, Vector3.up).eulerAngles.y;
                yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, 70f * dt);
                transform.rotation = Facing(Mathf.Sin(sway * 3f) * 1.5f);
            }

            catchCooldown -= dt;
            if (catchCooldown <= 0f)
                foreach (var c in Children())
                {
                    if (Vector3.Distance(Flat(c.transform.position), Flat(transform.position)) < catchDistance)
                    {
                        catches++;
                        catchCooldown = 2.5f;
                        onCatch?.Invoke(c);
                        break;
                    }
                }
        }

        public void Stun(float seconds) { mood = Mood.Stunned; stunTimer = seconds; }
        public void Defeat() { mood = Mood.Defeated; }
    }
}
