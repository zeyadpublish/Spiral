// Spiral Nightmares - PlaytimeAuditor.
// Runtime: accumulates active play seconds per scene, persisted to Application.persistentDataPath/playtime_audit.json.
// Campaign target: >= 480 minutes. Editor menu: runs the Zero-Primitive check and a content inventory over the Phase 1 scenes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace SpiralNightmares
{
    [Serializable]
    public class PlaytimeRecord { public string scene; public float seconds; }

    [Serializable]
    public class PlaytimeData { public List<PlaytimeRecord> records = new List<PlaytimeRecord>(); public float totalSeconds; }

    public class PlaytimeAuditor : MonoBehaviour
    {
        public const float CampaignTargetMinutes = 480f;
        public static PlaytimeAuditor Instance { get; private set; }
        public PlaytimeData data = new PlaytimeData();
        public bool countOnlyWhenPlayerPresent = true;
        float saveTimer;

        public static string SavePath => Path.Combine(Application.persistentDataPath, "playtime_audit.json");

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        void Update()
        {
            if (countOnlyWhenPlayerPresent && FindAnyObjectByType<SNPlayerMotor>() == null) return;
            float dt = Time.unscaledDeltaTime;
            string scene = SceneManager.GetActiveScene().name;
            var rec = data.records.FirstOrDefault(r => r.scene == scene);
            if (rec == null) { rec = new PlaytimeRecord { scene = scene }; data.records.Add(rec); }
            rec.seconds += dt;
            data.totalSeconds += dt;
            saveTimer += dt;
            if (saveTimer > 30f) { saveTimer = 0; Save(); }
        }

        void OnApplicationQuit() { Save(); }

        public void Save() { try { File.WriteAllText(SavePath, JsonUtility.ToJson(data, true)); } catch (Exception e) { Debug.LogWarning("[PlaytimeAuditor] save failed: " + e.Message); } }

        public void Load()
        {
            try { if (File.Exists(SavePath)) data = JsonUtility.FromJson<PlaytimeData>(File.ReadAllText(SavePath)) ?? new PlaytimeData(); }
            catch { data = new PlaytimeData(); }
        }

        public float TotalMinutes => data.totalSeconds / 60f;
        public bool CampaignTargetMet => TotalMinutes >= CampaignTargetMinutes;

#if UNITY_EDITOR
        static readonly HashSet<string> PrimitiveMeshes = new HashSet<string> { "Cube", "Sphere", "Capsule", "Cylinder", "Plane", "Quad" };

        [Serializable]
        public class PrimitiveHit { public string scene; public string path; public string mesh; public string renderer; }

        [Serializable]
        public class AuditReport
        {
            public string generatedAt;
            public List<string> scenes = new List<string>();
            public int visibleRenderers;
            public int visiblePrimitiveRenderers;
            public List<PrimitiveHit> primitiveHits = new List<PrimitiveHit>();
            public int meshColliders;
            public int invisibleCollidersOrTriggers;
            public Dictionary<string, int> assetRoots = new Dictionary<string, int>();
            public List<string> characters = new List<string>();
            public List<string> animatorControllers = new List<string>();
            public int animationClipsInControllers;
            public List<string> systems = new List<string>();
            public List<string> missingScripts = new List<string>();
            public float recordedPlaytimeMinutes;
            public float campaignTargetMinutes = CampaignTargetMinutes;
            public bool zeroPrimitivePass;
            public string note;
        }

        [MenuItem("Spiral Nightmares/Phase1/Run PlaytimeAuditor")]
        public static void RunAuditMenu() { Debug.Log(RunAudit(new[] { "Assets/SpiralNightmares/Scenes/SN_Phase1_Temple.unity", "Assets/SpiralNightmares/Scenes/SN_Phase1_StreamAnnex.unity" })); }

        public static string RunAudit(string[] scenePaths)
        {
            var rep = new AuditReport { generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (box local, UTC+4)" };
            var setup = EditorSceneManager.GetActiveScene().path;
            foreach (var sp in scenePaths)
            {
                if (!File.Exists(sp)) { rep.missingScripts.Add("scene missing: " + sp); continue; }
                var scene = EditorSceneManager.OpenScene(sp, OpenSceneMode.Single);
                rep.scenes.Add(scene.name);
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        if (missing > 0) rep.missingScripts.Add(scene.name + ":" + PathOf(t) + " x" + missing);
                    }
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                        Mesh mesh = null;
                        if (r is SkinnedMeshRenderer smr) mesh = smr.sharedMesh;
                        else { var mf = r.GetComponent<MeshFilter>(); if (mf) mesh = mf.sharedMesh; }
                        if (mesh == null && !(r is ParticleSystemRenderer)) continue;
                        rep.visibleRenderers++;
                        string meshPath = mesh ? AssetDatabase.GetAssetPath(mesh) : "";
                        bool builtin = mesh && (meshPath == "Library/unity default resources" || meshPath == "Resources/unity_builtin_extra" || string.IsNullOrEmpty(meshPath));
                        if (mesh && (PrimitiveMeshes.Contains(mesh.name) && builtin || builtin))
                        {
                            rep.visiblePrimitiveRenderers++;
                            rep.primitiveHits.Add(new PrimitiveHit { scene = scene.name, path = PathOf(r.transform), mesh = mesh.name, renderer = r.GetType().Name });
                        }
                        if (mesh && !builtin)
                        {
                            string src = Path.GetFileNameWithoutExtension(meshPath);
                            rep.assetRoots[src] = rep.assetRoots.TryGetValue(src, out var n) ? n + 1 : 1;
                        }
                    }
                    rep.meshColliders += root.GetComponentsInChildren<MeshCollider>(true).Length;
                    rep.invisibleCollidersOrTriggers += root.GetComponentsInChildren<Collider>(true).Count(c => c.GetComponent<Renderer>() == null);
                    foreach (var a in root.GetComponentsInChildren<Animator>(true))
                    {
                        rep.characters.Add(scene.name + ":" + PathOf(a.transform) + " avatar=" + (a.avatar ? a.avatar.name + (a.avatar.isHuman ? "(human)" : "(generic)") : "none"));
                        if (a.runtimeAnimatorController)
                        {
                            rep.animatorControllers.Add(a.runtimeAnimatorController.name);
                            rep.animationClipsInControllers = Math.Max(rep.animationClipsInControllers, a.runtimeAnimatorController.animationClips.Distinct().Count());
                        }
                    }
                    foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                        if (mb && mb.GetType().Namespace == "SpiralNightmares") { var s = mb.GetType().Name; if (!rep.systems.Contains(s)) rep.systems.Add(s); }
                }
            }
            rep.animatorControllers = rep.animatorControllers.Distinct().ToList();
            try { if (File.Exists(SavePath)) rep.recordedPlaytimeMinutes = (JsonUtility.FromJson<PlaytimeData>(File.ReadAllText(SavePath))?.totalSeconds ?? 0) / 60f; } catch { }
            rep.zeroPrimitivePass = rep.visiblePrimitiveRenderers == 0 && rep.missingScripts.Count == 0;
            rep.note = "Playtime target (>= 480 min) applies to the full campaign; Phase 1 is a vertical slice, so playtime is reported, not gated.";
            var json = JsonUtility.ToJson(rep, true);
            // dictionary is not serialized by JsonUtility; append asset roots manually
            var extra = string.Join(", ", rep.assetRoots.OrderBy(k => k.Key).Select(k => "\"" + k.Key + "\": " + k.Value));
            json = json.TrimEnd().TrimEnd('}') + ",\n    \"assetRoots\": { " + extra + " }\n}";
            Directory.CreateDirectory("/workspace/spiral-nightmares/Logs");
            File.WriteAllText("/workspace/spiral-nightmares/Logs/PlaytimeAuditor_Phase1.json", json);
            if (!string.IsNullOrEmpty(setup) && File.Exists(setup)) EditorSceneManager.OpenScene(setup, OpenSceneMode.Single);
            return json;
        }

        static string PathOf(Transform t)
        {
            string p = t.name;
            while (t.parent) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
#endif
    }
}
