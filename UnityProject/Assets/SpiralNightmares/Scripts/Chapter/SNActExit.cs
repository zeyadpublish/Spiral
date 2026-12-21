// Spiral Nightmares - end-of-act marker at the mirror. Records when both children reached the exit.
using System.Collections.Generic;
using UnityEngine;

namespace SpiralNightmares
{
    public class SNActExit : MonoBehaviour
    {
        public readonly HashSet<string> arrived = new HashSet<string>();
        public bool BothArrived => arrived.Count >= 2;
        void OnTriggerEnter(Collider other) { Note(other); }
        void OnTriggerStay(Collider other) { Note(other); }
        void Note(Collider other)
        {
            var m = other.GetComponentInParent<SNPlayerMotor>();
            if (m != null) arrived.Add(m.name);
        }
    }
}
