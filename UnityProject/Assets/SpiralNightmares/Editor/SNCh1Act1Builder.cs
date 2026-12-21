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

public static class SNCh1Act1Builder
{
    const string Root = "Assets/SpiralNightmares";
    const string C1 = Root + "/Models/Chapter1/";
    public const string ScenePath = Root + "/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity";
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

    static readonly string[] RoomNames = {
        "Room1_Drowned_Lychgate", "Room2_Flooded_Gravefield", "Room3_Sunken_Stair_and_Crypt_Mouth", "Room4_Mausoleum_Walk",
        "Room5_Hall_of_Sarcophagi", "Room6_The_Glass_Gallery", "Room7_The_Dolls_Alcove", "Room8_Portcullis_and_Mirror" };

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

    [MenuItem("Spiral Nightmares/Chapter1/Build Act 1")]
    public static void Build()
    {
        log = new StringBuilder();
        placed = 0; missing = 0;
        roomRoots.Clear();
        EnsureDecalFeature();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        roomsRoot = new GameObject("Ch1_Act1_Rooms").transform;

        BuildTerrain();
        BuildRoom1(); BuildRoom2(); BuildRoom3(); BuildRoom4();
        BuildRoom5(); BuildRoom6(); BuildRoom7(); BuildRoom8();
        BuildChalkTrail();
        BuildGameplay();
        BuildVoidBackdrop();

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

    static void BuildRoom1()
    {
        Prop("AV_lychgate_01", "Lychgate", 3.2f, -1.5f, 90f);
        Prop("OG_Gate_Pillar", "GatePillar_A", 3.2f, 3.0f);
        Prop("OG_Tree_Dead_A", "DeadTree_A", 8.5f, 6.2f, 20f, -0.1f, false);
        Prop("OG_Headstone_Rounded", "Headstone_R1a", 10.5f, 4.8f, 180f);
        Prop("OG_Headstone_Gothic", "Headstone_R1b", 12.2f, 5.4f, 170f);
        Prop("AV_leaning_slab_01", "LeaningSlab_R1", 11.0f, -5.5f, 200f);
        Prop("OG_Lantern_Post", "LanternPost_R1", 6.5f, 5.8f);
        PointLight("LanternLight_R1", new Vector3(6.5f, 2.6f, 5.6f), new Color(1f, 0.72f, 0.42f), 7f, 3f);
        Prop("KN_rocks", "Rocks_R1", 13.5f, -6.8f, 40f, 0f, false);
        Prop("AV_wall_straight_01", "GraveWall_R1", 13.0f, 7.4f, 0f);
    }

    static void BuildRoom2()
    {
        string[] hs = { "OG_Headstone_Gothic", "OG_Headstone_Rounded", "OG_Headstone_Small", "OG_Headstone_Gothic", "AV_headstone_skull_01", "OG_Headstone_Broken", "KN_gravestone_decorative", "OG_Headstone_Rounded" };
        int k = 0;
        for (int row = 0; row < 2; row++)
            for (int c = 0; c < 5; c++)
            {
                float x = 16.5f + c * 2.6f;
                float z = row == 0 ? 5.2f : -5.6f;
                if (row == 1 && c == 2) continue;
                Prop(hs[k % hs.Length], $"Headstone_R2_{k}", x, z, 180f + (k % 3 - 1) * 8f);
                k++;
            }
        Prop("OG_Grave_Table", "GraveTable_R2", 22.5f, 1.8f, 90f);
        Prop("AV_open_grave_01", "OpenGrave_R2", 27.5f, -2.0f, 0f);
        Prop("OG_Grave_Railed", "RailedGrave_R2", 18.0f, 1.5f, 0f);
        Prop("OG_Tree_Dead_B", "DeadTree_B", 28.5f, 6.5f, 200f, -0.1f, false);
        Prop("OG_Urn", "Urn_R2", 25.0f, 6.6f);
        Prop("OG_Tree_Dead_B", "DeadTree_C_R2", 16.0f, 7.2f, 140f, -0.1f, false);
    }

    static void BuildRoom3()
    {
        Prop("SH_pillar", "CryptPillar_A", 36.0f, 6.6f);
        Prop("SH_pillar_broken", "CryptPillar_Broken", 42.5f, 7.0f, 30f);
        Prop("OG_Mausoleum", "Mausoleum_R3", 33.0f, 5.6f, 180f);
        Prop("LG_stone_arch", "StoneArch_R3", 44.0f, 0.5f, 90f, 0f, true);
        Prop("SH_rubble", "Rubble_R3a", 39.0f, 4.6f, 15f);
        Prop("SH_slab_broken", "BrokenSlab_R3", 40.5f, -4.2f, 70f, 0f, false);
        Prop("AV_headstone_skull_01", "SkullStone_R3", 31.5f, -5.8f, 180f);
        Prop("SH_bone_pile", "BonePile_R3", 43.5f, 5.5f, 0f, 0f, false);
        Prop("SH_lantern_post", "LanternPost_R3", 37.5f, 7.4f, 180f);
        PointLight("LanternLight_R3", new Vector3(37.5f, 4.4f, 6.6f), new Color(1f, 0.7f, 0.4f), 8f, 3f);
    }

    static void BuildRoom4()
    {
        Prop("LG_mausoleum_dome", "MausoleumDome_R4", 49.0f, 5.6f, 180f);
        Prop("OG_Mausoleum", "CryptLarge_R4", 56.5f, 5.2f, 180f);
        Prop("LG_crypt", "Crypt_R4", 52.5f, 6.2f, 0f);
        Prop("SH_pillar", "Pillar_R4a", 46.5f, 7.2f);
        Prop("SH_pillar", "Pillar_R4b", 58.5f, 7.2f);
        Prop("KN_coffin", "Coffin_R4", 54.0f, 1.5f, 80f);
        Prop("SH_urn", "Urn_R4", 47.5f, 6.8f);
        Prop("SH_candles", "Candles_R4", 50.8f, 3.0f, 0f, 0f, false);
        PointLight("CandleLight_R4", new Vector3(50.8f, 1.4f, 3.0f), new Color(1f, 0.65f, 0.35f), 5f, 2.2f);
        Prop("OG_Bench", "Bench_R4", 59.0f, 3.5f, 180f);

        // Pullable: a drawer cabinet with visible drawer handles, standing in the lane. Pulled back (west) out of the way.
        var cab = Place("TQ_ArtifactDrawerCabinet", "DrawerCabinet_Pullable_R4", Vector3.zero, 180f, null, 1.3f);
        Snap(cab, 57.5f, -3.4f, 0f);
        var cabRb = cab.AddComponent<Rigidbody>(); cabRb.mass = 20f; cabRb.constraints = RigidbodyConstraints.FreezeRotation;
        var cabBc = cab.AddComponent<BoxCollider>(); FitBoxWorld(cab, cabBc);
        var pull = cab.AddComponent<SNPullable>();
        var handle = new GameObject("DrawerHandle").transform;
        handle.SetParent(cab.transform, true);
        var cb = WB(cab);
        handle.position = new Vector3(cb.min.x, cb.min.y + cb.size.y * 0.55f, cb.center.z);
        pull.handle = handle;
        pull.slideAxis = Vector3.right;
    }

    static void BuildRoom5()
    {
        Prop("SH_sarcophagus", "Sarcophagus_R5a", 62.5f, 5.0f, 90f);
        Prop("SH_sarcophagus_open", "Sarcophagus_Open_R5b", 68.0f, 5.0f, 90f);
        Prop("SH_sarcophagus", "Sarcophagus_R5c", 73.0f, 5.0f, 90f);
        Prop("SH_coffin_open", "CoffinOpen_R5", 65.0f, -5.8f, 90f);
        Prop("SH_coffin", "Coffin_R5", 71.0f, -5.8f, 90f);
        Prop("SH_skeleton", "Skeleton_R5", 68.5f, -3.0f, 20f, 0f, false);
        Prop("SH_wall_niche", "Niche_R5", 66.0f, 7.0f, 180f, 0f, false);
        Prop("SH_pillar", "Pillar_R5a", 60.5f, 7.2f);
        Prop("SH_pillar", "Pillar_R5b", 74.5f, 6.6f);
        Prop("SH_altar", "Altar_R5", 70.5f, 0.8f, 180f);
        var altar = GameObject.Find("Altar_R5");
        float top = altar ? WB(altar).max.y : 1f;
        // GB-6: the poor-looking ichimatsu dolls are removed (altar keeps its candles instead).
        Prop("SH_candles", "Candles_Altar_R5", 70.5f, 0.8f, 0f, top, false);
        PointLight("AltarLight_R5", new Vector3(70.5f, 3.2f, 0.2f), new Color(0.7f, 0.85f, 1f), 6f, 2.5f);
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
        // GB-6: no ichimatsu dolls in the glass cases any more.
        PointLight(name + "_Light", new Vector3(x + 1.5f, 4.6f, z - 1.2f), new Color(0.75f, 0.9f, 1f), 6f, 2.4f, root);
    }

    static void BuildRoom6()
    {
        GlassCase("GlassCase_R6a", 77.0f, 5.0f, 180f, true, false);
        GlassCase("GlassCase_R6b", 84.5f, 5.0f, 180f, false, true);
        Prop("SH_rubble", "GlassShards_R6", 84.5f, 3.2f, 30f, 0f, false);
        var st = Prop("PS_tank_stand", "SmallStand_R6", 80.5f, -6.2f, 0f);
        var tk = Place("PS_fish_tank_small", "SmallGlassCase_R6", Vector3.zero, 0f);
        if (st && tk) { Snap(tk, 80.5f, -6.2f, WB(st).max.y); Collide(tk); }
        // GB-6: small case left empty (bad doll removed).
        Prop("SH_pillar", "Pillar_R6a", 75.5f, 7.2f);
        Prop("SH_pillar", "Pillar_R6b", 89.0f, 7.2f);
        Prop("SH_candles", "Candles_R6", 88.0f, 6.5f, 0f, 0f, false);
    }

    static void BuildRoom7()
    {
        GlassCase("GlassCase_R7a", 93.0f, 5.0f, 180f, true, false);
        var altar = Prop("SH_altar", "DollAltar_R7", 99.5f, 5.2f, 180f);
        Prop("SH_candles", "Candles_Altar_R7", 99.5f, 5.2f, 0f, altar ? WB(altar).max.y : 1f, false);
        Prop("HK_shrine", "DollShrine_R7", 103.0f, 6.0f, 180f, 0f, true, null, 0.6f);
        Prop("SH_skeleton", "Skeleton_R7", 96.5f, -5.6f, 100f, 0f, false);
        Prop("LG_crypt", "Crypt_R7", 91.5f, 6.4f, 0f);
        Prop("SH_bone_pile", "BonePile_R7", 101.5f, -6.0f, 0f, 0f, false);
        Prop("SH_lantern", "Lantern_R7", 97.5f, 3.0f, 0f, 0f, false);
        PointLight("DollLight_R7", new Vector3(99.5f, 3.5f, 3.5f), new Color(0.8f, 0.7f, 1f), 8f, 3f);
        Prop("SH_wall_bars", "BarredNiche_R7", 95.5f, 8.0f, 180f, 0f, false);
    }

    static void BuildRoom8()
    {
        var p = ParentFor(112f);
        for (int j = 0; j < NZ; j++)
        {
            float z = TileZ(j);
            if (j == 3) continue;
            var w = Place("SH_wall", $"Divider_{j}", Vector3.zero, 90f, p);
            Snap(w, 111f, z, -0.05f); Collide(w);
            var w2 = Place("SH_wall", $"DividerUpper_{j}", Vector3.zero, 90f, p);
            Snap(w2, 111f, z, 2.45f);
        }
        var arch = Place("SH_wall_arch", "Divider_Arch", Vector3.zero, 90f, p);
        Snap(arch, 111f, TileZ(3), -0.05f);
        Collide(arch);
        var pc = Place("SH_portcullis", "Portcullis", Vector3.zero, 90f, p);
        Snap(pc, 111f, TileZ(3), -0.05f);
        var pcb = WB(pc);
        if (pcb.size.x > pcb.size.z) { pc.transform.rotation = Quaternion.Euler(0, 90f, 0) * pc.transform.rotation; Snap(pc, 111f, TileZ(3), -0.05f); }
        Collide(pc);
        log.AppendLine("Portcullis bounds " + WB(pc).ToString("F2") + " arch " + WB(arch).ToString("F2"));

        var lever = PlaceProp(Root + "/Models/Props/Lever.fbx", "Lever_Portcullis", Vector3.zero, 180f, p);
        Snap(lever, 108.6f, 2.2f, 0f);
        var u = lever.AddComponent<SNUsable>(); u.kind = "lever";
        var lbc = lever.AddComponent<BoxCollider>(); FitBoxWorld(lever, lbc);
        var link = lever.AddComponent<SNGateLink>(); link.lever = u; link.gate = pc.transform; link.openHeight = 4.3f;

        var crate = PlaceProp(Root + "/Models/Props/Crate.fbx", "Crate_Pushable", Vector3.zero, 10f, p);
        Snap(crate, 106.5f, -3.5f, 0f);
        var rb = crate.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var cbc = crate.AddComponent<BoxCollider>(); FitBoxWorld(crate, cbc);
        crate.AddComponent<SNPushable>();

        var mirror = PlaceProp(Root + "/Models/Props/MagicMirror_Portal.fbx", "MagicMirror_Portal", Vector3.zero, 180f, p);
        Snap(mirror, 117.0f, 6.5f, 0f);
        Collide(mirror);
        PointLight("MirrorLight", WB(mirror).center + new Vector3(0, 0.5f, -1.5f), new Color(0.6f, 0.8f, 1f), 8f, 3.5f, p);
        var exit = Box("ActExit_Trigger", new Vector3(116.5f, 1.5f, 4.5f), new Vector3(4f, 3f, 4f), true, p);
        var ae1 = exit.AddComponent<SNActExit>();
        var mt1 = exit.AddComponent<SNMirrorTransition>(); mt1.exit = ae1; mt1.mirror = mirror ? mirror.transform : null;
        var fl1 = exit.AddComponent<SNActFlow>(); fl1.exit = ae1; fl1.nextScene = "SN_Ch1_Act2_SunkenNecropolis";
        Prop("SH_pillar", "Pillar_R8a", 114.0f, 7.2f);
        Prop("SH_pillar", "Pillar_R8b", 119.0f, 7.2f);
        Prop("OG_Urn", "Urn_R8", 113.0f, 6.8f);
        Prop("SH_candles", "Candles_R8", 118.8f, 3.0f, 0f, 0f, false);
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
        if (archer.GetComponent<SNBowCarry>() == null) archer.AddComponent<SNBowCarry>();
        var comp = tink.GetComponent<SNCompanionAI>();
        comp.target = archer.transform;

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.035f, 0.075f, 0.08f); // fog colour, never black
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


    // GB-6: close the black empty space. Downloaded stone walls, crypts, mausoleums and dead trees stand
    // outside the play area (east end, west end, behind the back wall, beyond the front wall) so every
    // camera angle, including the raised recording camera near the mirror, sees fogged stone instead of void.
    static void Darken(GameObject go, float k)
    {
        if (!go) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i]) continue;
                var dm = new Material(ms[i]);
                dm.name = ms[i].name + "_Backdrop";
                if (dm.HasProperty("_BaseColor")) { var c = dm.GetColor("_BaseColor"); dm.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a)); }
                if (dm.HasProperty("_Smoothness")) dm.SetFloat("_Smoothness", 0f);
                ms[i] = dm;
            }
            r.sharedMaterials = ms;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    static GameObject Back(string model, string name, float x, float z, float yaw, float bottomY, float scale, Transform parent, float dark = 0.55f)
    {
        var g = Place(model, name, Vector3.zero, yaw, parent, scale);
        Snap(g, x, z, bottomY);
        if (g) g.transform.SetParent(parent, true);
        Darken(g, dark);
        return g;
    }
    static void BuildVoidBackdrop()
    {
        var root = new GameObject("VoidBackdrop_OutsideSet").transform;
        // dark stone ground outside the set (downloaded floor slabs), so a raised camera looking down past the
        // outer walls sees ground, not the background
        for (int gi = -8; gi <= NX + 8; gi++)
            for (int gj = -8; gj <= NZ + 8; gj++)
            {
                bool inside = gi >= -1 && gi <= NX && gj >= -1 && gj <= NZ;
                if (inside) continue;
                float gx = TileX(gi), gz = TileZ(gj);
                var g = Place("SH_floor_slabs", $"Backdrop_Ground_{gi}_{gj}", Vector3.zero, 90f * ((gi + gj) % 4), root);
                SnapTop(g, gx, gz, -0.85f);
                Darken(g, 0.42f);
            }
        int n = 0;
        for (float z = -30f; z <= 16f; z += 2.5f)
        {
            for (int lvl = 0; lvl < 4; lvl++)
                Back("SH_wall", $"Backdrop_East_{n}_{lvl}", XMax + 2.2f, z, 90f, -1.0f + lvl * 2.5f, 1f, root, 0.5f);
            n++;
        }
        n = 0;
        for (float z = -34f; z <= 18f; z += 5f)
        {
            Back("OG_Wall_Stone", $"Backdrop_FarEast_{n}", XMax + 9f, z, 90f, -1.0f, 3.2f, root, 0.45f);
            n++;
        }
        Back("OG_Mausoleum", "Backdrop_EastMausoleum", XMax + 6f, 4f, 270f, -1f, 1.6f, root, 0.5f);
        Back("OG_Tree_Dead_A", "Backdrop_EastTree_A", XMax + 5f, -6f, 40f, -1f, 2.2f, root, 0.5f);
        Back("OG_Tree_Dead_B", "Backdrop_EastTree_B", XMax + 5.5f, 12f, 210f, -1f, 2.4f, root, 0.5f);

        n = 0;
        for (float z = -30f; z <= 16f; z += 2.5f)
        {
            for (int lvl = 0; lvl < 4; lvl++)
                Back("SH_wall", $"Backdrop_West_{n}_{lvl}", X0 - 2.2f, z, 90f, -1.0f + lvl * 2.5f, 1f, root, 0.5f);
            n++;
        }
        Back("OG_Tree_Dead_B", "Backdrop_WestTree", X0 - 5f, 2f, 120f, -1f, 2.4f, root, 0.5f);

        n = 0;
        for (float x = -14f; x <= XMax + 14f; x += 5f)
        {
            string m = (n % 3 == 0) ? "OG_Mausoleum" : (n % 3 == 1 ? "LG_crypt" : "OG_Wall_Stone");
            Back(m, $"Backdrop_North_{n}", x, ZMax + 6f + (n % 2) * 2f, 180f, -1f, m == "OG_Wall_Stone" ? 3.5f : 1.8f, root, 0.45f);
            if (n % 2 == 0) Back(n % 4 == 0 ? "OG_Tree_Dead_A" : "OG_Tree_Dead_B", $"Backdrop_NorthTree_{n}", x + 2.5f, ZMax + 3.5f, n * 37f, -1f, 2.6f, root, 0.45f);
            n++;
        }
        n = 0;
        for (float x = -20f; x <= XMax + 20f; x += 5f)
        {
            Back("OG_Wall_Stone", $"Backdrop_FarNorth_{n}", x, ZMax + 16f, 0f, -1f, 4f, root, 0.4f);
            n++;
        }
        n = 0;
        for (float x = -14f; x <= XMax + 14f; x += 5f)
        {
            Back("OG_Wall_Stone", $"Backdrop_South_{n}", x, ZMin - 14f, 0f, -1.2f, 2.5f, root, 0.45f);
            n++;
        }
        log.AppendLine("Void backdrop built outside the set");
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
