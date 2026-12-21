// Spiral Nightmares - gauntlet dolls: a caught child is carried back to the last safe spot (no death, no combat).
using UnityEngine;

namespace SpiralNightmares
{
    public class SNDollCatchReturn : MonoBehaviour
    {
        public SNGiantDoll doll;
        public Transform safeSpot;
        public int returned;
        void Start() { if (doll) doll.onCatch += OnCatch; }
        void OnCatch(SNPlayerMotor m)
        {
            if (safeSpot == null || m == null) return;
            returned++;
            var cc = m.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            m.transform.position = safeSpot.position + Vector3.right * (m.role == SNRole.Archer ? 0f : -1.0f);
            if (cc) cc.enabled = true;
            doll.mood = SNGiantDoll.Mood.Patrol;
        }
    }
}
