// Spiral Nightmares - invisible trigger that wakes a dormant doll (chase start) when a child passes.
using UnityEngine;

namespace SpiralNightmares
{
    public class SNDollWake : MonoBehaviour
    {
        public SNGiantDoll doll;
        public bool woken;
        void OnTriggerEnter(Collider other) { Note(other); }
        void OnTriggerStay(Collider other) { Note(other); }
        void Note(Collider other)
        {
            if (woken || doll == null) return;
            if (other.GetComponentInParent<SNPlayerMotor>() == null) return;
            woken = true;
            doll.mood = SNGiantDoll.Mood.Chase;
        }
    }
}
