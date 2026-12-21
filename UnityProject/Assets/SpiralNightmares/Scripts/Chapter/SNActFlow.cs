// Spiral Nightmares - when both children stand at the act's mirror, the next act scene loads.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpiralNightmares
{
    public class SNActFlow : MonoBehaviour
    {
        public SNActExit exit;
        public string nextScene = "";
        public float delay = 2.5f;
        float t = -1f;
        public static bool autoAdvance = true;

        void Update()
        {
            if (!autoAdvance || exit == null || string.IsNullOrEmpty(nextScene)) return;
            if (t < 0f && exit.BothArrived) t = delay;
            if (t >= 0f)
            {
                t -= Time.deltaTime;
                if (t <= 0f) { autoAdvance = false; SceneManager.LoadScene(nextScene); }
            }
        }
    }
}
