// Spiral Nightmares - Phase 1 builder: Animator Controller from the Mixamo clips, character prefabs, and the vertical-slice scenes.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SpiralNightmares;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SNPhase1Builder
{
    const string Root = "Assets/SpiralNightmares";
    static StringBuilder log;

    static AnimationClip Clip(string n) =>
        AssetDatabase.LoadAllAssetsAtPath(Root + "/Animations/" + n + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

    [MenuItem("Spiral Nightmares/Phase1/Build All")]
    public static void BuildAll()
    {
        log = new StringBuilder();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "/Models" }))
        {
            var mp = AssetDatabase.GUIDToAssetPath(guid);
            if (mp.Contains("/Characters/")) continue;
            var mi = AssetImporter.GetAtPath(mp) as ModelImporter;
            if (mi != null && !mi.bakeAxisConversion) { mi.bakeAxisConversion = true; mi.SaveAndReimport(); }
        }
        var ctrl = BuildAnimator();
        BuildCharacterPrefab("Timmy_Archer", SNRole.Archer, ctrl, 1.6f, 0.28f);
        BuildCharacterPrefab("Kaya_Tinkerer", SNRole.Tinkerer, ctrl, 1.6f, 0.32f);
        BuildAnnexScene();
        BuildTempleScene();
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("/workspace/spiral-nightmares/_phase1/logs");
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/builder.txt", log.ToString());
        Debug.Log("[SNPhase1Builder]\n" + log);
    }

    // ---------------- Animator ----------------
    static AnimatorController BuildAnimator()
    {
        var path = Root + "/Animations/SN_Character.controller";
        AssetDatabase.DeleteAsset(path);
        var c = AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        c.AddParameter("VSpeed", AnimatorControllerParameterType.Float);
        foreach (var b in new[] { "Crouch", "Carry", "Aim", "Grounded", "Glide", "Pushing", "Pulling" }) c.AddParameter(b, AnimatorControllerParameterType.Bool);
        foreach (var t in new[] { "Jump", "Land", "PickUp", "Throw", "Shoot", "Swing", "Die" }) c.AddParameter(t, AnimatorControllerParameterType.Trigger);
        var sm = c.layers[0].stateMachine;
        var used = new HashSet<string>();

        AnimatorState S(string name, Motion m, float speed = 1f)
        {
            var s = sm.AddState(name);
            s.motion = m;
            s.speed = speed;
            if (m is AnimationClip ac) used.Add(ac.name);
            return s;
        }
        BlendTree Tree(string name, params (string clip, float th)[] items)
        {
            var bt = new BlendTree { name = name, blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(bt, c);
            foreach (var it in items) { var cl = Clip(it.clip); bt.AddChild(cl, it.th); if (cl) used.Add(cl.name); }
            return bt;
        }
        void T(AnimatorState from, AnimatorState to, float dur, params (AnimatorConditionMode mode, string p, float v)[] conds)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false; t.duration = dur; t.hasFixedDuration = true;
            foreach (var cd in conds) t.AddCondition(cd.mode, cd.v, cd.p);
        }
        void Any(AnimatorState to, float dur, params (AnimatorConditionMode mode, string p, float v)[] conds)
        {
            var t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false; t.duration = dur; t.canTransitionToSelf = false;
            foreach (var cd in conds) t.AddCondition(cd.mode, cd.v, cd.p);
        }
        void ExitTo(AnimatorState from, AnimatorState to, float exitTime, float dur)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = true; t.exitTime = exitTime; t.duration = dur;
        }
        var F = AnimatorConditionMode.If; var NF = AnimatorConditionMode.IfNot; var GT = AnimatorConditionMode.Greater; var LT = AnimatorConditionMode.Less;

        var loco = S("Locomotion", Tree("Locomotion", ("Idle", 0f), ("Walk", 0.42f), ("Run", 1f)));
        var crouch = S("Crouch", Tree("Crouch", ("Crouch_Idle", 0f), ("Crouch_Walk", 0.25f)));
        var carry = S("Carry", Tree("Carry", ("Carry_Idle", 0f), ("Carry_Move", 0.3f)));
        var aim = S("BowAim", Clip("Bow_Aim_Idle"));
        var push = S("Push", Clip("Push"));
        var pull = S("Pull", Clip("Pull"));
        var jump = S("Jump", Clip("Jump"), 1.6f);
        var fall = S("Fall", Clip("Falling_Idle"));
        var land = S("Land", Clip("Falling_To_Landing"), 1.5f);
        var glide = S("Glide", Clip("Glide_Hang"));
        var pickup = S("PickUp", Clip("Pick_Up"), 4f);
        var throwS = S("Throw", Clip("Throw"), 1.3f);
        var shoot = S("BowShoot", Clip("Bow_Shoot"));
        var swing = S("WrenchSwing", Clip("Wrench_Swing"), 1.4f);
        var death = S("Death", Clip("Death"));
        sm.defaultState = loco;

        // locomotion <-> crouch / carry / aim / push / pull
        T(loco, crouch, 0.2f, (F, "Crouch", 0));
        T(crouch, loco, 0.2f, (NF, "Crouch", 0));
        T(loco, carry, 0.2f, (F, "Carry", 0));
        T(carry, loco, 0.25f, (NF, "Carry", 0));
        T(loco, aim, 0.15f, (F, "Aim", 0));
        T(aim, loco, 0.2f, (NF, "Aim", 0));
        T(loco, push, 0.2f, (F, "Pushing", 0));
        T(push, loco, 0.2f, (NF, "Pushing", 0));
        T(loco, pull, 0.2f, (F, "Pulling", 0));
        T(pull, loco, 0.2f, (NF, "Pulling", 0));

        // air
        foreach (var g in new[] { loco, crouch, carry })
        {
            T(g, jump, 0.08f, (F, "Jump", 0));
            T(g, fall, 0.2f, (NF, "Grounded", 0), (LT, "VSpeed", -1.5f));
        }
        T(jump, fall, 0.15f, (LT, "VSpeed", -0.5f));
        ExitTo(jump, fall, 0.9f, 0.15f);
        T(jump, land, 0.1f, (F, "Grounded", 0), (GT, "VSpeed", -1f));
        T(fall, land, 0.1f, (F, "Grounded", 0));
        T(fall, glide, 0.25f, (F, "Glide", 0));
        T(jump, glide, 0.25f, (F, "Glide", 0));
        T(glide, fall, 0.25f, (NF, "Glide", 0), (NF, "Grounded", 0));
        T(glide, land, 0.15f, (F, "Grounded", 0));
        ExitTo(land, loco, 0.7f, 0.2f);
        T(land, loco, 0.15f, (GT, "Speed", 0.1f));

        // actions
        Any(pickup, 0.1f, (F, "PickUp", 0));
        ExitTo(pickup, carry, 0.85f, 0.2f);
        T(carry, throwS, 0.1f, (F, "Throw", 0));
        ExitTo(throwS, loco, 0.85f, 0.2f);
        T(aim, shoot, 0.05f, (F, "Shoot", 0));
        ExitTo(shoot, aim, 0.85f, 0.1f);
        Any(swing, 0.1f, (F, "Swing", 0));
        ExitTo(swing, loco, 0.9f, 0.15f);
        Any(death, 0.15f, (F, "Die", 0));

        // Clips not driven by the Phase 1 motor yet (wired as states for later phases: sneak, ledge, ladder, bow equip/draw, crouch-stand)
        foreach (var n in new[] { "Sneak_Walk", "Crouch_To_Stand", "Hanging_Idle_Ledge", "Climb_Ledge", "Climb_Ladder", "Bow_Equip", "Bow_Draw", "Jump_Running" })
        {
            var s = S("Lib_" + n, Clip(n));
            s.tag = "library";
        }
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        var all = Directory.GetFiles(Root + "/Animations", "*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(s => s).ToList();
        var missing = all.Where(a => !used.Contains(a)).ToList();
        log.AppendLine("Animator: " + path + " states=" + sm.states.Length + " clips referenced=" + used.Count + "/" + all.Count + (missing.Count > 0 ? " missing: " + string.Join(",", missing) : ""));
        return c;
    }

    // ---------------- Prefabs ----------------
    static void BuildCharacterPrefab(string name, SNRole role, AnimatorController ctrl, float height, float radius)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/Characters/" + name + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = name;
        var anim = go.GetComponent<Animator>();
        if (anim == null) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var cc = go.AddComponent<CharacterController>();
        // fit capsule to renderer bounds
        var rends = go.GetComponentsInChildren<Renderer>();
        var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
        float h = Mathf.Max(0.8f, b.size.y);
        cc.height = h; cc.radius = radius; cc.center = new Vector3(0, h * 0.5f, 0);
        cc.stepOffset = 0.3f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f; cc.minMoveDistance = 0f;
        var motor = go.AddComponent<SNPlayerMotor>();
        motor.role = role;
        var hand = FindDeep(go.transform, role == SNRole.Archer ? "RightHand" : "RightHand");
        var inter = go.AddComponent<SNInteractor>();
        if (hand)
        {
            var socket = new GameObject("CarrySocket").transform;
            socket.SetParent(hand, false);
            socket.position = hand.position + go.transform.forward * 0.25f + Vector3.up * 0.05f;
            inter.handSocket = socket;
        }
        // held tool from downloaded props
        var toolName = role == SNRole.Archer ? "Bow" : "Wrench";
        if (hand)
        {
            var toolSrc = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/Props/" + toolName + ".fbx");
            var tool = (GameObject)PrefabUtility.InstantiatePrefab(toolSrc);
            tool.name = "Held_" + toolName;
            tool.transform.SetParent(hand, false);
            tool.transform.localPosition = Vector3.zero;
            tool.transform.localRotation = role == SNRole.Archer ? Quaternion.Euler(0, 0, 90) : Quaternion.identity;
        }
        if (role == SNRole.Tinkerer) go.AddComponent<SNCompanionAI>();
        var no = go.AddComponent<NetworkObject>();
        var np = go.AddComponent<SNNetworkPlayer>();
        np.role = role;
        Directory.CreateDirectory(Root + "/Prefabs");
        var pp = Root + "/Prefabs/" + name + ".prefab";
        string avatarInfo = anim.avatar ? anim.avatar.name + (anim.avatar.isHuman ? "(human)" : "") : "none";
        PrefabUtility.SaveAsPrefabAsset(go, pp);
        Object.DestroyImmediate(go);
        log.AppendLine("Prefab: " + pp + " height=" + h.ToString("F2") + " avatar=" + avatarInfo + " hand=" + (hand ? hand.name : "none"));
    }

    static Transform FindDeep(Transform t, string suffix)
    {
        foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name.EndsWith(suffix)) return c;
        return null;
    }

    // ---------------- helpers ----------------
    static GameObject Place(string modelPath, string name, Vector3 pos, float yaw = 0, Transform parent = null)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (src == null) { log.AppendLine("MISSING MODEL " + modelPath); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = name;
        go.transform.position = pos;
        // keep the importer's axis-conversion rotation on the root, add yaw around world up
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * src.transform.rotation;
        if (parent) go.transform.SetParent(parent, true);
        return go;
    }

    static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static float GroundY(float x, float z, float fallback = 0f)
    {
        Physics.SyncTransforms();
        var map = GameObject.Find("DarkTemple");
        var hits = Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 60f)
            .Where(h => map == null || h.collider.transform.IsChildOf(map.transform))
            .OrderByDescending(h => h.point.y).ToList();
        // walking surface = highest map hit that is close to ground level (ignore overhead structures)
        foreach (var h in hits) if (h.point.y < 1.6f) return h.point.y;
        return fallback;
    }

    static void MakeReadable(GameObject go)
    {
        var paths = go.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh ? AssetDatabase.GetAssetPath(m.sharedMesh) : null).Where(x => !string.IsNullOrEmpty(x)).Distinct();
        foreach (var p in paths)
        {
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            if (imp != null && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
        }
    }

    // Rotate 180 degrees about the world X axis through the origin (fixes the upside-down glTF->FBX DarkTemple export).
    static void FlipUpsideDown(GameObject go)
    {
        go.transform.rotation = Quaternion.Euler(180f, 0, 0) * go.transform.rotation;
        go.transform.position = new Vector3(go.transform.position.x, -go.transform.position.y, -go.transform.position.z);
    }

    static bool GroundFacesDown(GameObject map)
    {
        var mf = map.GetComponentsInChildren<MeshFilter>().FirstOrDefault(m => m.name.StartsWith("grassyGround"));
        if (!mf) return false;
        var mesh = mf.sharedMesh;
        var verts = mesh.vertices; var norms = mesh.normals; var tris = mesh.triangles;
        float up = 0;
        for (int i = 0; i < tris.Length; i += 3)
        {
            var a = verts[tris[i]]; var b = verts[tris[i + 1]]; var c = verts[tris[i + 2]];
            float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            float ny = mf.transform.TransformDirection((norms[tris[i]] + norms[tris[i + 1]] + norms[tris[i + 2]]) / 3f).normalized.y;
            up += ny * area;
        }
        return up < 0;
    }

    static void AddMeshColliders(GameObject go)
    {
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
    }

    static void Lighting(Scene scene, Color fog, float fogDensity)
    {
        var sun = new GameObject("MoonLight");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.intensity = 0.55f; l.color = new Color(0.62f, 0.7f, 0.9f);
        l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.21f);
    }

    // ---------------- Annex (streamed additive scene) ----------------
    static void BuildAnnexScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootGo = new GameObject("Annex_MossbackRuins");
        var stair = Place(Root + "/Models/Maps/Modular/MR_Temple_Stair.fbx", "MR_Temple_Stair", new Vector3(0, 0, 26f), 180f, rootGo.transform);
        MakeReadable(stair); AddMeshColliders(stair);
        var sb = WorldBounds(stair);
        // sit the stair on y=0
        stair.transform.position += Vector3.up * (-sb.min.y);
        float[] xs = { -6.5f, 6.5f };
        foreach (var x in xs)
        {
            var col = Place(Root + "/Models/Maps/Modular/MR_Column_Whole.fbx", "MR_Column_Whole", new Vector3(x, 0, 22f), x > 0 ? 30 : -30, rootGo.transform);
            MakeReadable(col); AddMeshColliders(col);
            var cb = WorldBounds(col);
            col.transform.position += Vector3.up * (-cb.min.y);
        }
        var mirror = Place(Root + "/Models/Props/MagicMirror_Portal.fbx", "MagicMirror_Portal", new Vector3(0, 0, 30.5f), 180f, rootGo.transform);
        var mb = WorldBounds(mirror);
        mirror.transform.position += Vector3.up * (-mb.min.y + 0.2f);
        var statue = Place(Root + "/Models/Props/SpiralStatue_Jizo.fbx", "SpiralStatue_Jizo", new Vector3(1.6f, 0, 22.5f), 180f, rootGo.transform);
        var lantern = Place(Root + "/Models/Props/Lantern.fbx", "Lantern", new Vector3(-1.6f, 0, 22.5f), 0, rootGo.transform);
        var pl = new GameObject("LanternLight");
        var li = pl.AddComponent<Light>(); li.type = LightType.Point; li.range = 5f; li.intensity = 2.2f; li.color = new Color(1f, 0.72f, 0.4f);
        pl.transform.position = lantern.transform.position + Vector3.up * 0.3f;
        Directory.CreateDirectory(Root + "/Scenes");
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/SN_Phase1_StreamAnnex.unity");
        log.AppendLine("Annex scene saved: roots=" + scene.rootCount + " stairBounds=" + WorldBounds(stair).ToString("F2"));
    }

    // ---------------- Temple vertical slice ----------------
    static void BuildTempleScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var map = Place(Root + "/Models/Maps/DarkTemple.fbx", "DarkTemple_Map", Vector3.zero);
        if (GroundFacesDown(map)) { FlipUpsideDown(map); log.AppendLine("DarkTemple was upside down -> flipped"); } else log.AppendLine("DarkTemple upright");
        MakeReadable(map);
        AddMeshColliders(map);
        Physics.SyncTransforms();
        var gzs = new List<float>();
        for (int xi = -4; xi <= 4; xi++) for (int zi = -5; zi <= 2; zi++)
        {
            var hs = Physics.RaycastAll(new Vector3(xi, 30f, zi), Vector3.down, 60f).Where(h => h.collider.name.StartsWith("grassyGround")).ToList();
            if (hs.Count > 0) gzs.Add(hs.Max(h => h.point.y));
        }
        if (gzs.Count > 0) { gzs.Sort(); float med = gzs[gzs.Count / 2]; map.transform.position -= Vector3.up * med; log.AppendLine("DarkTemple flipped upright; ground samples=" + gzs.Count + " median before shift=" + med.ToString("F2")); }
        Physics.SyncTransforms();
        Lighting(scene, new Color(0.05f, 0.06f, 0.08f), 0.045f);

        // spawn point: open ground in front of the skull wall (map front faces -Z / negative Y in Blender)
        float sx = -0.7f, sz = 0.6f;
        float gy = GroundY(sx, sz);
        var archerPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Timmy_Archer.prefab");
        var tinkPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Kaya_Tinkerer.prefab");
        var archer = (GameObject)PrefabUtility.InstantiatePrefab(archerPf);
        archer.transform.position = new Vector3(sx, gy + 0.12f, sz);
        var tink = (GameObject)PrefabUtility.InstantiatePrefab(tinkPf);
        float tz = sz - 0.3f, tx = sx + 1.6f;
        tink.transform.position = new Vector3(tx, GroundY(tx, tz) + 0.12f, tz);
        var comp = tink.GetComponent<SNCompanionAI>();
        comp.target = archer.transform;

        // props on the ground
        var propsRoot = new GameObject("Props").transform;
        void Prop(string model, string name, float x, float z, float yaw, System.Action<GameObject> extra = null)
        {
            var g = Place(Root + "/Models/Props/" + model + ".fbx", name, Vector3.zero, yaw, propsRoot);
            if (!g) return;
            var b = WorldBounds(g);
            float y = GroundY(x, z);
            g.transform.position = new Vector3(x, y - b.min.y, z);
            extra?.Invoke(g);
        }
        System.Action<GameObject> pushable = g =>
        {
            var rb = g.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
            var bc = g.AddComponent<BoxCollider>();
            FitBox(g, bc);
            g.AddComponent<SNPushable>();
        };
        System.Action<GameObject> pickup = g =>
        {
            g.AddComponent<Rigidbody>().mass = 0.5f;
            var rb0 = g.GetComponent<Rigidbody>(); rb0.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var bc = g.AddComponent<BoxCollider>();
            FitBox(g, bc);
            // small pickup trigger volume so interaction reach is reliable (invisible)
            var sc = g.AddComponent<SphereCollider>(); sc.isTrigger = true;
            sc.center = bc.center; sc.radius = Mathf.Max(bc.size.x, Mathf.Max(bc.size.y, bc.size.z)) * 0.5f;
            g.AddComponent<SNPickup>();
        };
        Prop("Crate", "Crate_Pushable", 2.6f, 1.4f, 15f, pushable);
        Prop("Cart", "Cart_Pushable", -3.4f, 1.6f, -20f, pushable);
        Prop("Bottle", "Bottle_Throwable", 0.6f, -0.8f, 0f, pickup);
        Prop("Arrow", "Arrow", 1.1f, -1.0f, 40f);
        Prop("Lever", "Lever", -2.2f, -1.0f, 0f, g => { var u = g.AddComponent<SNUsable>(); u.kind = "lever"; var bc = g.AddComponent<BoxCollider>(); FitBox(g, bc); });
        Prop("Valve", "Valve", 3.8f, -0.4f, 0f, g => { var u = g.AddComponent<SNUsable>(); u.kind = "valve"; var wheel = FindDeep(g.transform, "handwheel"); u.movingPart = wheel; foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; });
        Prop("Umbrella", "Umbrella", -2.0f, 2.8f, 0f, pickup);
        Prop("Flashlight", "Flashlight", 1.9f, -1.1f, 70f, pickup);
        Prop("Lantern", "Lantern", -4.2f, -0.2f, 0f);
        Prop("Wrench", "Wrench_Spare", 0.2f, -1.4f, 20f);
        Prop("Bow", "Bow_Spare", -0.6f, -1.6f, 80f);

        // camera
        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.035f, 0.05f);
        cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<SNCameraRig>();
        camGo.transform.position = archer.transform.position + new Vector3(0f, 2.6f, -6.5f);
        camGo.transform.LookAt(archer.transform.position + Vector3.up * 0.9f);

        // systems
        var sys = new GameObject("GameSystems");
        var session = sys.AddComponent<SNCoopSession>();
        session.mode = SNGameMode.Solo;
        session.archer = archer.GetComponent<SNPlayerMotor>();
        session.tinkerer = tink.GetComponent<SNPlayerMotor>();
        session.companion = comp;
        session.archerPrefab = archerPf; session.tinkererPrefab = tinkPf;
        sys.AddComponent<PlaytimeAuditor>();
        var nmGo = new GameObject("NetworkManager");
        var nm = nmGo.AddComponent<NetworkManager>();
        var utp = nmGo.AddComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
        nm.NetworkConfig = new NetworkConfig { NetworkTransport = utp, EnableSceneManagement = false };

        // streaming: chunk marker toward the back of the temple, plus an invisible trigger volume
        var chunk = new GameObject("StreamChunk_Annex");
        chunk.transform.position = new Vector3(0, GroundY(0, 3.6f) + 1.5f, 3.6f);
        var sc = chunk.AddComponent<SNStreamChunk>();
        sc.sceneName = "SN_Phase1_StreamAnnex"; sc.loadRadius = 4.0f; sc.unloadRadius = 9f;
        var trig = chunk.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(8f, 3f, 2f);
        var st = chunk.AddComponent<SNStreamTrigger>(); st.sceneToLoad = "SN_Phase1_StreamAnnex";
        sys.AddComponent<SNLevelStreamer>();

        EditorSceneManager.SaveScene(scene, Root + "/Scenes/SN_Phase1_Temple.unity");
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Root + "/Scenes/SN_Phase1_Temple.unity", true),
            new EditorBuildSettingsScene(Root + "/Scenes/SN_Phase1_StreamAnnex.unity", true),
        };
        log.AppendLine("Temple scene saved. ground at spawn=" + gy.ToString("F2") + " archer=" + archer.transform.position.ToString("F2") + " tinkerer=" + tink.transform.position.ToString("F2"));
        var sb2 = new StringBuilder();
        foreach (var r in scene.GetRootGameObjects()) Dump(r.transform, 0, sb2);
        log.Append(sb2);
    }

    static void Dump(Transform t, int d, StringBuilder sb)
    {
        if (d > 1) return;
        sb.Append(new string(' ', d * 2)).Append(t.name).Append(" @").Append(t.position.ToString("F2")).Append(" [")
          .Append(string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name))).Append("]\n");
        foreach (Transform c in t) Dump(c, d + 1, sb);
    }

    // Fit a BoxCollider to the renderers in the object's own local space (correct for scaled / rotated roots).
    static void FitBox(GameObject g, BoxCollider bc)
    {
        bool any = false; var lb = new Bounds();
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var lp = g.transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                if (!any) { lb = new Bounds(lp, Vector3.zero); any = true; } else lb.Encapsulate(lp);
            }
        }
        foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mb = smr.localBounds;
            for (int i = 0; i < 8; i++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var lp = g.transform.InverseTransformPoint(smr.transform.TransformPoint(c));
                if (!any) { lb = new Bounds(lp, Vector3.zero); any = true; } else lb.Encapsulate(lp);
            }
        }
        bc.center = lb.center; bc.size = lb.size;
        log.AppendLine("FitBox " + g.name + " center=" + lb.center.ToString("F3") + " size=" + lb.size.ToString("F3") + " scale=" + g.transform.lossyScale.ToString("F3"));
    }
}
