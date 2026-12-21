// Spiral Nightmares - additive level streaming basics.
// Each SNStreamChunk trigger loads its additive scene when a player enters the load radius and unloads it past the unload radius.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpiralNightmares
{
    public class SNStreamTrigger : MonoBehaviour
    {
        public string sceneToLoad;
        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<SNPlayerMotor>() == null) return;
            if (SNLevelStreamer.Instance != null && !SNLevelStreamer.IsLoaded(sceneToLoad))
                SNLevelStreamer.Instance.StartCoroutine(SNLevelStreamer.Instance.Load(sceneToLoad));
        }
    }
}
