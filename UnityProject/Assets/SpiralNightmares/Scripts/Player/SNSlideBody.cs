// Spiral Nightmares - keeps pushable/pullable bodies sliding cleanly over the tiled floor.
// The floor is many separate mesh-collider tiles; a box resting exactly on them can snag on the seams between tiles
// (the body keeps its velocity but stops moving). Lifting the collision box a few cm above the floor removes the snag.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNSlideBody : MonoBehaviour
    {
        public float lift = 0.06f;
        void Awake()
        {
            foreach (var bc in GetComponents<BoxCollider>())
            {
                // world-space bottom of the box (models may be rotated, e.g. Z-up FBX crates pitched 90 degrees)
                float worldBottom = bc.bounds.min.y;
                if (worldBottom >= lift - 0.001f) continue;
                float target = lift;
                // shrink along the local axis that points most upward, from the bottom side
                Vector3 up = transform.InverseTransformDirection(Vector3.up);
                int axis = 0; float best = Mathf.Abs(up.x);
                if (Mathf.Abs(up.y) > best) { axis = 1; best = Mathf.Abs(up.y); }
                if (Mathf.Abs(up.z) > best) { axis = 2; best = Mathf.Abs(up.z); }
                float sign = up[axis] >= 0 ? 1f : -1f; // local axis direction that is upward in world
                float scale = Mathf.Abs(transform.lossyScale[axis]) * Mathf.Max(0.0001f, best);
                float dWorld = target - worldBottom;
                float d = dWorld / Mathf.Max(0.0001f, scale);
                var size = bc.size; var center = bc.center;
                size[axis] = Mathf.Max(0.05f, size[axis] - d);
                center[axis] = center[axis] + sign * d * 0.5f;
                bc.size = size; bc.center = center;
            }
            var rb = GetComponent<Rigidbody>();
            if (rb) { rb.constraints |= RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation; rb.useGravity = false; }
        }
    }

    public static class SNSlideBodyAuto
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Attach();
            Attach();
        }
        public static void Attach()
        {
            foreach (var p in Object.FindObjectsByType<SNPushable>()) if (!p.GetComponent<SNSlideBody>()) p.gameObject.AddComponent<SNSlideBody>();
            foreach (var p in Object.FindObjectsByType<SNPullable>()) if (!p.GetComponent<SNSlideBody>()) p.gameObject.AddComponent<SNSlideBody>();
        }
    }
}
