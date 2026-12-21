// Spiral Nightmares - Solo mode AI companion basics: follow the human player, keep distance, catch up by running,
// match crouch, use NavMesh when baked, otherwise steer directly with obstacle avoidance.
using UnityEngine;
using UnityEngine.AI;

namespace SpiralNightmares
{
    [RequireComponent(typeof(SNPlayerMotor))]
    public class SNCompanionAI : MonoBehaviour
    {
        public Transform target;
        public float followDistance = 1.8f;
        public float runDistance = 4.5f;
        public float teleportDistance = 25f;
        public bool active = true;

        SNPlayerMotor motor;
        NavMeshAgent agent;
        public string State { get; private set; } = "idle";
        public float DistanceToTarget => target ? Vector3.Distance(Flat(transform.position), Flat(target.position)) : -1f;

        void Awake()
        {
            motor = GetComponent<SNPlayerMotor>();
            agent = GetComponent<NavMeshAgent>();
            motor.localPlayerIndex = -1;
            motor.useExternalInput = true;
            if (agent) agent.updatePosition = false; // motor moves the CharacterController
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Update()
        {
            if (!active || target == null) { motor.externalMove = Vector3.zero; return; }
            float d = DistanceToTarget;
            var targetMotor = target.GetComponent<SNPlayerMotor>();
            motor.crouchInput = targetMotor != null && targetMotor.IsCrouching;

            if (d > teleportDistance)
            {
                var cc = GetComponent<CharacterController>();
                cc.enabled = false;
                transform.position = target.position - target.forward * followDistance;
                cc.enabled = true;
                State = "teleport";
                return;
            }
            if (d <= followDistance) { motor.externalMove = Vector3.zero; motor.runInput = false; State = "wait"; return; }

            Vector3 dest = target.position - (Flat(target.position - transform.position)).normalized * (followDistance * 0.8f);
            Vector3 dir = dest - transform.position;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.nextPosition = transform.position;
                agent.SetDestination(dest);
                if (agent.hasPath && agent.path.corners.Length > 1) dir = agent.path.corners[1] - transform.position;
            }
            else
            {
                // simple avoidance: if blocked ahead, steer to the clearer side
                Vector3 fwd = Flat(dir).normalized;
                if (fwd.sqrMagnitude > 0 && Physics.Raycast(transform.position + Vector3.up * 0.6f, fwd, out var hit, 1.2f) && hit.transform != target)
                {
                    Vector3 left = Quaternion.Euler(0, -50, 0) * fwd, right = Quaternion.Euler(0, 50, 0) * fwd;
                    bool l = Physics.Raycast(transform.position + Vector3.up * 0.6f, left, 1.2f);
                    dir = !l ? left : right;
                }
            }
            dir.y = 0;
            motor.externalMove = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.zero;
            motor.runInput = d > runDistance && !motor.crouchInput;
            State = motor.runInput ? "run-to-catch-up" : "follow";
        }
    }
}
