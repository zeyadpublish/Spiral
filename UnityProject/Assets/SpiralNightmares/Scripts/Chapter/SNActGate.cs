// Spiral Nightmares - a gate (portcullis, iron gate, stone door: downloaded models) that rises/slides open
// when all of its linked levers and plates are active. Optionally needs levers to be used in order.
using System.Linq;
using UnityEngine;

namespace SpiralNightmares
{
    public class SNActGate : MonoBehaviour
    {
        public Transform gate;
        public SNUsable[] levers = new SNUsable[0];
        public SNPressurePlate[] plates = new SNPressurePlate[0];
        public bool requireAll = true;
        public Vector3 openOffset = new Vector3(0, 4.3f, 0);
        public float speed = 1.8f;
        public bool staysOpen = true;
        [Tooltip("Optional: gate only opens when this flag object says so (boss defeat, etc).")]
        public SNBossFight bossLock;
        public bool IsOpen { get; private set; }
        public bool locked;
        Vector3 closedPos;
        bool openedOnce;

        void Start() { if (gate) closedPos = gate.position; }

        public bool ConditionsMet
        {
            get
            {
                if (locked) return false;
                if (bossLock != null && !bossLock.Defeated) return false;
                bool anyL = levers.Length > 0 || plates.Length > 0;
                if (!anyL) return openedOnce;
                bool all = true, any = false;
                foreach (var l in levers) { bool on = l != null && l.useCount > 0; all &= on; any |= on; }
                foreach (var pl in plates) { bool on = pl != null && pl.Pressed; all &= on; any |= on; }
                return requireAll ? all : any;
            }
        }

        public void ForceOpen() { openedOnce = true; locked = false; }

        void Update()
        {
            if (gate == null) return;
            bool want = ConditionsMet || (staysOpen && openedOnce);
            if (want) openedOnce = true;
            if (staysOpen && openedOnce && !locked) want = true;
            Vector3 target = closedPos + (want ? openOffset : Vector3.zero);
            gate.position = Vector3.MoveTowards(gate.position, target, speed * Time.deltaTime);
            IsOpen = want && Vector3.Distance(gate.position, target) < 0.08f;
        }
    }
}
