// Spiral Nightmares - side/3-4 follow camera framing all active players (Little Nightmares style).
using System.Collections.Generic;
using UnityEngine;

namespace SpiralNightmares
{
    public class SNCameraRig : MonoBehaviour
    {
        // Cinematic side diorama, 3/4 angle, slow follow, no player control.
        // Pulled far back and raised so the children stay tiny in a wide frame.
        public Vector3 offset = new Vector3(-6f, 7.5f, -17f);
        public float smooth = 1.3f;
        public float lookHeight = 1.2f;
        [Tooltip("Seconds for the look target to catch up (adds slow drift).")]
        public float lookSmooth = 1.0f;

        Vector3 lookTarget;
        bool hasLook;

        void LateUpdate()
        {
            var players = FindObjectsByType<SNPlayerMotor>();
            if (players.Length == 0) return;
            Vector3 c = Vector3.zero; int n = 0;
            float spread = 0;
            foreach (var p in players)
            {
                var ai = p.GetComponent<SNCompanionAI>();
                c += p.transform.position; n++;
            }
            c /= n;
            for (int i = 0; i < players.Length; i++)
                for (int j = i + 1; j < players.Length; j++)
                    spread = Mathf.Max(spread, Vector3.Distance(players[i].transform.position, players[j].transform.position));
            Vector3 off = offset * (1f + Mathf.Clamp01(spread / 10f) * 0.6f);
            Vector3 want = c + off;
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-smooth * Time.deltaTime));
            Vector3 lt = c + Vector3.up * lookHeight;
            if (!hasLook) { lookTarget = lt; hasLook = true; }
            lookTarget = Vector3.Lerp(lookTarget, lt, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, lookSmooth)));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookTarget - transform.position), 1f - Mathf.Exp(-smooth * Time.deltaTime));
        }
    }
}
