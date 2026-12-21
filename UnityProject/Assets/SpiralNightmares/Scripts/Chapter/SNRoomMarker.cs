// Spiral Nightmares - chapter room marker. An invisible trigger volume covering one room; records visits by either child.
using System.Collections.Generic;
using UnityEngine;

namespace SpiralNightmares
{
    public class SNRoomMarker : MonoBehaviour
    {
        public int roomIndex;
        public string roomName;
        public readonly HashSet<string> visitors = new HashSet<string>();
        public static readonly List<SNRoomMarker> All = new List<SNRoomMarker>();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void OnTriggerEnter(Collider other) { Note(other); }
        void OnTriggerStay(Collider other) { Note(other); }

        void Note(Collider other)
        {
            var m = other.GetComponentInParent<SNPlayerMotor>();
            if (m != null) visitors.Add(m.name);
        }
    }
}
