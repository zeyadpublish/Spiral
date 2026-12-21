// Spiral Nightmares - interaction: push/pull crates & carts, pick up / carry / throw small props, use levers & valves.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNPickup : MonoBehaviour
    {
        public bool carried;
        public int throwCount;
        Rigidbody rb;
        Collider col;
        void Awake() { rb = GetComponent<Rigidbody>(); col = GetComponent<Collider>(); }
        public void Attach(Transform hand)
        {
            carried = true;
            if (rb) { rb.isKinematic = true; }
            if (col) col.enabled = false;
            transform.SetParent(hand, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
        public void Throw(Vector3 dir, Vector3 inherited)
        {
            carried = false;
            throwCount++;
            transform.SetParent(null, true);
            if (col) col.enabled = true;
            if (rb) { rb.isKinematic = false; rb.linearVelocity = dir * 6f + Vector3.up * 2f + inherited; }
        }
    }
}
