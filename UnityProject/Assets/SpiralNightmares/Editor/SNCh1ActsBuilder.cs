// Spiral Nightmares - Chapter 1 "The Sunken Necropolis", Act 1 (8 rooms) builder.
// All visible geometry is instantiated from downloaded itch.io models (see ASSET_MANIFEST.md). Only collision boxes, triggers and lights are invisible.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SpiralNightmares;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SNCh1ActsBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string C1 = Root + "/Models/Chapter1/";
    public static string ScenePath = Root + "/Scenes/SN_Ch1_Act2_SunkenNecropolis.unity";
    public static int Act = 2;
    const float T = 2.5f;
    const int NX = 48;
    const int NZ = 7;
    const float X0 = 0f;
    static float ZMin => -NZ * T / 2f; static float ZMax => NZ * T / 2f;
    static float XMax => X0 + NX * T;
    static StringBuilder log;
    static Transform roomsRoot;
    static Dictionary<int, Transform> roomRoots = new Dictionary<int, Transform>();
    static int placed, missing;

    static string[] RoomNames => Act == 2 ? new[] { "Room1_Mechanism_Antechamber", "Room2_Lever_and_Portcullis", "Room3_Crate_and_Pressure_Plate", "Room4_Drawer_Cabinet_Alcove", "Room5_Flooded_Pump_Hall", "Room6_Twin_Plates", "Room7_Doll_Storage", "Room8_Portcullis_and_Mirror" }
        : Act == 3 ? new[] { "Room1_Gauntlet_Entry", "Room2_Doll_Gravefield", "Room3_Sarcophagus_Stealth_Route", "Room4_Doll_Search", "Room5_The_Chase", "Room6_Refuge_Glass_Gallery", "Room7_Mechanisms_Under_Watch", "Room8_Portcullis_and_Mirror" }
        : new[] { "Room1_Boss_Approach", "Room2_Exhibit_Hall", "Room3_Broken_Case", "Room4_Lock_Cabinet_Room", "Room5_Boss_Hall_West", "Room6_Boss_Hall_Middle", "Room7_Boss_Hall_East", "Room8_Mirror_of_the_Necropolis" };

    static int RoomOf(float x) => Mathf.Clamp(Mathf.FloorToInt((x - X0) / 15f) + 1, 1, 8);
    static Transform ParentFor(float x)
    {
        int r = RoomOf(x);
        if (!roomRoots.TryGetValue(r, out var t))
        {
            var go = new GameObject(RoomNames[r - 1]);
            go.transform.SetParent(roomsRoot, false);
            t = go.transform; roomRoots[r] = t;
        }
        return t;
    }

    public static void BuildAct2() { Act = 2; Build(); EditorApplication.Exit(0); }
    public static void BuildAct3() { Act = 3; Build(); EditorApplication.Exit(0); }
    public static void BuildAct4() { Act = 4; Build(); EditorApplication.Exit(0); }

    public static void Build()
    {
        ScenePath = Root + "/Scenes/SN_Ch1_Act" + Act + "_SunkenNecropolis.unity";
        log = new StringBuilder();
        placed = 0; missing = 0;
        roomRoots.Clear();
        EnsureDecalFeature();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        roomsRoot = new GameObject("Ch1_Act1_Rooms").transform;

        BuildTerrain();
        if (Act == 2) { A2Room1(); A2Room2(); A2Room3(); A2Room4(); A2Room5(); A2Room6(); A2Room7(); A2Room8(); }
        else if (Act == 3) { A3Room1(); A3Room2(); A3Room3(); A3Room4(); A3Room5(); A3Room6(); A3Room7(); A3Room8(); }
        else { A4Room1(); A4Room2(); A4Room3(); A4Room4(); A4Room5(); A4Room6(); A4Room7(); A4Room8(); }
        BuildChalkTrail();
        BuildGameplay();

        Lighting();
        Directory.CreateDirectory(Root + "/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        log.AppendLine($"Scene saved {ScenePath}. placed={placed} missing={missing}");
        Directory.CreateDirectory("/workspace/spiral-nightmares/_ch1/logs");
        File.WriteAllText("/workspace/spiral-nightmares/_ch1/logs/builder.txt", log.ToString());
        AssetDatabase.SaveAssets();
        Debug.Log("[SNCh1Act1Builder]\n" + log);
    }

    static GameObject Place(string model, string name, Vector3 pos, float yaw = 0, Transform parent = null, float scale = 1f)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(C1 + model + ".fbx");
        if (src == null) { log.AppendLine("MISSING MODEL " + model); missing++; return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * src.transform.rotation;
        if (scale != 1f) go.transform.localScale = src.transform.localScale * scale;
        go.transform.SetParent(parent ? parent : ParentFor(pos.x), true);
        ApplyOverrides(go, model);
        placed++;
        return go;
    }
    static GameObject PlaceProp(string path, string name, Vector3 pos, float yaw, Transform parent)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (src == null) { log.AppendLine("MISSING MODEL " + path); missing++; return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * src.transform.rotation;
        go.transform.SetParent(parent ? parent : ParentFor(pos.x), true);
        placed++;
        return go;
    }
    static void ApplyOverrides(GameObject go, string model)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials; bool ch = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                string mn = mats[i].name.Replace(" (Instance)", "");
                var o = AssetDatabase.LoadAssetAtPath<Material>(C1 + "Materials/" + model + "__" + mn + ".mat");
                if (o) { mats[i] = o; ch = true; }
            }
            if (ch) r.sharedMaterials = mats;
        }
    }

    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
    static void Snap(GameObject go, float x, float z, float bottomY)
    {
        if (!go) return;
        var b = WB(go);
        go.transform.position += new Vector3(x - b.center.x, bottomY - b.min.y, z - b.center.z);
    }
    static void SnapTop(GameObject go, float x, float z, float topY)
    {
        if (!go) return;
        var b = WB(go);
        go.transform.position += new Vector3(x - b.center.x, topY - b.max.y, z - b.center.z);
    }
    static void Collide(GameObject go)
    {
        if (!go) return;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
    }
    static GameObject Prop(string model, string name, float x, float z, float yaw = 0, float bottomY = 0f, bool collide = true, Transform parent = null, float scale = 1f)
    {
        var g = Place(model, name, Vector3.zero, yaw, parent, scale);
        Snap(g, x, z, bottomY);
        if (parent == null && g) g.transform.SetParent(ParentFor(x), true);
        if (collide) Collide(g);
        return g;
    }
    static GameObject Box(string name, Vector3 center, Vector3 size, bool trigger = false, Transform parent = null)
    {
        var g = new GameObject(name);
        g.transform.position = center;
        var bc = g.AddComponent<BoxCollider>();
        bc.size = size; bc.isTrigger = trigger;
        if (parent) g.transform.SetParent(parent, true);
        return g;
    }
    static void PointLight(string name, Vector3 pos, Color c, float range, float intensity, Transform parent = null)
    {
        var g = new GameObject(name);
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
        g.transform.position = pos;
        if (parent) g.transform.SetParent(parent, true);
    }
    static void FitBoxWorld(GameObject g, BoxCollider bc)
    {
        var b = WB(g);
        bc.center = g.transform.InverseTransformPoint(b.center);
        var ls = g.transform.lossyScale;
        bc.size = new Vector3(b.size.x / Mathf.Abs(ls.x), b.size.y / Mathf.Abs(ls.y), b.size.z / Mathf.Abs(ls.z));
    }

    static float TileX(int i) => X0 + (i + 0.5f) * T;
    static float TileZ(int j) => ZMin + (j + 0.5f) * T;

    static void BuildTerrain()
    {
        var terrain = new GameObject("Terrain_Floors_Water_Walls").transform;
        for (int i = 0; i < NX; i++)
        {
            for (int j = 0; j < NZ; j++)
            {
                float x = TileX(i), z = TileZ(j);
                string m = ((i + j) % 3 == 0) ? "SH_floor_slabs_b" : "SH_floor_slabs";
                if ((i * 7 + j * 3) % 11 == 0) m = "SH_floor_cracked";
                if (i < 18 && (i + j) % 5 == 0) m = "SH_floor_moss";
                if (i >= 18 && (i * 3 + j) % 9 == 0) m = "SH_floor_cobble";
                var f = Place(m, $"Floor_{i}_{j}", Vector3.zero, 90f * ((i + j) % 4), terrain);
                SnapTop(f, x, z, 0f);
                Collide(f);
                bool water = (i >= 5 && i <= 15) || (i >= 24 && i <= 29 && j <= 2) || (i >= 41 && i <= 44 && j <= 1);
                if (water)
                {
                    var w = Place("SH_water", $"Water_{i}_{j}", Vector3.zero, 0, terrain);
                    SnapTop(w, x, z, 0.05f);
                }
            }
        }
        for (int i = 0; i < NX; i++)
        {
            float x = TileX(i);
            string m = (i % 6 == 2) ? "SH_wall_cracked" : (i % 9 == 5 ? "SH_wall_broken" : "SH_wall");
            if (i >= 31 && i <= 40 && i % 2 == 0) m = "SH_wall_niche_small";
            var w = Place(m, $"BackWall_{i}", Vector3.zero, 180f, terrain);
            Snap(w, x, ZMax + 0.3f, -0.05f);
            Collide(w);
            if (i >= 18)
            {
                var w2 = Place("SH_wall", $"BackWallUpper_{i}", Vector3.zero, 180f, terrain);
                Snap(w2, x, ZMax + 0.3f, 2.45f);
            }
        }
        for (int i = 0; i < NX; i++)
        {
            float x = TileX(i);
            GameObject w;
            if (i < 18) w = Place("OG_Wall_Stone", $"FrontWall_{i}", Vector3.zero, 0f, terrain);
            else w = Place("SH_wall_half", $"FrontRail_{i}", Vector3.zero, 0f, terrain);
            Snap(w, x, ZMin - 0.3f, -0.05f);
            Collide(w);
        }
        for (int j = 0; j < NZ; j++)
        {
            var a = Place("SH_wall", $"WestWall_{j}", Vector3.zero, 90f, terrain);
            Snap(a, X0 - 0.3f, TileZ(j), -0.05f); Collide(a);
            var b = Place("SH_wall", $"EastWall_{j}", Vector3.zero, 90f, terrain);
            Snap(b, XMax + 0.3f, TileZ(j), -0.05f); Collide(b);
        }
        var bnd = new GameObject("InvisibleBoundaries").transform;
        Box("Bound_Front", new Vector3((X0 + XMax) / 2f, 3f, ZMin - 0.35f), new Vector3(XMax - X0 + 4f, 8f, 0.5f), false, bnd);
        Box("Bound_Back", new Vector3((X0 + XMax) / 2f, 3f, ZMax + 0.35f), new Vector3(XMax - X0 + 4f, 8f, 0.5f), false, bnd);
        Box("Bound_West", new Vector3(X0 - 0.3f, 3f, 0), new Vector3(0.5f, 8f, ZMax - ZMin + 4f), false, bnd);
        Box("Bound_East", new Vector3(XMax + 0.3f, 3f, 0), new Vector3(0.5f, 8f, ZMax - ZMin + 4f), false, bnd);
    }

    // ---------------- helpers for mechanisms ----------------
    static GameObject PushCrate(string name, float x, float z, float scale = 0.55f)
    {
        var crate = Place("SH_crate", name, Vector3.zero, 8f, null, scale);
        Snap(crate, x, z, 0f);
        var rb = crate.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var bc = crate.AddComponent<BoxCollider>(); FitBoxWorld(crate, bc);
        crate.AddComponent<SNPushable>();
        return crate;
    }
    static GameObject PullCabinet(string name, float x, float z, float yaw, Vector3 axis)
    {
        var cab = Place("TQ_ArtifactDrawerCabinet", name, Vector3.zero, yaw, null, 1.3f);
        Snap(cab, x, z, 0f);
        var rb = cab.AddComponent<Rigidbody>(); rb.mass = 20f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var bc = cab.AddComponent<BoxCollider>(); FitBoxWorld(cab, bc);
        var pull = cab.AddComponent<SNPullable>();
        var handle = new GameObject(name + "_Handle").transform;
        handle.SetParent(cab.transform, true);
        var cb = WB(cab);
        handle.position = new Vector3(cb.center.x, cb.min.y + cb.size.y * 0.55f, cb.center.z);
        pull.handle = handle;
        pull.slideAxis = axis;
        return cab;
    }
    static SNUsable Lever(string name, float x, float z, float yaw = 180f)
    {
        var lever = PlaceProp(Root + "/Models/Props/Lever.fbx", name, Vector3.zero, yaw, ParentFor(x));
        Snap(lever, x, z, 0f);
        var u = lever.AddComponent<SNUsable>(); u.kind = "lever";
        var bc = lever.AddComponent<BoxCollider>(); FitBoxWorld(lever, bc);
        return u;
    }
    static SNPressurePlate Plate(string name, float x, float z)
    {
        var root = new GameObject(name);
        root.transform.SetParent(ParentFor(x), true);
        root.transform.position = new Vector3(x, 0f, z);
        var cap = Place("SH_floor_grate", name + "_Cap", Vector3.zero, 0f, root.transform);
        SnapTop(cap, x, z, 0.07f);
        var pl = root.AddComponent<SNPressurePlate>();
        pl.cap = cap.transform;
        var bc = root.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(2.2f, 0.8f, 2.2f);
        return pl;
    }
    // Divider wall across the corridor at x, with an arched opening at lane z=0 closed by a gate.
    static Transform Divider(float x, string gateModel, string gateName, float gateScale = 1f)
    {
        var p = ParentFor(x + 1f);
        for (int j = 0; j < NZ; j++)
        {
            float z = TileZ(j);
            if (j == 3) continue;
            var w = Place("SH_wall", $"Divider_{x:F0}_{j}", Vector3.zero, 90f, p);
            Snap(w, x, z, -0.05f); Collide(w);
            var w2 = Place("SH_wall", $"DividerUpper_{x:F0}_{j}", Vector3.zero, 90f, p);
            Snap(w2, x, z, 2.45f);
        }
        var arch = Place("SH_wall_arch", $"DividerArch_{x:F0}", Vector3.zero, 90f, p);
        Snap(arch, x, TileZ(3), -0.05f);
        Collide(arch);
        var pc = Place(gateModel, gateName, Vector3.zero, 90f, p, gateScale);
        Snap(pc, x, TileZ(3), -0.05f);
        var pcb = WB(pc);
        if (pcb.size.x > pcb.size.z) { pc.transform.rotation = Quaternion.Euler(0, 90f, 0) * pc.transform.rotation; Snap(pc, x, TileZ(3), -0.05f); }
        Collide(pc);
        return pc.transform;
    }
    static SNActGate GateLink(Transform gate, SNUsable[] levers, SNPressurePlate[] plates)
    {
        var g = gate.gameObject.AddComponent<SNActGate>();
        g.gate = gate; g.levers = levers ?? new SNUsable[0]; g.plates = plates ?? new SNPressurePlate[0];
        return g;
    }
    static SNGiantDoll Doll(string name, float x, float z, float scale, float yaw, SNGiantDoll.Mood mood)
    {
        var d = Place("DOLL_ichimatsu", name, Vector3.zero, yaw, null, scale);
        Snap(d, x, z, 0f);
        var doll = d.AddComponent<SNGiantDoll>();
        doll.mood = mood;
        var b = WB(d);
        doll.eyeHeight = b.size.y * 0.85f;
        doll.catchDistance = Mathf.Max(1.4f, b.size.x * 0.45f);
        Collide(d);
        foreach (var c in d.GetComponentsInChildren<Collider>()) c.isTrigger = true; // children are caught, not blocked
        return doll;
    }
    static Transform[] Waypoints(string prefix, params Vector3[] pts)
    {
        var root = new GameObject(prefix).transform;
        var arr = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            var g = new GameObject(prefix + "_" + i);
            g.transform.SetParent(root, false);
            g.transform.position = pts[i];
            arr[i] = g.transform;
        }
        return arr;
    }
    static void Mirror(float x, string next)
    {
        var p = ParentFor(x);
        var mirror = PlaceProp(Root + "/Models/Props/MagicMirror_Portal.fbx", "MagicMirror_Portal", Vector3.zero, 180f, p);
        Snap(mirror, x, 6.5f, 0f);
        Collide(mirror);
        PointLight("MirrorLight", WB(mirror).center + new Vector3(0, 0.5f, -1.5f), new Color(0.6f, 0.8f, 1f), 8f, 3.5f, p);
        var exit = Box("ActExit_Trigger", new Vector3(x - 0.5f, 1.5f, 4.5f), new Vector3(4f, 3f, 4f), true, p);
        var ae = exit.AddComponent<SNActExit>();
        if (!string.IsNullOrEmpty(next)) { var fl = exit.AddComponent<SNActFlow>(); fl.exit = ae; fl.nextScene = next; }
    }

    // ======================= ACT 2 : Mechanisms =======================
    static void A2Room1()
    {
        Prop("SH_stairs", "EntryStairs_A2R1", 3.0f, 5.5f, 180f);
        Prop("SH_pillar", "Pillar_A2R1a", 6.0f, 7.0f);
        Prop("OG_Lantern_Post", "LanternPost_A2R1", 9.0f, 6.0f);
        PointLight("LanternLight_A2R1", new Vector3(9.0f, 2.6f, 5.8f), new Color(1f, 0.72f, 0.42f), 7f, 3f);
        Prop("SH_barrel", "Barrel_A2R1", 11.5f, -6.0f, 20f, 0f, true, null, 0.6f);
        Prop("KN_debris", "Debris_A2R1", 13.0f, 4.5f, 40f, 0f, false);
    }
    static void A2Room2()
    {
        // lever opens the gate at x=30
        Lever("Lever_Gate_A2R2", 25.5f, 3.0f);
        Prop("SH_scaffold", "Scaffold_A2R2", 20.0f, 6.0f, 0f, 0f, true, null, 1f);
        Prop("SH_crate", "CrateScenery_A2R2", 17.5f, -6.0f, 15f, 0f, true, null, 0.6f);
        Prop("SH_pillar", "Pillar_A2R2", 28.0f, 7.0f);
        var gate = Divider(30f, "SH_portcullis", "Portcullis_A2R2");
        GateLink(gate, new[] { GameObject.Find("Lever_Gate_A2R2").GetComponent<SNUsable>() }, null);
    }
    static void A2Room3()
    {
        // push the crate (no handle) onto the plate to raise the gate at x=45
        PushCrate("Crate_Pushable_A2R3", 35.0f, -2.5f);
        var plate = Plate("Plate_A2R3", 41.0f, 2.6f);
        var gate = Divider(45f, "OG_Gate_Iron", "IronGate_A2R3");
        GateLink(gate, null, new[] { plate });
        Prop("SH_pillar_broken", "PillarBroken_A2R3", 38.0f, 6.8f, 20f);
        Prop("SH_rope_coil", "RopeCoil_A2R3", 33.0f, 5.5f, 0f, 0f, false);
    }
    static void A2Room4()
    {
        // pull the drawer cabinet (handles) away from the drain lever alcove
        PullCabinet("DrawerCabinet_Pullable_A2R4", 52.0f, 4.2f, 180f, Vector3.forward);
        Lever("Lever_Gate_A2R4", 53.0f, 6.6f);
        var gate = Divider(60f, "SH_portcullis", "Portcullis_A2R4");
        GateLink(gate, new[] { GameObject.Find("Lever_Gate_A2R4").GetComponent<SNUsable>() }, null);
        Prop("SH_ladder", "Ladder_A2R4", 47.5f, 7.2f, 180f, 0f, false, null, 1f);
        Prop("KN_crypt_small", "CryptSmall_A2R4", 57.0f, -5.8f, 180f);
    }
    static void A2Room5()
    {
        Prop("SH_wall_outlet", "WaterOutlet_A2R5", 66.0f, 8.2f, 180f, 0f, false);
        Prop("SH_sarcophagus", "Sarcophagus_A2R5", 64.0f, -5.5f, 90f);
        Prop("SH_sarcophagus_open", "SarcophagusOpen_A2R5", 70.0f, -5.5f, 90f);
        PushCrate("Crate_Pushable_A2R5", 66.5f, 1.5f);
        Prop("HK_lantern_hanging", "HangingLantern_A2R5", 68.0f, 3.0f, 0f, 3.6f, false, null, 0.5f);
        PointLight("LanternLight_A2R5", new Vector3(68.0f, 3.4f, 3.0f), new Color(1f, 0.7f, 0.4f), 7f, 3f);
    }
    static void A2Room6()
    {
        // two plates: a crate on one, a child standing on the other
        var p1 = Plate("Plate_A2R6a", 79.0f, -3.0f);
        var p2 = Plate("Plate_A2R6b", 79.0f, 3.0f);
        PushCrate("Crate_Pushable_A2R6", 76.5f, -5.5f);
        var gate = Divider(83f, "SH_door", "StoneDoor_A2R6", 0.62f);
        GateLink(gate, null, new[] { p1, p2 });
        Prop("SH_pillar", "Pillar_A2R6", 81.0f, 7.0f);
        Prop("SH_plank_stack", "Planks_A2R6", 76.0f, 6.2f, 0f, 0f, true, null, 0.7f);
    }
    static void A2Room7()
    {
        GlassCase("GlassCase_A2R7", 90.0f, 5.0f, 180f, true, false);
        Prop("SH_chest", "Chest_Scenery_A2R7", 95.0f, -5.8f, 180f);
        // GB-6: decorative ichimatsu doll removed
        Prop("SH_bone_pile", "BonePile_A2R7", 99.0f, -6.0f, 0f, 0f, false);
    }
    static void A2Room8()
    {
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var gate = Divider(111f, "SH_portcullis", "Portcullis");
        GateLink(gate, new[] { GameObject.Find("Lever_Portcullis").GetComponent<SNUsable>() }, null);
        PushCrate("Crate_Pushable", 105.5f, -3.8f);
        Mirror(117.0f, "SN_Ch1_Act3_SunkenNecropolis");
        Prop("SH_pillar", "Pillar_A2R8a", 114.0f, 7.2f);
        Prop("SH_pillar", "Pillar_A2R8b", 119.0f, 7.2f);
    }

    // ======================= ACT 3 : Gauntlet =======================
    static void A3Room1()
    {
        Prop("LG_stone_arch", "StoneArch_A3R1", 4.0f, 0.5f, 90f);
        Prop("OG_Tree_Dead_A", "DeadTree_A3R1", 9.0f, 6.2f, 20f, -0.1f, false);
        Prop("SH_rubble", "Rubble_A3R1", 12.0f, -6.0f, 10f);
        PointLight("LanternLight_A3R1", new Vector3(6.5f, 2.6f, 5.6f), new Color(1f, 0.72f, 0.42f), 7f, 3f);
        Prop("OG_Lantern_Post", "LanternPost_A3R1", 6.5f, 5.8f);
    }
    static void A3Room2()
    {
        // doll patrol across the gravefield; headstones are cover
        string[] hs = { "OG_Headstone_Gothic", "OG_Headstone_Rounded", "OG_Headstone_Small", "OG_Headstone_Gothic", "OG_Headstone_Broken" };
        for (int c = 0; c < 5; c++)
        {
            Prop(hs[c], $"Headstone_A3R2_a{c}", 16.5f + c * 2.6f, 4.6f, 180f);
            Prop(hs[(c + 2) % 5], $"Headstone_A3R2_b{c}", 17.5f + c * 2.6f, -4.8f, 0f);
        }
        Prop("OG_Grave_Table", "GraveTable_A3R2", 23.0f, 2.4f, 0f, 0f, true, null, 1f);
        var doll = Doll("GiantDoll_Patrol_A3R2", 22.0f, 6.0f, 4.5f, 180f, SNGiantDoll.Mood.Patrol);
        doll.waypoints = Waypoints("DollPath_A3R2", new Vector3(18f, 0, 2.5f), new Vector3(28f, 0, 2.5f));
        var ret2 = doll.gameObject.AddComponent<SNDollCatchReturn>(); ret2.doll = doll;
        var sp2 = new GameObject("SafeSpot_A3R2").transform; sp2.position = new Vector3(15.5f, 0.15f, 0f); ret2.safeSpot = sp2;
        doll.viewDistance = 10f;
    }
    static void A3Room3()
    {
        // crouch route: low crypt slab overhead between the lane and the back wall is decoration; the stealth route is behind the sarcophagi
        Prop("SH_sarcophagus", "Sarcophagus_A3R3a", 34.0f, 3.0f, 0f);
        Prop("SH_sarcophagus", "Sarcophagus_A3R3b", 38.0f, 3.0f, 0f);
        Prop("SH_sarcophagus_open", "SarcophagusOpen_A3R3", 42.0f, 3.0f, 0f);
        Prop("SH_coffin", "Coffin_A3R3", 37.0f, -5.5f, 90f);
        Prop("SH_pillar", "Pillar_A3R3", 44.0f, 7.0f);
    }
    static void A3Room4()
    {
        var doll = Doll("GiantDoll_Search_A3R4", 52.0f, -2.0f, 5f, 90f, SNGiantDoll.Mood.Patrol);
        doll.waypoints = Waypoints("DollPath_A3R4", new Vector3(48f, 0, -1f), new Vector3(57f, 0, 2f));
        var ret4 = doll.gameObject.AddComponent<SNDollCatchReturn>(); ret4.doll = doll;
        var sp4 = new GameObject("SafeSpot_A3R4").transform; sp4.position = new Vector3(45.5f, 0.15f, -3f); ret4.safeSpot = sp4;
        Prop("OG_Mausoleum", "Crypt_A3R4", 50.0f, 6.0f, 180f);
        Prop("LG_mausoleum_dome", "Mausoleum_A3R4", 56.5f, 5.6f, 180f);
        Prop("OG_Grave_Railed", "RailedGrave_A3R4", 53.0f, -5.5f);
        GlassCase("GlassCase_A3R4", 58.0f, -5.0f, 0f, true, false);
    }
    static void A3Room5()
    {
        // chase: the doll waits dormant, wakes when the children pass x=62
        var doll = Doll("GiantDoll_Chase_A3R5", 63.0f, 5.5f, 5f, 180f, SNGiantDoll.Mood.Dormant);
        doll.waypoints = Waypoints("DollPath_A3R5", new Vector3(64f, 0, 0f), new Vector3(74f, 0, 0f));
        var wake = Box("DollWake_Trigger_A3R5", new Vector3(62.5f, 2f, 0f), new Vector3(1f, 5f, 16f), true);
        var w = wake.AddComponent<SNDollWake>(); w.doll = doll;
        Prop("SH_pillar_broken", "PillarBroken_A3R5", 67.0f, -5.5f, 30f);
        Prop("SH_pillar", "Pillar_A3R5", 72.0f, 6.8f);
        Prop("KN_debris", "Debris_A3R5", 70.0f, 5.0f, 0f, 0f, false);
    }
    static void A3Room6()
    {
        // refuge: glass gallery, doll does not enter past x=76 (turn-back point)
        GlassCase("GlassCase_A3R6a", 79.0f, 5.0f, 180f, true, false);
        GlassCase("GlassCase_A3R6b", 86.0f, 5.0f, 180f, false, true);
        Prop("SH_stone_bench", "Bench_A3R6", 82.0f, -5.5f, 0f);
        PointLight("RefugeLight_A3R6", new Vector3(82.0f, 3.5f, 0f), new Color(0.75f, 0.9f, 1f), 8f, 2.5f);
    }
    static void A3Room7()
    {
        PushCrate("Crate_Pushable_A3R7", 93.0f, -2.0f);
        PullCabinet("DrawerCabinet_Pullable_A3R7", 98.0f, 4.5f, 180f, Vector3.forward);
        Prop("HK_shrine", "DollShrine_A3R7", 101.0f, 6.0f, 180f, 0f, true, null, 0.6f);
        Prop("SH_skeleton", "Skeleton_A3R7", 96.0f, -5.6f, 100f, 0f, false);
    }
    static void A3Room8()
    {
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var gate = Divider(111f, "SH_portcullis", "Portcullis");
        GateLink(gate, new[] { GameObject.Find("Lever_Portcullis").GetComponent<SNUsable>() }, null);
        Mirror(117.0f, "SN_Ch1_Act4_SunkenNecropolis");
        Prop("SH_pillar", "Pillar_A3R8a", 114.0f, 7.2f);
        Prop("SH_pillar", "Pillar_A3R8b", 119.0f, 7.2f);
        // GB-6: decorative ichimatsu doll removed
    }

    // ======================= ACT 4 : Boss and Mirror =======================
    static void A4Room1()
    {
        Prop("LG_stone_arch", "StoneArch_A4R1", 4.0f, 0.0f, 90f, 0f, true, null, 1f);
        Prop("HK_post_lantern", "LanternPost_A4R1", 8.0f, 6.0f, 0f, 0f, true, null, 0.5f);
        PointLight("LanternLight_A4R1", new Vector3(8.0f, 3.0f, 5.6f), new Color(1f, 0.72f, 0.42f), 7f, 3f);
        Prop("SH_candles", "Candles_A4R1", 11.0f, -5.5f, 0f, 0f, false);
    }
    static void A4Room2()
    {
        GlassCase("GlassCase_A4R2a", 19.0f, 5.0f, 180f, true, false);
        GlassCase("GlassCase_A4R2b", 26.0f, 5.0f, 180f, true, false);
        Prop("SH_pillar", "Pillar_A4R2", 23.0f, 7.2f);
    }
    static void A4Room3()
    {
        GlassCase("GlassCase_A4R3", 35.0f, 5.0f, 180f, true, true);
        Prop("SH_altar", "Altar_A4R3", 41.0f, 5.2f, 180f);
        // GB-6: decorative ichimatsu doll removed
        Prop("SH_skeleton", "Skeleton_A4R3", 38.0f, -5.6f, 20f, 0f, false);
    }
    static void A4Room4()
    {
        Prop("LG_crypt", "Crypt_A4R4", 50.0f, 6.0f, 180f);
        Prop("SH_sarcophagus", "Sarcophagus_A4R4", 55.0f, -5.5f, 90f);
        PullCabinet("DrawerCabinet_Pullable_A4R4", 52.0f, -3.6f, 180f, Vector3.right);
        Prop("SH_pillar", "Pillar_A4R4", 58.0f, 7.2f);
    }
    static void A4Room5() { BossHall(); }
    static void A4Room6() { }
    static void A4Room7() { }
    static void A4Room8() { }

    static void BossHall()
    {
        var root = new GameObject("Boss_GiantDoll").transform;
        // three glass cases with the doll's exhibits along the back wall
        GlassCase("GlassCase_A4Boss_a", 66.0f, 5.2f, 180f, true, false);
        GlassCase("GlassCase_A4Boss_b", 80.0f, 5.2f, 180f, true, false);
        GlassCase("GlassCase_A4Boss_c", 92.0f, 5.2f, 180f, true, false);
        // three case locks: drawer cabinets with handles, pulled south
        var l1 = PullCabinet("CaseLock_Pullable_1", 66.0f, 2.2f, 0f, Vector3.forward);
        var l2 = PullCabinet("CaseLock_Pullable_2", 80.0f, 2.2f, 0f, Vector3.forward);
        var l3 = PullCabinet("CaseLock_Pullable_3", 92.0f, 2.2f, 0f, Vector3.forward);
        // cover: sarcophagi and pillars
        Prop("SH_sarcophagus", "Cover_Sarcophagus_1", 72.0f, 1.2f, 0f);
        Prop("SH_sarcophagus", "Cover_Sarcophagus_2", 86.0f, 1.2f, 0f);
        Prop("SH_pillar", "Cover_Pillar_1", 76.0f, -1.0f);
        Prop("SH_pillar", "Cover_Pillar_2", 89.0f, -1.0f);
        // phase 2: heavy stone block (pushable, no handle) and floor plate under the hanging anchor weight
        var block = PushCrate("StoneBlock_Pushable_Boss", 70.0f, -6.2f, 0.7f);
        var plate = Plate("Plate_Boss", 96.0f, -3.5f);
        Prop("SH_anchor", "HangingWeight_Boss", 96.0f, -3.5f, 0f, 4.2f, false, null, 1f);

        var doll = Doll("GiantDoll_Boss", 84.0f, 0.5f, 7f, 180f, SNGiantDoll.Mood.Patrol);
        doll.waypoints = Waypoints("DollPath_Boss", new Vector3(66f, 0, -0.5f), new Vector3(80f, 0, -0.5f), new Vector3(94f, 0, -0.5f));
        doll.viewDistance = 11f;

        var gate = Divider(111f, "SH_portcullis", "Portcullis");
        Mirror(117.0f, null);
        var bf = root.gameObject.AddComponent<SNBossFight>();
        bf.doll = doll;
        bf.locks = new[] { l1.GetComponent<SNPullable>(), l2.GetComponent<SNPullable>(), l3.GetComponent<SNPullable>() };
        bf.block = block.GetComponent<SNPushable>();
        bf.plate = plate;
        var ag = GateLink(gate, null, null);
        ag.bossLock = bf;
        bf.exitGate = ag;
        var cp = new GameObject("BossCheckpoint").transform;
        cp.position = new Vector3(62.0f, 0.15f, -1f);
        bf.checkpoint = cp;
        Prop("SH_pillar", "Pillar_A4R8a", 114.0f, 7.2f);
        Prop("SH_pillar", "Pillar_A4R8b", 119.0f, 7.2f);
    }

    static void GlassCase(string name, float x, float z, float yaw, bool withDoll, bool brokenTank)
    {
        var parent = ParentFor(x);
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        var stand = Place("PS_tank_stand", name + "_Stand", Vector3.zero, yaw, root);
        Snap(stand, x, z, 0f); Collide(stand);
        float standTop = WB(stand).max.y;
        GameObject tank = null;
        if (!brokenTank)
        {
            tank = Place("PS_fish_tank_large", name + "_GlassTank", Vector3.zero, yaw, root);
            Snap(tank, x, z, standTop); Collide(tank);
        }
        var ped = Place("TQ_QuartzStudyPedestal", name + "_DisplayCase", Vector3.zero, yaw, root);
        Snap(ped, x + 3.0f, z + 0.2f, 0f); Collide(ped);
        foreach (var t in ped.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Reconstructed quartz") || t.name.StartsWith("Original cast quartz")) t.gameObject.SetActive(false);
        // GB-6: decorative ichimatsu dolls removed from the glass cases
        PointLight(name + "_Light", new Vector3(x + 1.5f, 4.6f, z - 1.2f), new Color(0.75f, 0.9f, 1f), 6f, 2.4f, root);
    }

    static Material chalkMat;
    static void EnsureChalkMat()
    {
        if (chalkMat != null) return;
        var sh = Shader.Find("Shader Graphs/Decal");
        chalkMat = AssetDatabase.LoadAssetAtPath<Material>(C1 + "Materials/ChalkHandprint.mat");
        if (chalkMat == null)
        {
            chalkMat = new Material(sh);
            AssetDatabase.CreateAsset(chalkMat, C1 + "Materials/ChalkHandprint.mat");
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(C1 + "Textures/ChalkHandprint_from_PSXSurfaces_blood_handprint.png");
        if (chalkMat.HasProperty("Base_Map")) chalkMat.SetTexture("Base_Map", tex);
        if (chalkMat.HasProperty("_BaseMap")) chalkMat.SetTexture("_BaseMap", tex);
        log.AppendLine("Chalk material shader=" + chalkMat.shader.name + " tex=" + (tex ? tex.name : "null") + " props=" + string.Join(",", chalkMat.GetTexturePropertyNames()));
        EditorUtility.SetDirty(chalkMat);
    }

    static void AddDecal(string name, Vector3 pos, Quaternion rot, float size, Transform parent)
    {
        EnsureChalkMat();
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.rotation = rot;
        var dp = g.AddComponent<UnityEngine.Rendering.Universal.DecalProjector>();
        dp.material = chalkMat;
        dp.size = new Vector3(size, size * 1.15f, 1.2f);
        dp.pivot = Vector3.zero;
    }

    static void BuildChalkTrail()
    {
        var root = new GameObject("Ren_Chalk_Handprints").transform;
        root.SetParent(roomsRoot, false);
        float wallFace = ZMax - 0.03f;
        // projector projects along its forward axis; face the wall (forward = +Z)
        Quaternion wallRot(float roll) => Quaternion.Euler(0, 0, roll);
        void Wall(string nm, float x, float y, float roll) => AddDecal(nm, new Vector3(x, y, wallFace - 0.35f), wallRot(roll), 0.62f, root);
        void FloorPrint(string nm, float x, float z, float roll) => AddDecal(nm, new Vector3(x, 0.3f, z), Quaternion.Euler(90f, 0, roll), 0.58f, root);

        FloorPrint("Chalk_R1_floor_1", 5.0f, -0.5f, 80f);
        FloorPrint("Chalk_R1_floor_2", 6.2f, -0.2f, 95f);
        Wall("Chalk_R1_wall_1", 9.0f, 0.9f, 10f);
        Wall("Chalk_R2_wall_1", 18.5f, 1.0f, -8f);
        Wall("Chalk_R2_wall_2", 24.0f, 0.8f, 15f);
        Wall("Chalk_R3_wall_1", 33.5f, 1.1f, 0f);
        FloorPrint("Chalk_R3_floor_1", 38.0f, 0.5f, 85f);
        Wall("Chalk_R4_wall_1", 48.0f, 0.9f, 12f);
        Wall("Chalk_R4_wall_2", 53.5f, 1.2f, -10f);
        Wall("Chalk_R5_wall_1", 63.5f, 0.8f, 5f);
        FloorPrint("Chalk_R5_floor_1", 67.0f, -1.0f, 90f);
        Wall("Chalk_R6_wall_1", 78.5f, 1.0f, -6f);
        Wall("Chalk_R6_wall_2", 83.0f, 0.7f, 20f);
        Wall("Chalk_R7_wall_1", 94.0f, 0.9f, 0f);
        FloorPrint("Chalk_R7_floor_1", 98.0f, 1.0f, 80f);
        Wall("Chalk_R8_wall_1", 114.5f, 1.0f, 8f);
        Wall("Chalk_R8_wall_2", 116.5f, 0.8f, -12f);
    }

    static void BuildGameplay()
    {
        var archerPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Timmy_Archer.prefab");
        var tinkPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Kaya_Tinkerer.prefab");
        var archer = (GameObject)PrefabUtility.InstantiatePrefab(archerPf);
        archer.transform.position = new Vector3(2.0f, 0.15f, -1.0f);
        var tink = (GameObject)PrefabUtility.InstantiatePrefab(tinkPf);
        tink.transform.position = new Vector3(1.0f, 0.15f, -2.6f);
        var comp = tink.GetComponent<SNCompanionAI>();
        comp.target = archer.transform;

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.035f, 0.045f);
        cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 220f;
        var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camGo.transform.position = archer.transform.position + new Vector3(-6f, 7.5f, -17f);
        camGo.transform.LookAt(archer.transform.position + Vector3.up * 1.2f);
        BuildDioramaSurround();
        BuildForegroundSilhouettes(camGo.transform);
        SetupDioramaDepthOfField();
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<SNCameraRig>();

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

        var rt = new GameObject("RoomTriggers").transform;
        for (int r = 1; r <= 8; r++)
        {
            float cx = X0 + (r - 0.5f) * 15f;
            var g = Box($"RoomTrigger_{r}", new Vector3(cx, 2f, 0f), new Vector3(15f, 6f, ZMax - ZMin), true, rt);
            var m = g.AddComponent<SNRoomMarker>();
            m.roomIndex = r; m.roomName = RoomNames[r - 1];
        }
    }

    static void Lighting()
    {
        // One dominant colour for the Sunken Necropolis: cold drowned teal-green. Fog everywhere.
        // Moon is only a faint sky fill; the practical sources are the lanterns/candles.
        var sun = new GameObject("MoonLight");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.intensity = 0.32f; l.color = new Color(0.5f, 0.7f, 0.72f);
        l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.035f, 0.075f, 0.08f);
        RenderSettings.fogDensity = 0.026f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.15f, 0.2f, 0.21f);
    }

    // Dark ground far around the set so a wide diorama frame never shows the void or the slab underside.
    static void BuildDioramaSurround()
    {
        // built from the downloaded floor-slab model, scaled out; not a primitive
        var g = Place("SH_floor_mud", "DioramaSurround_Ground", Vector3.zero, 0f, null);
        if (g == null) return;
        foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        g.transform.localScale = g.transform.localScale * 120f;
        SnapTop(g, 60f, 0f, -0.9f);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.045f, 0.07f, 0.075f));
        m.SetFloat("_Smoothness", 0.05f);
        g.GetComponent<Renderer>().sharedMaterial = m;
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Huge, dark, out-of-focus set pieces fixed to the camera between it and the children, for depth.
    static void BuildForegroundSilhouettes(Transform cam)
    {
        var root = new GameObject("Foreground_OutOfFocus").transform;
        root.SetParent(cam, false);
        void FG(string model, string name, Vector3 local, float yaw, float scale)
        {
            var g = Place(model, name, Vector3.zero, yaw, root, scale);
            if (!g) return;
            g.transform.SetParent(root, false);
            g.transform.localPosition = local;
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0) * g.transform.localRotation;
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    var dm = new Material(ms[i]);
                    if (dm.HasProperty("_BaseColor")) { var c = dm.GetColor("_BaseColor"); dm.SetColor("_BaseColor", new Color(c.r * 0.035f, c.g * 0.045f, c.b * 0.05f, c.a)); }
                    if (dm.HasProperty("_Smoothness")) dm.SetFloat("_Smoothness", 0f);
                    ms[i] = dm;
                }
                r.sharedMaterials = ms;
            }
        }
        FG("OG_Tree_Dead_A", "FG_DeadTree_Left", new Vector3(-7.2f, -5.2f, 9f), 30f, 2.2f);
        FG("SH_pillar_broken", "FG_BrokenPillar_Right", new Vector3(8.6f, -5.6f, 8f), 200f, 3.2f);
        FG("KN_rocks", "FG_Rocks_Bottom", new Vector3(3.0f, -3.6f, 7f), 70f, 3.0f);
    }

    static void SetupDioramaDepthOfField()
    {
        var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
        if (vp == null) { log.AppendLine("DefaultVolumeProfile not found"); return; }
        if (!vp.TryGet(out UnityEngine.Rendering.Universal.DepthOfField dof))
            dof = vp.Add<UnityEngine.Rendering.Universal.DepthOfField>(true);
        dof.active = true;
        dof.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Bokeh);
        dof.focusDistance.Override(19.5f);
        dof.focalLength.Override(60f);
        dof.aperture.Override(2.8f);
        dof.highQualitySampling.Override(true);
        EditorUtility.SetDirty(vp);
        if (Object.FindAnyObjectByType<Volume>() == null)
        {
            var vg = new GameObject("GlobalVolume");
            var v = vg.AddComponent<Volume>();
            v.isGlobal = true; v.sharedProfile = vp;
        }
        log.AppendLine("Depth of field set (near blur for foreground silhouettes)");
    }

    static void EnsureDecalFeature()
    {
        var rd = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
        if (rd == null) { log.AppendLine("PC_Renderer not found"); return; }
        if (rd.rendererFeatures.Any(f => f is UnityEngine.Rendering.Universal.DecalRendererFeature)) { log.AppendLine("Decal feature already present"); return; }
        var feat = ScriptableObject.CreateInstance<UnityEngine.Rendering.Universal.DecalRendererFeature>();
        feat.name = "Decal";
        AssetDatabase.AddObjectToAsset(feat, rd);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string guid, out long id);
        var so = new SerializedObject(rd);
        var list = so.FindProperty("m_RendererFeatures");
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feat;
        var map = so.FindProperty("m_RendererFeatureMap");
        if (map != null)
        {
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rd);
        AssetDatabase.SaveAssets();
        log.AppendLine("Decal renderer feature added to PC_Renderer");
    }
}
