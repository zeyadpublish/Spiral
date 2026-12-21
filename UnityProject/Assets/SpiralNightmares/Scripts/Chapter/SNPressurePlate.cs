// Spiral Nightmares - floor plate. Held down while a child stands on it or a pushable object rests on it.
// Plate and socket visuals are downloaded models (floor grate / ledger slab), never primitives.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNPressurePlate : MonoBehaviour
    {
        public float radius = 1.1f;
        public Transform cap;          // visual that sinks when pressed
        public bool holdWhenWeighted = true; // objects keep it down
        public bool Pressed { get; private set; }
        public string PressedBy { get; private set; } = "";
        Vector3 capBase;
        bool latched;

        void Start() { if (cap) capBase = cap.localPosition; }

        void Update()
        {
            bool p = false; string by = "";
            foreach (var c in Physics.OverlapSphere(transform.position + Vector3.up * 0.4f, radius, ~0, QueryTriggerInteraction.Collide))
            {
                var m = c.GetComponentInParent<SNPlayerMotor>();
                if (m != null) { p = true; by = m.name; break; }
                var push = c.GetComponentInParent<SNPushable>();
                if (push != null && holdWhenWeighted) { p = true; by = push.name; }
            }
            if (p) latched = false;
            Pressed = p || latched;
            PressedBy = p ? by : (latched ? PressedBy : "");
            if (cap) cap.localPosition = Vector3.Lerp(cap.localPosition, capBase + (Pressed ? Vector3.down * 0.08f : Vector3.zero), 10f * Time.deltaTime);
        }
    }
}
