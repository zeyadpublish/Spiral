// Spiral Nightmares - Chapter 1 boss: the Giant Doll, three phases, no combat.
// Phase 1: the doll patrols the mirror hall. The children must pull the three case-locks (pullables with handles)
//          while staying out of its sight. Each opened lock dims one of the doll's glass cases.
// Phase 2: the doll wakes fully and searches faster. Push the heavy stone block (no handle) onto the floor plate
//          to drop the hanging chain-weight; the doll is pinned and stunned.
// Phase 3: with the doll pinned, both children reach the mirror. Caught children are put back at the checkpoint.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNBossFight : MonoBehaviour
    {
        public SNGiantDoll doll;
        public SNPullable[] locks = new SNPullable[0];
        public float lockPullDistance = 1.2f;
        public SNPushable block;
        public SNPressurePlate plate;
        public SNActGate exitGate;
        public Transform checkpoint;
        public int Phase { get; private set; } = 1;
        public int LocksOpened { get; private set; }
        public bool Defeated { get; private set; }
        public int CatchesHandled;
        Vector3[] lockStart;
        bool[] opened;

        void Start()
        {
            lockStart = new Vector3[locks.Length];
            opened = new bool[locks.Length];
            for (int i = 0; i < locks.Length; i++) if (locks[i]) lockStart[i] = locks[i].transform.position;
            if (doll) doll.onCatch += OnCatch;
            if (exitGate) exitGate.locked = true;
        }

        void OnCatch(SNPlayerMotor m)
        {
            if (Defeated || checkpoint == null || m == null) return;
            CatchesHandled++;
            var cc = m.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            m.transform.position = checkpoint.position + Vector3.right * (m.role == SNRole.Archer ? 0f : -1.2f);
            if (cc) cc.enabled = true;
        }

        void Update()
        {
            if (Defeated) return;
            if (Phase == 1)
            {
                int n = 0;
                for (int i = 0; i < locks.Length; i++)
                {
                    if (locks[i] == null) continue;
                    if (!opened[i] && Vector3.Distance(locks[i].transform.position, lockStart[i]) >= lockPullDistance) opened[i] = true;
                    if (opened[i]) n++;
                }
                LocksOpened = n;
                if (locks.Length > 0 && n >= locks.Length)
                {
                    Phase = 2;
                    if (doll) { doll.chaseSpeed *= 1.2f; doll.viewDistance *= 1.15f; doll.mood = SNGiantDoll.Mood.Patrol; }
                }
            }
            else if (Phase == 2)
            {
                if (plate != null && plate.Pressed && block != null && Vector3.Distance(Flat(block.transform.position), Flat(plate.transform.position)) < plate.radius + 0.6f)
                {
                    Phase = 3;
                    Defeated = true;
                    if (doll) doll.Stun(9999f);
                    if (doll) doll.mood = SNGiantDoll.Mood.Stunned;
                    if (exitGate) { exitGate.locked = false; exitGate.ForceOpen(); }
                }
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
