// Spiral Nightmares - pull-only object. Pullables HAVE a handle (hatch ring, drawer handle, plank end, rope loop).
// The child faces the object and walks backward: the only backward movement in the game.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNPullable : MonoBehaviour
    {
        public float pullSpeed = 0.5f;
        [Tooltip("The visible handle the child holds. Required by design.")]
        public Transform handle;
        [Tooltip("Axis the object slides along (world). Zero = free on the ground plane, along the line to the puller.")]
        public Vector3 slideAxis = Vector3.zero;
        [HideInInspector] public SNPlayerMotor puller;
        public int pullEvents;
    }
}
