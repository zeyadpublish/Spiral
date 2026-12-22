// Spiral Nightmares - test scenes for other chapters built from free packs (itch.io, Poly Haven).
// Separate test scenes only: never writes any Chapter 1 scene.
// Visible geometry comes only from downloaded meshes. No primitives.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class SNFoundryCoastBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string O = Root + "/Models/OtherMaps";
    const string Dir = "/workspace/spiral-nightmares/_maps2/fc";
    static StringBuilder log;
    static Transform setRoot;
    static Dictionary<Material, Material> remap = new Dictionary<Material, Material>();
    static Dictionary<string, Material> darkCache = new Dictionary<string, Material>();
    static string packOf;

    // ---------------- helpers ----------------
    static string PackDir(string pack) => O + "/" + pack;

    static void UsePackMats(string pack)
    {
        remap.Clear();
        string md = PackDir(pack) + "/Materials";
        if (!Directory.Exists(md)) return;
        foreach (var mp in Directory.GetFiles(md, "*.mat"))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp.Replace('\\', '/'));
            if (m) remap[m] = m;
        }
    }

    static Material MatByName(string pack, string name) => AssetDatabase.LoadAssetAtPath<Material>(PackDir(pack) + "/Materials/" + name + ".mat");

    static Material Dark(Material src, float k)
    {
        if (!src) return null;
        string key = AssetDatabase.GetAssetPath(src) + "_" + Mathf.RoundToInt(k * 100);
        if (darkCache.TryGetValue(key, out var m) && m) return m;
        string dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(src)).Replace('\\', '/');
        string path = dir + "/" + src.name + "_Backdrop" + Mathf.RoundToInt(k * 100) + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        var c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
        m.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, 1f));
        m.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(m);
        darkCache[key] = m;
        return m;
    }

    static void ApplyMats(GameObject go, float dark = 1f)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                string mn = mats[i].name.Replace(" (Instance)", "");
                Material found = null;
                foreach (var kv in remap) if (kv.Value && kv.Value.name == mn) { found = kv.Value; break; }
                if (found) mats[i] = found;
                if (dark < 0.999f) mats[i] = Dark(mats[i], dark);
            }
            r.sharedMaterials = mats;
            if (dark < 0.999f) r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static void HideHelpers(GameObject go)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        {
            if (t == go.transform) continue;
            string n = t.name;
            if (n == "Cube" || n.StartsWith("UCX_") || n.Contains("_LOD1") || n.Contains("_LOD2") || n.Contains("collision"))
                t.gameObject.SetActive(false);
        }
    }

    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.gameObject.activeInHierarchy && r.enabled).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // Instantiate pack/model. scale multiplies. yaw around Y.
    static GameObject Inst(string pack, string model, string name, Transform parent, float scale = 1f)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(PackDir(pack) + "/" + model + ".obj");
        if (!src) src = AssetDatabase.LoadAssetAtPath<GameObject>(PackDir(pack) + "/" + model + ".fbx");
        if (!src) { log.AppendLine("MISSING " + pack + "/" + model); return null; }
        UsePackMats(pack);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = src.transform.localScale * scale;
        HideHelpers(go);
        ApplyMats(go);
        return go;
    }

    // Place so bounds centre x/z = (x,z) and bounds bottom = bottomY. yaw applied before measuring.
    static GameObject Place(string pack, string model, string name, Transform parent, float x, float z, float yaw = 0f, float bottomY = 0f, float scale = 1f, float dark = 1f, Vector3? extraEuler = null)
    {
        var go = Inst(pack, model, name, parent, scale);
        if (!go) return null;
        var baseRot = go.transform.localRotation;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * (extraEuler.HasValue ? Quaternion.Euler(extraEuler.Value) : Quaternion.identity) * baseRot;
        var b = WB(go);
        go.transform.position += new Vector3(x - b.center.x, bottomY - b.min.y, z - b.center.z);
        if (dark < 0.999f) ApplyMats(go, dark);
        return go;
    }

    // ---------------- gameplay shared ----------------
    static void BuildGameplay(Vector3 timmyPos, float yaw, Color bg, Vector3 camOffset, Vector3 lookOffset)
    {
        var archerPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Timmy_Archer.prefab");
        var tinkPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Kaya_Tinkerer.prefab");
        var archer = (GameObject)PrefabUtility.InstantiatePrefab(archerPf);
        archer.transform.position = timmyPos;
        archer.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var tink = (GameObject)PrefabUtility.InstantiatePrefab(tinkPf);
        tink.transform.position = timmyPos + new Vector3(-1.4f, 0f, -0.5f);
        tink.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var comp = tink.GetComponent<SNCompanionAI>();
        if (comp) comp.target = archer.transform;

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
        var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camGo.transform.position = timmyPos + camOffset;
        camGo.transform.LookAt(timmyPos + lookOffset);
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

        var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
        if (vp != null)
        {
            var vg = new GameObject("GlobalVolume");
            var v = vg.AddComponent<Volume>();
            v.isGlobal = true; v.sharedProfile = vp;
        }
    }

    static Light DirLight(string n, Color c, float inten, Vector3 euler)
    {
        var g = new GameObject(n); var l = g.AddComponent<Light>();
        l.type = LightType.Directional; l.color = c; l.intensity = inten; l.shadows = LightShadows.Soft;
        g.transform.rotation = Quaternion.Euler(euler);
        return l;
    }
    static Light Pt(Transform parent, string n, Vector3 p, Color c, float range, float inten)
    {
        var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.position = p;
        var pl = g.AddComponent<Light>(); pl.type = LightType.Point; pl.color = c; pl.range = range; pl.intensity = inten; pl.shadows = LightShadows.Soft;
        return pl;
    }

    static void Save(UnityEngine.SceneManagement.Scene scene, string path, string logName)
    {
        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.SaveAssets();
        log.AppendLine("Scene saved " + path);
        File.WriteAllText(Dir + "/" + logName, log.ToString());
        Debug.Log(log.ToString());
    }

    static GameObject PlaceTop(string pack, string model, string name, Transform parent, float x, float z, float yaw, float topY, float scale = 1f, float dark = 1f)
    {
        var go = Inst(pack, model, name, parent, scale);
        if (!go) return null;
        var baseRot = go.transform.localRotation;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * baseRot;
        var b = WB(go);
        go.transform.position += new Vector3(x - b.center.x, topY - b.max.y, z - b.center.z);
        if (dark < 0.999f) ApplyMats(go, dark);
        return go;
    }

    // =====================================================================
    // Chapter 5 Foundry of Hollows test
    // =====================================================================
    public const string CoastScene = Root + "/Scenes/SN_Test_Coast.unity";
    public const string FoundryScene = Root + "/Scenes/SN_Test_Foundry.unity";

    public static void BuildFoundry()
    {
        log = new StringBuilder();
        darkCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        setRoot = new GameObject("Ch5_Test_Foundry_Set").transform;

        // ---- ground: derelict mill floor slabs (3.6 m) over the whole view ----
        var g = new GameObject("Ground").transform; g.SetParent(setRoot, false);
        int gi = 0;
        for (float x = -46.8f; x <= 93.6f; x += 3.6f)
            for (float z = -50f; z <= 40f; z += 3.6f)
            {
                float dist = Mathf.Max(0f, Mathf.Max(-2f - x, x - 52f), Mathf.Max(-11f - z, z - 3f));
                float k = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(dist / 35f));
                Place("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "Floor_" + (gi++), g, x, z, ((gi % 4) * 90f), -0.2f, 1f, k);
            }

        // ---- back wall: brick factory facades (Poly Haven modular facade, assembled) ----
        var bw = new GameObject("BackWall_Facade").transform; bw.SetParent(setRoot, false);
        string[] fac = { "facade_garage_12m", "facade_windows_12m", "facade_door_12m", "facade_windows_12m", "facade_garage_12m" };
        for (int i = 0; i < fac.Length; i++)
            Place("Facade", fac[i], "Facade_" + i, bw, 0f + i * 12f, -10.6f, 0f, -0.05f);
        // mill walls closing the ends
        Place("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "EndWall_L", bw, -7.8f, -10.6f, 0f, -0.05f);
        Place("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "EndWall_R", bw, 55.8f, -10.6f, 0f, -0.05f);
        // concrete columns in front of the facade
        for (int i = 0; i <= 8; i++)
            Place("AIK", "AIK_MOD_Column_Concrete_8m", "Column_" + i, bw, -6f + i * 7.5f, -9.6f, 0f, -0.02f);
        // roller shutters / loading doors on the facade line
        Place("PolyHaven", "rollershutter_door_1k", "Shutter_1", bw, 15f, -10.2f, 0f, 0f, 1.2f);
        Place("Warehouse", "SM_OP_Loading_Dock_Door", "DockDoor_1", bw, 45f, -10.1f, 0f, 0f);

        // ---- bay 1 (x -4..12): foundry yard / loading ----
        var b1 = new GameObject("Bay1_Yard").transform; b1.SetParent(setRoot, false);
        Place("Warehouse", "SM_OP_Shipping_Container", "Container_1", b1, 1.5f, -7.6f, 0f, 0f);
        Place("Warehouse", "SM_OP_Shipping_Container", "Container_2", b1, 1.5f, -7.6f, 0f, 2.59f);
        Place("OGAIndustrial", "container_mat", "OGAContainer_1", b1, 8.5f, -8.2f, 0f, 0f, 0.55f);
        Place("Warehouse", "SM_OP_Forklift", "Forklift", b1, 6f, -4.5f, 120f, 0f);
        Place("Warehouse", "SM_OP_Pallet_Stack", "PalletStack_1", b1, 10.5f, -3.2f, 15f, 0f);
        Place("Warehouse", "SM_OP_Pallet_Jack", "PalletJack", b1, 11.8f, -4.6f, 70f, 0f);
        Place("AIK", "AIK_MD_Drum_200L", "Drum_1", b1, 3.6f, -2.2f, 0f, 0f);
        Place("AIK", "AIK_MD_Drum_200L", "Drum_2", b1, 4.3f, -2.5f, 40f, 0f);
        Place("AIK", "AIK_MD_Tyre_Truck", "Tyre_1", b1, 0.2f, -3.5f, 0f, 0f);

        // ---- bay 2 (x 12..24): smelting hall with tanks and furnace pipes ----
        var b2 = new GameObject("Bay2_Smelting").transform; b2.SetParent(setRoot, false);
        Place("OGAIndustrial", "tank_2_mat", "SmeltTank_1", b2, 14.5f, -7.8f, 0f, 0f, 0.8f);
        Place("OGAIndustrial", "tank_mat", "SmeltTank_2", b2, 20f, -8.0f, 0f, 0f, 0.8f);
        Place("OGAIndustrial", "tank_control_panel_mat", "TankPanel", b2, 17.4f, -7.2f, 0f, 0f);
        Place("OGAIndustrial", "pipe_10", "SmeltPipes", b2, 22.5f, -8.5f, 0f, 0f, 0.7f);
        Place("AIK", "AIK_MD_Anvil", "Anvil", b2, 16.5f, -3.8f, 20f, 0f, 1.4f);
        Place("AIK", "AIK_LG_DrillPress", "DrillPress", b2, 19.5f, -4.2f, 0f, 0f, 1.2f);
        Place("AIK", "AIK_MD_Bench_Locker", "Bench", b2, 13f, -8.6f, 0f, 0f);

        // ---- bay 3 (x 24..36): pipe hall ----
        var b3 = new GameObject("Bay3_PipeHall").transform; b3.SetParent(setRoot, false);
        Place("OGAIndustrial", "pipe_01", "PipeRun_1", b3, 27f, -8.6f, 0f, 0f, 0.8f);
        Place("OGAIndustrial", "pipe_04", "PipeRun_2", b3, 33f, -8.8f, 0f, 0f, 0.8f);
        Place("OGAIndustrial", "tank_capsule_mat", "CapsuleTank", b3, 30f, -7.6f, 0f, 0f, 0.75f);
        Place("OGAIndustrial", "pipe_11", "PipeJunction", b3, 35f, -6.8f, 30f, 0f, 0.8f);
        Place("AIK", "AIK_LG_Duct_Fallen", "FallenDuct", b3, 26f, -3.5f, 25f, 0f, 1.3f);
        Place("AIK", "AIK_LG_IBC", "IBC_1", b3, 32f, -3.2f, 10f, 0f);
        Place("PolyHaven", "modular_industrial_pipes_01_pipe02", "VertPipe_1", b3, 24.6f, -9.2f, 0f, 0f, 3f);

        // ---- bay 4 (x 36..50): warehouse storage ----
        var b4 = new GameObject("Bay4_Warehouse").transform; b4.SetParent(setRoot, false);
        Place("Warehouse", "SM_OP_Pallet_Rack", "Rack_1", b4, 38.5f, -8.4f, 0f, 0f);
        Place("Warehouse", "SM_OP_Pallet_Rack", "Rack_2", b4, 41.6f, -8.4f, 0f, 0f);
        Place("Warehouse", "SM_OP_Pallet_Rack", "Rack_3", b4, 38.5f, -8.4f, 0f, 3.8f);
        Place("Warehouse", "SM_OP_Parcel_Stack", "Parcels_1", b4, 44.5f, -7.8f, 0f, 0f);
        Place("Warehouse", "SM_OP_Sorting_Bins", "SortBins", b4, 48f, -8.2f, 0f, 0f);
        Place("Warehouse", "SM_OP_Roll_Cage", "RollCage_1", b4, 46.5f, -4.5f, 30f, 0f);
        Place("Warehouse", "SM_OP_Packing_Table", "PackTable", b4, 42.5f, -3.6f, 0f, 0f);
        Place("Warehouse", "SM_OP_Delivery_Van", "Van", b4, 50.5f, -5.5f, 90f, 0f);
        Place("AIK", "AIK_LG_Transformer", "Transformer", b4, 36.2f, -3f, 0f, 0f);

        // catwalk along the back above the floor
        for (int n = 0; n < 14; n++)
            Place("MillFloor", "SKC-Shop_B07-SAMPLER_010_Derelict_LOD0", "Catwalk_" + n, setRoot, 0f + n * 3.6f, -9.3f, 0f, 4.2f);

        // pendant lamps
        for (int n = 0; n < 7; n++)
            PlaceTop("AIK", "AIK_SM_Lamp_EnamelPendant_Drop1m", "Lamp_" + n, setRoot, 1f + n * 7.5f, -5f, 0f, 6.4f, 1.6f);

        // ---- surroundings: works buildings, tanks, chimneys, towers fading into fog ----
        var sur = new GameObject("Surroundings_Backdrop").transform; sur.SetParent(setRoot, false);
        for (int row = 0; row < 2; row++)
        {
            float z = -20f - row * 24f;
            float k = row == 0 ? 0.8f : 0.6f;
            for (int i = 0; i < 9; i++)
            {
                float x = -30f + i * 13f + row * 5f;
                string m = fac[(i + row) % fac.Length];
                Place("Facade", m, $"BackFacade_{row}_{i}", sur, x, z, 0f, -0.05f, 1.3f, k);
            }
        }
        Place("OGAIndustrial", "garage_mat", "BackGarage_1", sur, -20f, -16f, 0f, -0.05f, 1f, 0.8f);
        Place("OGAIndustrial", "garage_2_mat", "BackGarage_2", sur, 66f, -17f, 0f, -0.05f, 1f, 0.8f);
        Place("OGAIndustrial", "big_tank_mat", "BackBigTank", sur, 62f, -24f, 0f, -0.05f, 1f, 0.7f);
        Place("OGAIndustrial", "tower_mat", "BackTower", sur, -28f, -34f, 0f, -0.05f, 1f, 0.6f);
        Place("OGAIndustrial", "tower_2_mat", "BackTower2", sur, 78f, -36f, 0f, -0.05f, 1f, 0.6f);
        Place("OGAIndustrial", "chimney_mat", "BackChimney_1", sur, 8f, -32f, 0f, -0.05f, 1f, 0.6f);
        Place("OGAIndustrial", "chimney_mat", "BackChimney_2", sur, 44f, -38f, 0f, -0.05f, 1.2f, 0.55f);
        Place("OGAIndustrial", "tank_sphere_mat", "BackSphere", sur, 30f, -26f, 0f, 0f, 1f, 0.65f);
        // sides
        Place("OGAIndustrial", "container_mat", "SideContainer_L", sur, -14f, -4f, 90f, 0f, 0.8f, 0.8f);
        Place("Warehouse", "SM_OP_Shipping_Container", "SideContainer_R", sur, 60f, -2f, 0f, 0f, 1f, 0.8f);
        // foreground (camera side): crates, drums, containers, low walls so the near floor is not empty
        for (int i = 0; i < 8; i++)
        {
            float x = -6f + i * 8f;
            Place("AIK", "AIK_MD_Drum_200L", "FrontDrum_" + i, sur, x, 8f + (i % 2) * 2f, i * 30f, 0f, 1.5f, 0.8f);
            Place("Warehouse", "SM_OP_Pallet_Stack", "FrontPallet_" + i, sur, x + 3f, 10f, i * 20f, 0f, 1.4f, 0.8f);
            Place("AIK", "AIK_MD_Tarp_Heap", "FrontTarp_" + i, sur, x + 5.5f, 7f, i * 45f, 0f, 1.6f, 0.8f);
        }
        Place("Warehouse", "SM_OP_Shipping_Container", "FrontContainer_1", sur, 4f, 15f, 10f, 0f, 1f, 0.7f);
        Place("OGAIndustrial", "container_mat", "FrontContainer_2", sur, 36f, 16f, -8f, 0f, 0.8f, 0.7f);
        Place("OGAIndustrial", "tank_mat", "FrontTank", sur, 20f, 17f, 0f, 0f, 1f, 0.7f);

        BuildGameplay(new Vector3(4f, 0.05f, -3.2f), 90f, new Color(0.20f, 0.12f, 0.07f), new Vector3(-3f, 6.0f, 13f), new Vector3(2.5f, 1.0f, -3.5f));
        DirLight("AmberFill", new Color(1f, 0.72f, 0.48f), 0.55f, new Vector3(50f, 160f, 0));
        DirLight("RustKey", new Color(1f, 0.6f, 0.35f), 0.45f, new Vector3(35f, 30f, 0));
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.24f, 0.14f, 0.08f);
        RenderSettings.fogDensity = 0.016f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.40f, 0.30f, 0.23f);
        var lights = new GameObject("PracticalLights").transform;
        for (int n = 0; n < 7; n++)
            Pt(lights, "Pendant_" + n, new Vector3(1f + n * 7.5f, 4.6f, -5f), new Color(1f, 0.66f, 0.34f), 12f, 3.5f);
        Pt(lights, "FurnaceGlow_1", new Vector3(18f, 1.5f, -7f), new Color(1f, 0.42f, 0.12f), 10f, 4f);
        Pt(lights, "FurnaceGlow_2", new Vector3(30f, 1.5f, -6.5f), new Color(1f, 0.45f, 0.15f), 9f, 3f);
        Save(scene, FoundryScene, "foundry_build.txt");
        EditorApplication.Exit(0);
    }

    // =====================================================================
    // Chapter 6 Mirror Lighthouse test - Act 1 flooded coastal town and docks
    // =====================================================================
    public static void BuildCoast()
    {
        log = new StringBuilder();
        darkCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        setRoot = new GameObject("Ch6_Test_Coast_Set").transform;
        const float WATER_TOP = -0.62f;   // flood water
        const float QUAY_TOP = -0.2f;     // street / quay walking level (0.4 m above the water)

        // ---- sea: textured Kenney water tiles everywhere (dark blue, wave texture) ----
        var sea = new GameObject("Sea_Water").transform; sea.SetParent(setRoot, false);
        int wi = 0;
        for (float x = -60f; x <= 110f; x += 4f)
            for (float z = -60f; z <= 60f; z += 4f)
            {
                float dist = Mathf.Max(0f, Mathf.Max(-4f - x, x - 50f), Mathf.Max(-20f - z, z - 30f));
                float k = Mathf.Lerp(0.95f, 0.45f, Mathf.Clamp01(dist / 40f));
                PlaceTop("KenneyCoast", "water", "Water_" + (wi++), sea, x, z, (wi % 4) * 90f, WATER_TOP, 4.02f, k);
            }

        // ---- flooded cobbled street / quay: sunken so water lies over part of it ----
        var street = new GameObject("Quay_Cobbles").transform; street.SetParent(setRoot, false);
        int si = 0;
        for (float x = -30f; x <= 76f; x += 1.98f)
            for (float z = -12f; z <= 3.0f; z += 1.98f)
            {
                float dist = Mathf.Max(0f, Mathf.Max(-2f - x, x - 50f));
                float k = Mathf.Lerp(0.9f, 0.5f, Mathf.Clamp01(dist / 25f));
                PlaceTop("Village", "Floor_UnevenBrick", "Cobble_" + (si++), street, x, z, (si % 4) * 90f, QUAY_TOP - 0.35f, 1f, k);
            }

        // ---- town row behind the street ----
        var town = new GameObject("Town_Houses").transform; town.SetParent(setRoot, false);
        string[] hs = { "house_plaster_2f", "house_brick_1f", "house_plaster_1f_small", "house_brick_2f", "house_plaster_2f", "house_brick_1f" };
        float[] hx = { -4f, 5.5f, 14f, 22.5f, 32f, 41.5f, 50f };
        for (int i = 0; i < hx.Length; i++)
            Place("Village", hs[i % hs.Length], "House_" + i, town, hx[i], -16.5f - (i % 2) * 1.5f, (i == 1 || i == 5) ? 90f : 0f, QUAY_TOP - 0.36f);
        // second row further back
        for (int i = 0; i < 9; i++)
            Place("Village", hs[(i + 2) % hs.Length], "BackHouse_" + i, town, -24f + i * 11f, -30f - (i % 3) * 2f, (i % 3) * 90f, QUAY_TOP - 0.36f, 1f, 0.75f);
        for (int i = 0; i < 9; i++)
            Place("Village", hs[(i + 1) % hs.Length], "FarHouse_" + i, town, -28f + i * 12f, -46f, (i % 2) * 90f, QUAY_TOP - 0.36f, 1.1f, 0.55f);

        // ---- docks: Poly Haven wooden pier sections running out into the water ----
        var docks = new GameObject("Docks_Piers").transform; docks.SetParent(setRoot, false);
        string[] ps = { "modular_wooden_pier_section_01", "modular_wooden_pier_section_02", "modular_wooden_pier_section_03", "modular_wooden_pier_section_04" };
        int pi = 0;
        foreach (float px in new[] { 9f, 27f, 44f })
            for (int s = 0; s < 4; s++)
                PlaceTop("Pier", ps[(s + pi) % 4], $"Pier_{pi}_{s}", docks, px, 4.5f + s * 3.35f, 0f, QUAY_TOP + 0.05f);
        pi++;
        // harbour edge: Kenney stone dock pieces along the quay edge
        // quay edge: stone dock-side pieces laid along z = 3.9, their top flush with the quay
        for (float x = -30f; x <= 76f; x += 2f)
            PlaceTop("KenneyCoast", "dock-side", "DockEdge_" + x, docks, x, 3.9f, 0f, QUAY_TOP, 2f);

        // ---- boats ----
        var boats = new GameObject("Boats").transform; boats.SetParent(setRoot, false);
        Place("KenneyCoast", "boat-fishing-small", "Boat_Fish_1", boats, 12.5f, 9f, 10f, WATER_TOP - 0.35f, 1.6f);
        Place("KenneyCoast", "boat-row-large", "Boat_Row_1", boats, 24f, 12f, -20f, WATER_TOP - 0.2f, 1.6f);
        Place("KenneyCoast", "boat-sail-a", "Boat_Sail_1", boats, 35f, 7.6f, 30f, WATER_TOP - 0.3f, 1.2f);
        Place("KenneyCoast", "boat-row-small", "Boat_Row_2", boats, 47f, 8f, 80f, WATER_TOP - 0.2f, 1.6f);
        Place("KenneyCoast", "ship-small", "Ship_Small_1", boats, 38f, 38f, 100f, WATER_TOP - 0.8f, 1.3f);
        Place("KenneyCoast", "buoy", "Buoy_1", boats, 14f, 27f, 0f, WATER_TOP - 0.3f, 1.5f);
        Place("KenneyCoast", "buoy", "Buoy_2", boats, 50f, 30f, 0f, WATER_TOP - 0.3f, 1.5f);
        Place("PolyHaven", "dutch_ship_medium_1k", "DutchShip_Far", boats, 5f, 42f, 80f, WATER_TOP - 1.5f, 1f, 0.7f);

        // ---- props on the street ----
        var props = new GameObject("StreetProps").transform; props.SetParent(setRoot, false);
        float[] cx = { 1f, 12f, 19f, 30f, 37f, 48f };
        for (int i = 0; i < cx.Length; i++)
        {
            Place("Village", "Prop_Crate", "Crate_" + i, props, cx[i], -9.5f + (i % 2), i * 25f, QUAY_TOP - 0.35f, 1.1f);
            if (i % 2 == 0) Place("Village", "Prop_Crate", "CrateB_" + i, props, cx[i] + 1.2f, -9.2f, i * 10f, QUAY_TOP - 0.35f, 0.9f);
        }
        Place("Village", "Prop_Wagon", "Wagon_1", props, 16f, -10f, 70f, QUAY_TOP - 0.35f);
        Place("Village", "Prop_Wagon", "Wagon_2", props, 40f, -10.5f, -40f, QUAY_TOP - 0.35f);
        for (int i = 0; i < 6; i++)
            Place("Village", "Prop_WoodenFence_Single", "Fence_" + i, props, -2f + i * 2.1f, -12.2f, 0f, QUAY_TOP - 0.35f);
        // lantern posts: industrial wall lamps on posts made from pier poles? use AIK pendant lamps hanging from... use wall lamps mounted on fence posts
        for (int i = 0; i < 6; i++)
            Place("Fair", "fair-rope-post-01", "LampPost_" + i, props, 3f + i * 8.5f, -7.5f, 0f, QUAY_TOP - 0.35f, 1.4f);

        // ---- rocks and cliffs at the sides and far shore ----
        var rocks = new GameObject("Rocks_Cliffs").transform; rocks.SetParent(setRoot, false);
        Place("PolyHaven", "rock_face_01_1k", "Rock_L1", rocks, -12f, 8f, 20f, WATER_TOP - 1.2f, 1.6f, 0.85f);
        Place("PolyHaven", "rock_face_01_1k", "Rock_R1", rocks, 58f, 10f, 140f, WATER_TOP - 1.2f, 1.8f, 0.85f);
        Place("PolyHaven", "rock_face_01_1k", "Rock_F1", rocks, 24f, 30f, 60f, WATER_TOP - 1.0f, 1.4f, 0.7f);
        Place("PolyHaven", "coastal_cliff_02_1k", "Cliff_L", rocks, -34f, -10f, 90f, WATER_TOP - 2f, 1f, 0.7f);
        Place("PolyHaven", "coastal_cliff_01_1k", "Cliff_Back", rocks, 70f, -40f, 0f, WATER_TOP - 2f, 1f, 0.55f);

        BuildGameplay(new Vector3(4f, QUAY_TOP - 0.3f, -3.2f), 90f, new Color(0.10f, 0.14f, 0.20f), new Vector3(-3f, 6.0f, 13f), new Vector3(2.5f, 1.0f, -3.5f));
        DirLight("MoonFill", new Color(0.62f, 0.74f, 0.95f), 0.6f, new Vector3(50f, 160f, 0));
        DirLight("ColdKey", new Color(0.75f, 0.82f, 1f), 0.35f, new Vector3(35f, 30f, 0));
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.16f, 0.21f, 0.28f);
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.30f, 0.36f, 0.45f);
        var lights = new GameObject("PracticalLights").transform;
        for (int n = 0; n < 6; n++)
            Pt(lights, "Lantern_" + n, new Vector3(3f + n * 8.5f, 2.6f, -7.3f), new Color(1f, 0.78f, 0.48f), 9f, 2.6f);
        for (int n = 0; n < hx.Length; n++)
            Pt(lights, "WindowGlow_" + n, new Vector3(hx[n], 2.2f, -12.5f), new Color(1f, 0.72f, 0.42f), 7f, 1.6f);
        Save(scene, CoastScene, "coast_build.txt");
        EditorApplication.Exit(0);
    }
}
