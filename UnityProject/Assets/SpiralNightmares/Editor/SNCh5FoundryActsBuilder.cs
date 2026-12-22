// Spiral Nightmares - Chapter 5 "Foundry of Hollows", Acts 1-4 (8 rooms each), playable.
// Visible geometry only from already-imported free industrial packs used by SN_Test_Foundry (MillFloor, Facade, AIK, OGAIndustrial,
// Warehouse, CartoonFactory, PolyHaven) plus the shared Lever / MagicMirror_Portal props and the PolyHaven iron gate.
// Only collision boxes, triggers and lights are invisible. Never writes Chapter 1-4 scenes. Avoids PolyHaven/modular_pipes_1k (crossover meshes).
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

public static class SNCh5FoundryActsBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string O = Root + "/Models/OtherMaps/";
    const string OutDir = "/workspace/spiral-nightmares/_hosp/ch5";
    public static int Act = 1;
    const float X0 = 0f, XMax = 120f;
    const float ZF = 1.4f, ZB = -10.4f;     // play area front (camera side) / back
    const float WZ = -3.2f;                // walking line
    static StringBuilder log;
    static Transform roomsRoot, decoRoot;
    static Dictionary<int, Transform> roomRoots = new Dictionary<int, Transform>();
    static Dictionary<string, Material> tintCache = new Dictionary<string, Material>();
    static Dictionary<string, Dictionary<string, Material>> packMats = new Dictionary<string, Dictionary<string, Material>>();
    static int placed, missing;

    static string ScenePath => Root + "/Scenes/SN_Ch5_Act" + Act + "_FoundryOfHollows.unity";
    static string NextScene => Act < 4 ? "SN_Ch5_Act" + (Act + 1) + "_FoundryOfHollows" : "";
    static string[] RoomNames => Act == 1 ? new[] { "Room1_Foundry_Yard_Entrance", "Room2_Warehouse_Lever_and_Gate", "Room3_Loading_Dock_Crate_and_Plate", "Room4_Container_Row_Pull", "Room5_Storage_Bays", "Room6_Twin_Plates_Warehouse", "Room7_Packing_Hall", "Room8_Gate_and_Mirror" }
        : Act == 2 ? new[] { "Room1_Smelting_Pit_Entry", "Room2_Furnace_Lever_and_Gate", "Room3_Conveyor_Bay_and_Plate", "Room4_Ingot_Line_Pull", "Room5_Casting_Floor", "Room6_Twin_Plates_Conveyor", "Room7_Cooling_Bays", "Room8_Gate_and_Mirror" }
        : Act == 3 ? new[] { "Room1_Cage_Hall_Entry", "Room2_Catwalk_Patrol", "Room3_Pipe_Cover_Route", "Room4_Hanging_Cages_Search", "Room5_The_Chase_Catwalks", "Room6_Refuge_Pipe_Nook", "Room7_Mechanisms_Under_Watch", "Room8_Gate_and_Mirror" }
        : new[] { "Room1_Gear_Hall_Approach", "Room2_Clockwork_Gears", "Room3_Warden_Antechamber", "Room4_Cage_Lock_Room", "Room5_Furnace_Warden_Hall_West", "Room6_Furnace_Warden_Hall_Middle", "Room7_Furnace_Warden_Hall_East", "Room8_Mirror_of_the_Foundry" };

    // Per-act tints applied to architecture and dressing.
    static Color ArchTint => Act == 1 ? new Color(1.00f, 0.92f, 0.80f)
        : Act == 2 ? new Color(1.06f, 0.84f, 0.64f)
        : Act == 3 ? new Color(0.66f, 0.78f, 0.98f)
        : new Color(1.00f, 0.58f, 0.52f);
    static Color FloorTint => Act == 1 ? new Color(1.00f, 0.90f, 0.76f)
        : Act == 2 ? new Color(1.05f, 0.78f, 0.55f)
        : Act == 3 ? new Color(0.62f, 0.74f, 0.95f)
        : new Color(0.98f, 0.55f, 0.48f);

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

    public static void BuildAll()
    {
        try
        {
            Directory.CreateDirectory(OutDir);
            File.WriteAllText(OutDir + "/build.txt", "");
            for (int a = 1; a <= 4; a++) { Act = a; Build(); }
            SNCh5Verify.Run();
        }
        catch (System.Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
        EditorApplication.Exit(0);
    }

    public static void Build()
    {
        log = new StringBuilder();
        placed = 0; missing = 0;
        roomRoots.Clear(); tintCache.Clear(); packMats.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        roomsRoot = new GameObject("Ch5_Act" + Act + "_Rooms").transform;
        decoRoot = new GameObject("Ch5_Act" + Act + "_Set").transform;

        BuildArchitecture();
        BuildSurroundings();
        if (Act == 1) Act1(); else if (Act == 2) Act2(); else if (Act == 3) Act3(); else Act4();
        BuildGameplay();
        Lighting();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        log.AppendLine($"Scene saved {ScenePath}. placed={placed} missing={missing} size={new FileInfo(ScenePath).Length}");
        Directory.CreateDirectory(OutDir);
        File.AppendAllText(OutDir + "/build.txt", log.ToString());
        AssetDatabase.SaveAssets();
        Debug.Log("[SNCh5FoundryActsBuilder]\n" + log);
    }

    // ---------------- asset helpers ----------------
    static Dictionary<string, Material> PackMats(string pack)
    {
        if (packMats.TryGetValue(pack, out var d)) return d;
        d = new Dictionary<string, Material>();
        string md = O + pack + "/Materials";
        if (Directory.Exists(md))
            foreach (var mp in Directory.GetFiles(md, "*.mat"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(mp.Replace('\\', '/'));
                if (m && !d.ContainsKey(m.name)) d[m.name] = m;
            }
        packMats[pack] = d;
        return d;
    }

    static void ApplyMats(GameObject go, string pack)
    {
        var pm = PackMats(pack);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                string mn = mats[i].name.Replace(" (Instance)", "");
                if (pm.TryGetValue(mn, out var o) && o) mats[i] = o;
            }
            r.sharedMaterials = mats;
        }
    }

    static void HideHelpers(GameObject go)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        {
            if (t == go.transform) continue;
            string n = t.name;
            if (n == "Cube" || n.StartsWith("UCX_") || n.Contains("_LOD1") || n.Contains("_LOD2") || n.Contains("_LOD3") || n.Contains("collision"))
                t.gameObject.SetActive(false);
        }
        var lg = go.GetComponent<LODGroup>();
        if (lg) lg.enabled = false;
    }

    static GameObject InstPath(string path, string name, Transform parent, float scale = 1f)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { log.AppendLine("MISSING " + path); missing++; return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetParent(parent ? parent : roomsRoot, false);
        go.transform.localScale = src.transform.localScale * scale;
        HideHelpers(go);
        placed++;
        return go;
    }

    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.gameObject.activeInHierarchy && r.enabled).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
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

    static Material Tint(Material src, Color k)
    {
        if (!src) return null;
        string key = AssetDatabase.GetAssetPath(src) + "|" + src.name + "|" + ColorUtility.ToHtmlStringRGB(k);
        if (tintCache.TryGetValue(key, out var m) && m) return m;
        string dir = O + "Ch5Tint";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(O.TrimEnd('/'), "Ch5Tint");
        string safe = (Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(src)) + "_" + src.name).Replace(" ", "_").Replace("/", "_");
        string path = dir + "/" + safe + "_" + ColorUtility.ToHtmlStringRGB(k) + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        var c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
        m.SetColor("_BaseColor", new Color(c.r * k.r, c.g * k.g, c.b * k.b, c.a));
        EditorUtility.SetDirty(m);
        tintCache[key] = m;
        return m;
    }
    static void ApplyTint(GameObject go, Color k)
    {
        if (!go) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i]) mats[i] = Tint(mats[i], k);
            r.sharedMaterials = mats;
        }
    }
    static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f;

    static string ModelPath(string pack, string model)
    {
        string p = O + pack + "/" + model + ".fbx";
        if (File.Exists(p)) return p;
        return O + pack + "/" + model + ".obj";
    }

    // Pack prop: bounds centre at (x,z), bottom at bottomY. euler replaces yaw when given (e.g. gears stood upright).
    static GameObject P(string pack, string model, string name, float x, float z, float yaw = 0f, float bottomY = 0f, float scale = 1f, bool collide = false, Transform parent = null, Vector3? euler = null, Color? tint = null)
    {
        string path = ModelPath(pack, model);
        var go = InstPath(path, name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        ApplyMats(go, pack);
        go.transform.localRotation = (euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.Euler(0, yaw, 0)) * src.transform.localRotation;
        Snap(go, x, z, bottomY);
        Color k = tint ?? ArchTint;
        if (!Same(k, Color.white)) ApplyTint(go, k);
        if (collide) Collide(go);
        return go;
    }
    static GameObject PTop(string pack, string model, string name, float x, float z, float yaw, float topY, float scale = 1f, Transform parent = null, Color? tint = null)
    {
        var go = P(pack, model, name, x, z, yaw, 0f, scale, false, parent, null, tint);
        SnapTop(go, x, z, topY);
        return go;
    }
    // Non-pack model (props, gate) by asset path.
    static GameObject PR(string path, string name, float x, float z, float yaw, Transform parent = null, float scale = 1f)
    {
        var go = InstPath(path, name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * src.transform.rotation;
        return go;
    }
    static void Collide(GameObject go)
    {
        if (!go) return;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh && mf.gameObject.activeInHierarchy && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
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
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.Soft;
        g.transform.position = pos;
        if (parent) g.transform.SetParent(parent, true);
    }
    static Light DirLight(string n, Color c, float inten, Vector3 euler)
    {
        var g = new GameObject(n); var l = g.AddComponent<Light>();
        l.type = LightType.Directional; l.color = c; l.intensity = inten; l.shadows = LightShadows.Soft;
        g.transform.rotation = Quaternion.Euler(euler);
        return l;
    }
    static void FitBoxWorld(GameObject g, BoxCollider bc)
    {
        var b = WB(g);
        bc.center = g.transform.InverseTransformPoint(b.center);
        var ls = g.transform.lossyScale;
        bc.size = new Vector3(b.size.x / Mathf.Abs(ls.x), b.size.y / Mathf.Abs(ls.y), b.size.z / Mathf.Abs(ls.z));
    }

    // ---------------- architecture ----------------
    static void BuildArchitecture()
    {
        var g = new GameObject("Ground").transform; g.SetParent(decoRoot, false);
        // large scaled mill floor slabs (keeps scenes lean)
        string slab = Act == 2 ? "SKC-Shop_B07-SAMPLER_008_Plain_Clean_LOD0" : "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0";
        int gi = 0;
        float step = 3.6f * 5f;
        for (float x = -45f; x <= 165f; x += step)
            for (float z = -46f; z <= 30f; z += step)
            {
                float dist = Mathf.Max(0f, Mathf.Max(-4f - x, x - 124f), Mathf.Max(-12f - z, z - 3f));
                float k = Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(dist / 35f));
                P("MillFloor", slab, "Floor_" + (gi++), x, z, (gi % 4) * 90f, -0.2f, 5.02f, false, g, null, FloorTint * k);
            }

        var bw = new GameObject("BackWall").transform; bw.SetParent(decoRoot, false);
        if (Act == 1)
        {
            // brick factory facades with garage / window / door bays, loading doors, shutters
            string[] fac = { "facade_garage_12m", "facade_windows_12m", "facade_door_12m", "facade_windows_12m" };
            for (int i = 0; i < 12; i++)
                P("Facade", fac[i % fac.Length], "Facade_" + i, -12f + i * 12f, -11.0f, 0f, -0.05f, 1f, true, bw);
            for (int i = 0; i < 5; i++)
                P("Warehouse", "SM_OP_Loading_Dock_Door", "DockDoor_" + i, 8f + i * 24f, -10.5f, 0f, 0f, 1f, false, bw);
            P("PolyHaven", "rollershutter_door_1k", "Shutter_1", 44f, -10.5f, 0f, 0f, 1.2f, false, bw);
            for (int i = 0; i <= 8; i++)
                P("AIK", "AIK_MOD_Column_Concrete_8m", "Column_" + i, -6f + i * 16.5f, -10.0f, 0f, -0.02f, 1f, false, bw);
        }
        else if (Act == 2)
        {
            // brick shutter walls, smelting tanks and furnace pipework
            // solid derelict mill wall panels (AIK_MOD_Wall_Brick_Shutter_4m is an open door frame, not a wall)
            for (int i = 0; i < 40; i++)
                P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "BrickWall_" + i, -12f + i * 3.6f, -10.8f, 0f, -0.05f, 1.25f, true, bw);
            for (int i = 0; i < 8; i++)
            {
                float x = 7f + i * 15f;
                if (i % 2 == 0) P("OGAIndustrial", "tank_2_mat", "SmeltTank_" + i, x, -8.9f, 0f, 0f, 0.9f, true, bw);
                else P("OGAIndustrial", "tank_mat", "SmeltTank_" + i, x, -8.9f, 90f, 0f, 0.85f, true, bw);
                P("OGAIndustrial", i % 2 == 0 ? "pipe_10" : "pipe_04", "FurnacePipes_" + i, x + 7.5f, -9.2f, 0f, 0f, 0.65f, false, bw);
            }
        }
        else if (Act == 3)
        {
            // derelict mill wall panels, pipe runs, raised catwalk along the back
            for (int i = 0; i < 40; i++)
                P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "MillWall_" + i, -12f + i * 3.6f, -10.8f, 0f, -0.05f, 1.35f, true, bw);
            for (int i = 0; i < 10; i++)
                P("OGAIndustrial", (i % 3 == 0) ? "pipe_01" : (i % 3 == 1 ? "pipe_04" : "pipe_11"), "PipeRun_" + i, -4f + i * 13.5f, -9.6f, 0f, 0f, 0.7f, false, bw);
            for (int n = 0; n < 40; n++)
                P("MillFloor", "SKC-Shop_B07-SAMPLER_010_Derelict_LOD0", "Catwalk_" + n, -12f + n * 3.6f, -9.2f, 0f, 4.2f, 1f, false, bw);
            for (int n = 0; n < 9; n++)
                P("AIK", "AIK_MOD_Column_Concrete_8m", "CatwalkColumn_" + n, -6f + n * 16f, -9.2f, 0f, -0.02f, 0.55f, false, bw);
        }
        else
        {
            // gear hall: brick facades behind rows of giant clockwork gears and furnace tanks
            string[] fac = { "facade_windows_12m", "facade_door_12m", "facade_windows_12m", "facade_garage_12m" };
            for (int i = 0; i < 12; i++)
                P("Facade", fac[i % fac.Length], "Facade_" + i, -12f + i * 12f, -11.0f, 0f, -0.05f, 1.1f, true, bw);
            for (int i = 0; i < 16; i++)
            {
                float x = -8f + i * 8.5f;
                float s = (i % 3 == 0) ? 26f : (i % 3 == 1 ? 18f : 22f);
                P("CartoonFactory", "gear_small", "WallGear_" + i, x, -10.3f, 0f, 0f, s, false, bw, new Vector3(90f, 0f, i * 17f), ArchTint * 0.9f);
            }
            for (int i = 0; i < 4; i++)
                P("OGAIndustrial", "tank_capsule_mat", "FurnaceTank_" + i, 18f + i * 28f, -9.0f, 0f, 0f, 0.8f, true, bw);
        }

        // invisible collision: floor + boundaries
        var bnd = new GameObject("Boundaries").transform;
        float zc = (ZF + ZB) / 2f, zd = ZF - ZB;
        Box("SafetyFloor", new Vector3(60f, -0.3f, zc), new Vector3(124f, 0.5f, zd + 1f), false, bnd);
        Box("Bound_Front", new Vector3(60f, 3f, ZF + 0.2f), new Vector3(126f, 8f, 0.4f), false, bnd);
        Box("Bound_Back", new Vector3(60f, 3f, ZB - 0.2f), new Vector3(126f, 8f, 0.4f), false, bnd);
        Box("Bound_West", new Vector3(X0 - 0.3f, 3f, zc), new Vector3(0.5f, 8f, zd + 2f), false, bnd);
        Box("Bound_East", new Vector3(XMax + 0.3f, 3f, zc), new Vector3(0.5f, 8f, zd + 2f), false, bnd);
    }

    static void BuildSurroundings()
    {
        var sur = new GameObject("Surroundings_Backdrop").transform; sur.SetParent(decoRoot, false);
        string[] fac = { "facade_garage_12m", "facade_windows_12m", "facade_door_12m", "facade_windows_12m" };
        int rows = Act == 3 ? 2 : 3;
        for (int row = 0; row < rows; row++)
        {
            float z = -22f - row * 22f;
            float k = row == 0 ? 0.72f : (row == 1 ? 0.55f : 0.42f);
            for (int i = 0; i < 14; i++)
            {
                float x = -36f + i * 13f + row * 5f;
                if (Act == 3)
                    P("MillFloor", "SKC-Shop_B07-SAMPLER_005_Derelict_LOD0", $"BackMill_{row}_{i}", x, z, 0f, -0.05f, 2.2f, false, sur, null, ArchTint * k);
                else
                    P("Facade", fac[(i + row + Act) % fac.Length], $"BackFacade_{row}_{i}", x, z, 0f, -0.05f, 1.3f, false, sur, null, ArchTint * k);
            }
        }
        float bk = 0.65f;
        P("OGAIndustrial", "chimney_mat", "BackChimney_1", 6f, -34f, 0f, -0.05f, 1f, false, sur, null, ArchTint * bk);
        P("OGAIndustrial", "chimney_mat", "BackChimney_2", 70f, -40f, 0f, -0.05f, 1.2f, false, sur, null, ArchTint * (bk - 0.08f));
        P("OGAIndustrial", "tower_mat", "BackTower", -30f, -36f, 0f, -0.05f, 1f, false, sur, null, ArchTint * bk);
        P("OGAIndustrial", "tower_2_mat", "BackTower2", 100f, -38f, 0f, -0.05f, 1f, false, sur, null, ArchTint * bk);
        P("OGAIndustrial", "big_tank_mat", "BackBigTank", 40f, -26f, 0f, -0.05f, 1f, false, sur, null, ArchTint * 0.7f);
        P("OGAIndustrial", "tank_sphere_mat", "BackSphere", 88f, -28f, 0f, 0f, 1f, false, sur, null, ArchTint * 0.65f);
        if (Act == 1)
        {
            P("OGAIndustrial", "garage_mat", "BackGarage_1", -22f, -16f, 0f, -0.05f, 1f, false, sur, null, ArchTint * 0.8f);
            P("OGAIndustrial", "garage_2_mat", "BackGarage_2", 140f, -17f, 0f, -0.05f, 1f, false, sur, null, ArchTint * 0.8f);
        }
        // foreground (camera side): out-of-focus framing props so the near floor is not empty
        for (int i = 0; i < 11; i++)
        {
            float x = -8f + i * 13f;
            if (Act == 1)
            {
                P("AIK", "AIK_MD_Drum_200L", "FrontDrum_" + i, x, 8f + (i % 2) * 2f, i * 30f, 0f, 1.6f, false, sur, null, ArchTint * 0.75f);
                P("Warehouse", "SM_OP_Pallet_Stack", "FrontPallet_" + i, x + 4f, 10f, i * 20f, 0f, 1.5f, false, sur, null, ArchTint * 0.75f);
                P("AIK", "AIK_MD_Tarp_Heap", "FrontTarp_" + i, x + 7.5f, 7f, i * 45f, 0f, 1.7f, false, sur, null, ArchTint * 0.75f);
            }
            else if (Act == 2)
            {
                P("CartoonFactory", "conveyor_straight", "FrontConveyor_" + i, x, 7.5f + (i % 2) * 1.5f, i % 2 == 0 ? 0f : 90f, 0f, 3f, false, sur, null, ArchTint * 0.75f);
                P("CartoonFactory", "ore_iron", "FrontOre_" + i, x + 4f, 10f, i * 25f, 0f, 5f, false, sur, null, ArchTint * 0.75f);
                P("AIK", "AIK_MD_Drum_200L", "FrontDrum_" + i, x + 8f, 8.5f, i * 30f, 0f, 1.8f, false, sur, null, ArchTint * 0.7f);
            }
            else if (Act == 3)
            {
                P("AIK", "AIK_LG_Duct_Fallen", "FrontDuct_" + i, x, 8f + (i % 2) * 2f, i * 30f, 0f, 2.2f, false, sur, null, ArchTint * 0.7f);
                P("Warehouse", "SM_OP_Roll_Cage", "FrontCage_" + i, x + 5f, 10f, i * 20f, 0f, 1.8f, false, sur, null, ArchTint * 0.7f);
            }
            else
            {
                P("CartoonFactory", "gear_small", "FrontGear_" + i, x, 8.5f + (i % 2) * 2f, 0f, 0f, 14f, false, sur, new Vector3(90f, i * 20f, 0f), ArchTint * 0.7f);
                P("CartoonFactory", "ingot_iron", "FrontIngot_" + i, x + 5f, 10.5f, i * 20f, 0f, 6f, false, sur, null, ArchTint * 0.7f);
            }
        }
        if (Act == 1)
        {
            P("Warehouse", "SM_OP_Shipping_Container", "FrontContainer_1", 10f, 16f, 10f, 0f, 1.2f, false, sur, null, ArchTint * 0.65f);
            P("OGAIndustrial", "container_mat", "FrontContainer_2", 80f, 17f, -8f, 0f, 0.9f, false, sur, null, ArchTint * 0.65f);
        }
        else if (Act == 4)
            P("OGAIndustrial", "tank_mat", "FrontTank", 50f, 18f, 0f, 0f, 1.1f, false, sur, null, ArchTint * 0.65f);
    }

    // ---------------- mechanisms ----------------
    static GameObject PushCrate(string name, float x, float z, float scale = 1f)
    {
        GameObject crate;
        if (Act == 2) crate = P("AIK", "AIK_LG_IBC", name, x, z, 8f, 0f, 1.15f * scale);
        else if (Act == 4) crate = P("Warehouse", "SM_OP_Roll_Cage", name, x, z, 8f, 0f, 1.0f * scale);
        else if (Act == 3) crate = P("CartoonFactory", "crate_wood", name, x, z, 8f, 0f, 3.2f * scale);
        else crate = P("Warehouse", "SM_OP_Pallet_Stack", name, x, z, 8f, 0f, 1.35f * scale);
        if (!crate) return null;
        var rb = crate.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var bc = crate.AddComponent<BoxCollider>(); FitBoxWorld(crate, bc);
        crate.AddComponent<SNPushable>();
        return crate;
    }
    static GameObject PullCabinet(string name, float x, float z, float yaw, Vector3 axis)
    {
        GameObject cab;
        if (Act == 2) cab = P("Warehouse", "SM_OP_Pallet_Jack", name, x, z, yaw, 0f, 1.2f);
        else if (Act == 1) cab = P("Warehouse", "SM_OP_Hand_Truck", name, x, z, yaw, 0f, 1.2f);
        else cab = P("Warehouse", "SM_OP_Roll_Cage", name, x, z, yaw, 0f, 1.0f);
        if (!cab) return null;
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
    static SNUsable Lever(string name, float x, float z, float yaw = 0f)
    {
        var lever = PR(Root + "/Models/Props/Lever.fbx", name, x, z, yaw);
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
        GameObject cap;
        if (Act == 2) cap = P("CartoonFactory", "floor_tile", name + "_Cap", x, z, 0f, 0f, 0.9f, false, root.transform);
        else cap = P("CartoonFactory", "pallet", name + "_Cap", x, z, 0f, 0f, 1.6f, false, root.transform);
        if (cap) { var ls = cap.transform.localScale; cap.transform.localScale = new Vector3(ls.x, ls.y * 0.6f, ls.z); SnapTop(cap, x, z, 0.1f); }
        var pl = root.AddComponent<SNPressurePlate>();
        pl.cap = cap ? cap.transform : root.transform;
        var bc = root.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(2.2f, 0.8f, 2.2f);
        return pl;
    }
    // Divider across the depth at x with an opening in the middle closed by an iron gate; sides blocked by foundry props.
    static Transform Divider(float x, string gateName)
    {
        var p = ParentFor(x + 1f);
        float zMid = WZ - 1.2f;
        if (Act == 1)
        {
            P("Warehouse", "SM_OP_Shipping_Container", $"Divider_{x:F0}_0", x, ZB + 1.5f, 90f, 0f, 1.0f, true, p);
            P("Warehouse", "SM_OP_Pallet_Rack", $"Divider_{x:F0}_1", x, ZF - 1.3f, 90f, 0f, 1.0f, true, p);
        }
        else if (Act == 2)
        {
            P("OGAIndustrial", "tank_control_panel_mat", $"Divider_{x:F0}_0", x, ZB + 1.8f, 90f, 0f, 1.0f, true, p);
            P("AIK", "AIK_LG_Transformer", $"Divider_{x:F0}_1", x, ZF - 1.2f, 90f, 0f, 1.6f, true, p);
        }
        else if (Act == 3)
        {
            P("AIK", "AIK_LG_IBC", $"Divider_{x:F0}_0", x, ZB + 1.6f, 90f, 0f, 1.8f, true, p);
            P("AIK", "AIK_LG_IBC", $"Divider_{x:F0}_1", x, ZF - 1.0f, 90f, 0f, 1.6f, true, p);
        }
        else
        {
            P("OGAIndustrial", "tank_2_mat", $"Divider_{x:F0}_0", x, ZB + 1.6f, 0f, 0f, 0.75f, true, p);
            P("AIK", "AIK_MOD_Column_Concrete_8m", $"Divider_{x:F0}_1", x, ZF - 0.9f, 0f, 0f, 0.8f, true, p);
        }
        var pc = PR(O + "PolyHaven/large_iron_gate_1k.fbx", gateName, x, zMid, 90f, p, 1.3f);
        Snap(pc, x, zMid, -0.05f);
        Collide(pc);
        float gHalf = 1.9f;
        Box(gateName + "_SideBlock_Back", new Vector3(x, 2.5f, (ZB + zMid - gHalf) / 2f), new Vector3(0.4f, 5f, Mathf.Max(0.1f, (zMid - gHalf) - ZB)), false, p);
        Box(gateName + "_SideBlock_Front", new Vector3(x, 2.5f, (ZF + zMid + gHalf) / 2f), new Vector3(0.4f, 5f, Mathf.Max(0.1f, ZF - (zMid + gHalf))), false, p);
        Box(gateName + "_TopBlocker", new Vector3(x, 5.5f, zMid), new Vector3(0.4f, 5f, 2f * gHalf), false, p);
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
        var d = PR(Root + "/Models/Chapter1/DOLL_ichimatsu.fbx", name, x, z, yaw, null, scale);
        Snap(d, x, z, 0f);
        var doll = d.AddComponent<SNGiantDoll>();
        doll.mood = mood;
        var b = WB(d);
        doll.eyeHeight = b.size.y * 0.85f;
        doll.catchDistance = Mathf.Max(1.4f, b.size.x * 0.45f);
        Collide(d);
        foreach (var c in d.GetComponentsInChildren<Collider>()) c.isTrigger = true;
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
        float mz = -8.6f;
        var mirror = PR(Root + "/Models/Props/MagicMirror_Portal.fbx", "MagicMirror_Portal", x, mz, 0f, p);
        Snap(mirror, x, mz, 0f);
        Collide(mirror);
        PointLight("MirrorLight", WB(mirror).center + new Vector3(0, 0.5f, 1.5f), new Color(0.6f, 0.8f, 1f), 8f, 3.5f, p);
        var exit = Box("ActExit_Trigger", new Vector3(x - 0.5f, 1.5f, mz + 2.0f), new Vector3(4f, 3f, 4f), true, p);
        var ae = exit.AddComponent<SNActExit>();
        if (!string.IsNullOrEmpty(next)) { var fl = exit.AddComponent<SNActFlow>(); fl.exit = ae; fl.nextScene = next; }
        var mt = exit.AddComponent<SNMirrorTransition>(); mt.exit = ae; mt.mirror = mirror ? mirror.transform : null;
    }
    static SNUsable FindLever(string n) => GameObject.Find(n).GetComponent<SNUsable>();

    static void StdFlow(string a)
    {
        Lever("Lever_Gate_" + a + "R2", 25.5f, -6.0f);
        var g2 = Divider(30f, "Gate_" + a + "R2");
        GateLink(g2, new[] { FindLever("Lever_Gate_" + a + "R2") }, null);
        PushCrate("Pushable_" + a + "R3", 35f, -1.6f);
        var p3 = Plate("Plate_" + a + "R3", 41f, -6.2f);
        var g3 = Divider(45f, "Gate_" + a + "R3");
        GateLink(g3, null, new[] { p3 });
        PullCabinet("Pullable_" + a + "R4", 52f, -7.6f, 90f, Vector3.forward);
        Lever("Lever_Gate_" + a + "R4", 55f, -8.8f);
        var g4 = Divider(60f, "Gate_" + a + "R4");
        GateLink(g4, new[] { FindLever("Lever_Gate_" + a + "R4") }, null);
        PushCrate("Pushable_" + a + "R5", 66f, -1.2f);
        var p6a = Plate("Plate_" + a + "R6a", 79f, -1.6f);
        var p6b = Plate("Plate_" + a + "R6b", 79f, -7.4f);
        PushCrate("Pushable_" + a + "R6", 76.5f, -8.6f);
        var g6 = Divider(83f, "Gate_" + a + "R6");
        GateLink(g6, null, new[] { p6a, p6b });
        Lever("Lever_Portcullis", 108.6f, -2.6f);
        var g8 = Divider(111f, "Gate_" + a + "R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        PushCrate("Pushable_" + a + "R8", 105.5f, -1.0f);
        Mirror(117f, NextScene);
    }

    // ======================= ACT 1 : Arrival - Foundry Yard & Warehouses (dusty soot-amber dusk) =======================
    static void Act1()
    {
        StdFlow("A1");
        P("Warehouse", "SM_OP_Shipping_Container", "Container_A1R1", 7f, -8.6f, 0f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Shipping_Container", "Container_A1R1b", 7f, -8.6f, 0f, 2.59f, 1f);
        P("Warehouse", "SM_OP_Forklift", "Forklift_A1R1", 11.5f, -6.8f, 120f, 0f, 1f, true);
        P("AIK", "AIK_MD_Drum_200L", "Drum_A1R1", 2f, -8.8f);
        P("AIK", "AIK_MD_Tyre_Truck", "Tyre_A1R1", 1.2f, -1.0f, 0f);
        P("CartoonFactory", "safety_cone", "Cone_A1R2", 19f, -1.2f, 0f, 0f, 1.3f);
        P("Warehouse", "SM_OP_Pallet_Jack", "PalletJack_A1R2", 22f, -8.6f, 70f);
        P("OGAIndustrial", "container_mat", "OGAContainer_A1R2", 18f, -8.4f, 0f, 0f, 0.5f, true);
        P("Warehouse", "SM_OP_Parcel_Stack", "Parcels_A1R3", 37f, -8.8f, 0f, 0f, 1f, true);
        P("CartoonFactory", "cardboard_box", "Box_A1R3", 42.5f, -1.0f, 20f, 0f, 3f);
        P("Warehouse", "SM_OP_Pallet_Rack", "Rack_A1R4", 49f, -9.0f, 0f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Pallet_Rack", "Rack_A1R4b", 52f, -9.0f, 0f, 3.8f, 1f);
        P("Warehouse", "SM_OP_Roll_Cage", "RollCage_A1R5", 70f, -8.6f, 30f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Sorting_Bins", "SortBins_A1R5", 64f, -9.2f, 0f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Packing_Table", "PackTable_A1R6", 81f, -9.2f, 0f, 0f, 1f, true);
        P("AIK", "AIK_MD_Bench_Locker", "Bench_A1R6", 75f, -0.6f, 0f);
        P("Warehouse", "SM_OP_Pallet_Rack", "Rack_A1R7", 88f, -9.0f, 0f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Pallet_Rack", "Rack_A1R7b", 91f, -9.0f, 0f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Delivery_Van", "Van_A1R7", 95f, -7.8f, 90f, 0f, 1f, true);
        P("AIK", "AIK_LG_Transformer", "Transformer_A1R7", 86f, -0.8f, 0f, 0f, 1.2f, true);
        P("Warehouse", "SM_OP_Parcel_Lockers", "Lockers_A1R8", 114.5f, -9.4f);
        for (int n = 0; n < 9; n++)
            PTop("AIK", "AIK_SM_Lamp_EnamelPendant_Drop1m", "Pendant_" + n, 2f + n * 14f, -5f, 0f, 6.6f, 1.6f, decoRoot);
    }

    // ======================= ACT 2 : Mechanisms - Smelting Pits & Conveyor Bays (molten orange-iron glow) =======================
    static void Act2()
    {
        StdFlow("A2");
        for (int i = 0; i < 9; i++)
        {
            float x = 4f + i * 13.5f;
            if (Mathf.Abs(x - 30f) < 3f || Mathf.Abs(x - 45f) < 3f || Mathf.Abs(x - 60f) < 3f || Mathf.Abs(x - 83f) < 3f || Mathf.Abs(x - 111f) < 3f) continue;
            for (int k = 0; k < 4; k++)
                P("CartoonFactory", "conveyor_straight", $"Conveyor_{i}_{k}", x + k * 2.4f, 0.2f, 0f, 0f, 3f, true);
        }
        P("AIK", "AIK_MD_Anvil", "Anvil_A2R1", 9f, -5.8f, 20f, 0f, 1.6f, true);
        P("AIK", "AIK_LG_DrillPress", "DrillPress_A2R2", 20f, -6.2f, 0f, 0f, 1.3f, true);
        P("CartoonFactory", "ingot_iron", "Ingot_A2R2", 23f, -1.2f, 10f, 0f, 3f);
        P("CartoonFactory", "ore_iron", "Ore_A2R3", 38f, -8.6f, 0f, 0f, 4f);
        P("CartoonFactory", "conveyor_curve_left", "ConveyorCurve_A2R4", 57f, 0.2f, 0f, 0f, 3f);
        P("AIK", "AIK_LG_DrillPress", "DrillPress_A2R5", 69f, -6.4f, 180f, 0f, 1.3f, true);
        P("CartoonFactory", "crate_wood", "Crate_A2R5", 72f, -1.0f, 15f, 0f, 3f);
        P("OGAIndustrial", "control_terminal_mat", "Terminal_A2R6", 81.5f, -9.0f, 0f, 0f, 0.6f);
        P("CartoonFactory", "conveyor_end_stop", "ConveyorEnd_A2R7", 92f, 0.2f, 0f, 0f, 3f);
        P("AIK", "AIK_MD_Anvil", "Anvil_A2R7", 95f, -6.0f, 200f, 0f, 1.6f, true);
        P("CartoonFactory", "sign_warning", "Sign_A2R8", 114f, -1.0f, 0f, 0f, 1.4f);
    }

    // ======================= ACT 3 : Gauntlet - Hanging Cages & Pipe Catwalks (cold slag-slate & steel-blue) =======================
    static void Act3()
    {
        // hanging cages from the catwalk line
        for (int i = 0; i < 12; i++)
        {
            float x = 5f + i * 10f;
            P("Warehouse", "SM_OP_Roll_Cage", "HangingCage_" + i, x, -7.6f, i * 25f, 2.6f + (i % 3) * 0.5f, 1.5f);
            P("AIK", "AIK_MOD_Pipe_DN100_FlangePair", "CageChain_" + i, x, -7.6f, 0f, 4.3f, 4f, false, null, new Vector3(180f, 0f, 0f));
        }
        P("AIK", "AIK_LG_Duct_Fallen", "FallenDuct_A3R1", 8f, -1.0f, 25f, 0f, 1.5f, true);
        P("Warehouse", "SM_OP_Roll_Cage", "CoverCage_A3R3", 36f, -0.6f, 10f, 0f, 1.3f, true);
        P("AIK", "AIK_LG_IBC", "CoverIBC_A3R3", 41f, -0.4f, 0f, 0f, 1.2f, true);
        P("Warehouse", "SM_OP_Roll_Cage", "CoverCage_A3R6", 79f, -0.6f, 40f, 0f, 1.3f, true);
        P("AIK", "AIK_LG_Duct_Fallen", "FallenDuct_A3R6", 83f, -6.5f, 70f, 0f, 1.5f, true);
        var d2 = Doll("GiantDoll_Patrol_A3R2", 22f, -3.4f, 4.0f, 0f, SNGiantDoll.Mood.Patrol);
        d2.waypoints = Waypoints("DollPath_A3R2", new Vector3(18f, 0, -3.4f), new Vector3(28f, 0, -3.4f));
        var r2 = d2.gameObject.AddComponent<SNDollCatchReturn>(); r2.doll = d2;
        var s2 = new GameObject("SafeSpot_A3R2").transform; s2.position = new Vector3(15.5f, 0.15f, -1.5f); r2.safeSpot = s2;
        d2.viewDistance = 10f;
        var d4 = Doll("GiantDoll_Search_A3R4", 52f, -3.6f, 4.2f, 270f, SNGiantDoll.Mood.Patrol);
        d4.waypoints = Waypoints("DollPath_A3R4", new Vector3(48f, 0, -3.6f), new Vector3(57f, 0, -3.2f));
        var r4 = d4.gameObject.AddComponent<SNDollCatchReturn>(); r4.doll = d4;
        var s4 = new GameObject("SafeSpot_A3R4").transform; s4.position = new Vector3(45.5f, 0.15f, -1.5f); r4.safeSpot = s4;
        var d5 = Doll("GiantDoll_Chase_A3R5", 63f, -3.4f, 4.2f, 0f, SNGiantDoll.Mood.Dormant);
        d5.waypoints = Waypoints("DollPath_A3R5", new Vector3(64f, 0, -3.4f), new Vector3(74f, 0, -3.4f));
        var wake = Box("DollWake_Trigger_A3R5", new Vector3(62.5f, 2f, WZ), new Vector3(1f, 5f, 8f), true);
        var w = wake.AddComponent<SNDollWake>(); w.doll = d5;
        PointLight("RefugeLight_A3R6", new Vector3(82f, 3.0f, -2f), new Color(0.6f, 0.75f, 1f), 7f, 2.5f);
        PushCrate("Crate_Pushable_A3R7", 93f, -1.0f);
        PullCabinet("Cage_Pullable_A3R7", 98f, -6.5f, 90f, Vector3.forward);
        Lever("Lever_Portcullis", 108.6f, -2.6f);
        var g8 = Divider(111f, "Gate_A3R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
    }

    // ======================= ACT 4 : Boss & Mirror - The Furnace Warden's Clockwork Gear Hall (deep ember-crimson) =======================
    static void Act4()
    {
        for (int i = 0; i < 7; i++)
        {
            float x = 8f + i * 17f;
            P("CartoonFactory", "gear_small", "FloorGear_" + i, x, -0.2f, i * 30f, 0f, 9f, false, null, null, ArchTint * 0.85f);
        }
        P("AIK", "AIK_MD_Anvil", "Anvil_A4R1", 10f, -6.5f, 20f, 0f, 1.8f, true);
        PullCabinet("Cage_Pullable_A4R4", 52f, -2.4f, 0f, Vector3.right);
        var root = new GameObject("Boss_FurnaceWarden").transform;
        var l1 = PullCabinet("CageLock_Pullable_1", 66f, -7.8f, 0f, Vector3.forward);
        var l2 = PullCabinet("CageLock_Pullable_2", 80f, -7.8f, 0f, Vector3.forward);
        var l3 = PullCabinet("CageLock_Pullable_3", 92f, -7.8f, 0f, Vector3.forward);
        var block = PushCrate("RollCage_Pushable_Boss", 70f, -1.0f, 1.1f);
        var plate = Plate("Plate_Boss", 96f, -1.8f);
        var doll = Doll("GiantDoll_Boss_Placeholder", 84f, -5.5f, 6.5f, 0f, SNGiantDoll.Mood.Patrol);
        doll.waypoints = Waypoints("DollPath_Boss", new Vector3(66f, 0, -5.0f), new Vector3(80f, 0, -5.0f), new Vector3(94f, 0, -5.0f));
        doll.viewDistance = 11f;
        var gate = Divider(111f, "Gate_A4_Boss");
        Mirror(117f, null);
        var bf = root.gameObject.AddComponent<SNBossFight>();
        bf.doll = doll;
        bf.locks = new[] { l1.GetComponent<SNPullable>(), l2.GetComponent<SNPullable>(), l3.GetComponent<SNPullable>() };
        bf.block = block.GetComponent<SNPushable>();
        bf.plate = plate;
        var ag = GateLink(gate, null, null);
        ag.bossLock = bf;
        bf.exitGate = ag;
        var cp = new GameObject("BossCheckpoint").transform;
        cp.position = new Vector3(62f, 0.15f, -2f);
        bf.checkpoint = cp;
        PointLight("FurnaceGlow_1", new Vector3(66f, 2.5f, -7f), new Color(1f, 0.35f, 0.1f), 12f, 4f);
        PointLight("FurnaceGlow_2", new Vector3(92f, 2.5f, -7f), new Color(1f, 0.35f, 0.1f), 12f, 4f);
        PointLight("EmberGlow", new Vector3(80f, 3.5f, -2f), new Color(1f, 0.22f, 0.15f), 14f, 3f);
    }

    static void BuildGameplay()
    {
        var archerPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Timmy_Archer.prefab");
        var tinkPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Kaya_Tinkerer.prefab");
        var archer = (GameObject)PrefabUtility.InstantiatePrefab(archerPf);
        archer.transform.position = new Vector3(4.6f, 0.15f, WZ);
        archer.transform.rotation = Quaternion.Euler(0, 90f, 0);
        var tink = (GameObject)PrefabUtility.InstantiatePrefab(tinkPf);
        tink.transform.position = new Vector3(3.4f, 0.15f, WZ - 0.8f);
        tink.transform.rotation = Quaternion.Euler(0, 90f, 0);
        var comp = tink.GetComponent<SNCompanionAI>();
        comp.target = archer.transform;

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = FogColor();
        cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f;
        var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camGo.transform.position = archer.transform.position + CamOffset;
        camGo.transform.LookAt(archer.transform.position + Vector3.up * 1.2f);
        camGo.AddComponent<AudioListener>();
        var rig = camGo.AddComponent<SNCameraRig>();
        rig.offset = CamOffset;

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

        var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
        if (vp != null)
        {
            var vg = new GameObject("GlobalVolume");
            var v = vg.AddComponent<Volume>();
            v.isGlobal = true; v.sharedProfile = vp;
        }

        var rt = new GameObject("RoomTriggers").transform;
        for (int r = 1; r <= 8; r++)
        {
            float cx = X0 + (r - 0.5f) * 15f;
            var g = Box($"RoomTrigger_{r}", new Vector3(cx, 2f, (ZF + ZB) / 2f), new Vector3(15f, 6f, ZF - ZB + 1f), true, rt);
            var m = g.AddComponent<SNRoomMarker>();
            m.roomIndex = r; m.roomName = RoomNames[r - 1];
        }
    }

    public static Vector3 CamOffset => new Vector3(-6f, 7.5f, 17f);

    static Color FogColor() => Act == 1 ? new Color(0.27f, 0.19f, 0.11f) : Act == 2 ? new Color(0.30f, 0.11f, 0.03f) : Act == 3 ? new Color(0.09f, 0.13f, 0.19f) : new Color(0.17f, 0.035f, 0.03f);

    static void Lighting()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = FogColor();
        RenderSettings.ambientMode = AmbientMode.Flat;
        Color pc;
        if (Act == 1)
        {
            // dusty soot-amber dusk
            DirLight("AmberFill", new Color(1f, 0.76f, 0.52f), 0.6f, new Vector3(50f, 160f, 0));
            DirLight("DuskKey", new Color(1f, 0.66f, 0.40f), 0.45f, new Vector3(35f, 30f, 0));
            RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientLight = new Color(0.42f, 0.33f, 0.24f);
            pc = new Color(1f, 0.68f, 0.36f);
        }
        else if (Act == 2)
        {
            // molten orange-iron glow
            DirLight("MoltenFill", new Color(1f, 0.55f, 0.28f), 0.45f, new Vector3(50f, 160f, 0));
            DirLight("IronKey", new Color(1f, 0.48f, 0.22f), 0.35f, new Vector3(35f, 30f, 0));
            RenderSettings.fogDensity = 0.017f;
            RenderSettings.ambientLight = new Color(0.40f, 0.22f, 0.12f);
            pc = new Color(1f, 0.45f, 0.14f);
        }
        else if (Act == 3)
        {
            // cold slag-slate & steel-blue
            DirLight("SlateFill", new Color(0.62f, 0.74f, 0.95f), 0.5f, new Vector3(50f, 160f, 0));
            DirLight("SteelKey", new Color(0.72f, 0.80f, 1f), 0.3f, new Vector3(35f, 30f, 0));
            RenderSettings.fogDensity = 0.024f;
            RenderSettings.ambientLight = new Color(0.22f, 0.27f, 0.36f);
            pc = new Color(0.55f, 0.72f, 1f);
        }
        else
        {
            // deep ember-crimson
            DirLight("EmberFill", new Color(1f, 0.42f, 0.34f), 0.5f, new Vector3(50f, 160f, 0));
            DirLight("CrimsonKey", new Color(1f, 0.35f, 0.28f), 0.35f, new Vector3(35f, 30f, 0));
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.ambientLight = new Color(0.36f, 0.15f, 0.12f);
            pc = new Color(1f, 0.34f, 0.18f);
        }
        var lights = new GameObject("PracticalLights").transform;
        for (int i = 0; i < 8; i++)
        {
            PointLight("Practical_" + i, new Vector3(7f + i * 15f, 3.4f, -4.5f), pc, 12f, Act == 3 ? 2.6f : 3.2f, lights);
            if (Act == 2) PointLight("FurnaceGlow_" + i, new Vector3(7f + i * 15f, 1.6f, -8.2f), new Color(1f, 0.40f, 0.10f), 10f, 4f, lights);
            if (Act == 4) PointLight("GearGlow_" + i, new Vector3(7f + i * 15f, 3.0f, -8.5f), new Color(1f, 0.30f, 0.12f), 10f, 3f, lights);
        }
    }
}
