// Spiral Nightmares - a lever/valve (SNUsable) that raises a gate (e.g. a portcullis) when used.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNGateLink : MonoBehaviour
    {
        public SNUsable lever;
        public Transform gate;
        public float openHeight = 4.2f;
        public float speed = 1.6f;
        public bool IsOpen { get; private set; }
        Vector3 closedPos;
        Collider[] gateCols;

        void Start()
        {
            if (gate) { closedPos = gate.position; gateCols = gate.GetComponentsInChildren<Collider>(); }
        }

        void Update()
        {
            if (lever == null || gate == null) return;
            bool want = lever.useCount > 0;
            Vector3 target = closedPos + (want ? Vector3.up * openHeight : Vector3.zero);
            gate.position = Vector3.MoveTowards(gate.position, target, speed * Time.deltaTime);
            if (want && !IsOpen && Vector3.Distance(gate.position, target) < 0.05f) IsOpen = true;
        }
    }
}
