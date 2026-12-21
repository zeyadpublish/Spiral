// Spiral Nightmares - additive level streaming basics.
// Each SNStreamChunk loads its additive scene when a player enters the load radius and unloads it past the unload radius.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpiralNightmares
{
    public class SNLevelStreamer : MonoBehaviour
    {
        public static SNLevelStreamer Instance { get; private set; }
        public float checkInterval = 0.25f;
        public List<string> LoadedChunks { get; } = new List<string>();
        public int loadCount, unloadCount;
        readonly HashSet<string> busy = new HashSet<string>();
        SNStreamChunk[] chunks;
        float next;

        void Awake() { Instance = this; chunks = FindObjectsByType<SNStreamChunk>(FindObjectsInactive.Include); }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + checkInterval;
            Evaluate();
        }

        public void Evaluate()
        {
            if (chunks == null || chunks.Length == 0) chunks = FindObjectsByType<SNStreamChunk>(FindObjectsInactive.Include);
            var players = FindObjectsByType<SNPlayerMotor>();
            if (players.Length == 0) return;
            foreach (var c in chunks)
            {
                if (c == null || string.IsNullOrEmpty(c.sceneName) || busy.Contains(c.sceneName)) continue;
                float d = float.MaxValue;
                foreach (var p in players) d = Mathf.Min(d, Vector3.Distance(p.transform.position, c.transform.position));
                bool loaded = IsLoaded(c.sceneName);
                if (!loaded && d <= c.loadRadius) StartCoroutine(Load(c.sceneName));
                else if (loaded && d > c.unloadRadius) StartCoroutine(Unload(c.sceneName));
            }
        }

        public static bool IsLoaded(string scene)
        {
            var s = SceneManager.GetSceneByName(scene);
            return s.IsValid() && s.isLoaded;
        }

        public IEnumerator Load(string scene)
        {
            busy.Add(scene);
            var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            if (op == null) { busy.Remove(scene); Debug.LogWarning("[SNStream] cannot load " + scene); yield break; }
            while (!op.isDone) yield return null;
            if (!LoadedChunks.Contains(scene)) LoadedChunks.Add(scene);
            loadCount++;
            busy.Remove(scene);
            Debug.Log("[SNStream] loaded " + scene);
        }

        public IEnumerator Unload(string scene)
        {
            busy.Add(scene);
            var op = SceneManager.UnloadSceneAsync(scene);
            if (op != null) while (!op.isDone) yield return null;
            LoadedChunks.Remove(scene);
            unloadCount++;
            busy.Remove(scene);
            Debug.Log("[SNStream] unloaded " + scene);
        }
    }
}
