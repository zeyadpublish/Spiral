// Spiral Nightmares - push-only object. Pushables have NO handle: flat palms on the panel, slow grind.
// (Pullables are a separate component, SNPullable, and must have a visible handle.)
using UnityEngine;

namespace SpiralNightmares
{
    public class SNPushable : MonoBehaviour
    {
        [Tooltip("Grind speed while pushing, a fraction of walk speed (walk is 1.6 m/s).")]
        public float pushSpeed = 0.45f;
        [HideInInspector] public SNPlayerMotor pusher;
        public int pushEvents;
        [Tooltip("Point on the panel where the palms rest. If empty, the near face of the bounds is used.")]
        public Transform gripPoint;
    }
}
