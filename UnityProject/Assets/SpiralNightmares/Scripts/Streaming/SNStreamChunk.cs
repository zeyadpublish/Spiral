// Spiral Nightmares - additive level streaming basics.
// Each SNStreamChunk trigger loads its additive scene when a player enters the load radius and unloads it past the unload radius.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpiralNightmares
{
    public class SNStreamChunk : MonoBehaviour
    {
        public string sceneName;
        public float loadRadius = 14f;
        public float unloadRadius = 20f;
    }
}
