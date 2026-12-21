// Spiral Nightmares - interaction: push/pull crates & carts, pick up / carry / throw small props, use levers & valves.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNUsable : MonoBehaviour
    {
        public string kind = "lever";
        public bool activated;
        public int useCount;
        public Transform movingPart;
        public void Use()
        {
            activated = !activated;
            useCount++;
            if (movingPart) movingPart.localRotation *= Quaternion.Euler(kind == "valve" ? 0 : 50f, kind == "valve" ? 90f : 0, 0);
        }
    }
}
