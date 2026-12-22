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

public static class SNOtherMapsTestBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string O = Root + "/Models/OtherMaps";
    const string Dir = "/workspace/spiral-nightmares/_maps2";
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
            if (n.StartsWith("UCX_") || n.Contains("_LOD1") || n.Contains("_LOD2") || n.Contains("collision"))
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

    // =====================================================================
    // Chapter 2 Candy Factory test
    // =====================================================================
    public const string CandyScene = Root + "/Scenes/SN_Test_CandyFactory.unity";
    // Hall: x from 0 to 43.2 (12 modules of 3.6 m), inside z from -9 to 0, back wall at z=-9.
    const float HX0 = 0f, HX1 = 43.2f, ZB = -9f, ZF = 0f;

    public static void BuildCandy()
    {
        log = new StringBuilder();
        darkCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        setRoot = new GameObject("Ch2_Test_CandyFactory_Set").transform;
        CandyFloor();
        CandyWalls();
        CandyDressing();
        CandySurroundings();
        BuildGameplay(new Vector3(3f, 0.05f, -3.2f), 90f, new Color(0.42f, 0.26f, 0.36f), new Vector3(-3f, 6.0f, 13f), new Vector3(2.5f, 1.0f, -3.5f));
        CandyLighting();
        Save(scene, CandyScene, "candy_build.txt");
        EditorApplication.Exit(0);
    }

    static void CandyFloor()
    {
        var p = new GameObject("Floor_CandyChecker").transform; p.SetParent(setRoot, false);
        // candy checker tile 2x2 m, top at y=0.04 -> shift so top is 0
        for (float x = HX0 + 1f; x < HX1; x += 2f)
            for (float z = ZB + 1f; z < ZF + 0.5f; z += 2f)
                Place("Candy", "floor_checker", $"Floor_{(int)x}_{(int)z}", p, x, z, 0f, -0.04f, 1.012f);
        // concrete mill floor slabs under everything as the base (top at -0.0 is hidden by candy tiles inside)
    }

    static void CandyWalls()
    {
        var p = new GameObject("Walls").transform; p.SetParent(setRoot, false);
        // back wall: mill floor derelict solid wall modules 3.6 m wide, 6 m tall. pivot exterior face centre.
        int i = 0;
        for (float x = HX0 + 1.8f; x < HX1; x += 3.6f, i++)
        {
            // wall module: size (3.6, 6, 0.32), min z=-0.32 -> interior face at z=0 in model. Place interior face at ZB.
            var w = Place("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "BackWall_" + i, p, x, ZB - 0.16f, 0f, 0f);
        }
        // candy tile dado along the back wall (pink tiled lower wall), 2 m wide, 3 m tall
        int k = 0;
        for (float x = HX0 + 1f; x < HX1; x += 2f, k++)
            Place("Candy", "wall_tile_pink", "BackDado_" + k, p, x, ZB + 0.13f, 0f, 0f);
        // left and right end walls (mill floor), running along z
        int j = 0;
        for (float z = ZB + 1.8f; z < ZF + 0.1f; z += 3.6f, j++)
        {
            Place("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "LeftWall_" + j, p, HX0 - 0.16f, z, 90f, 0f);
            Place("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "RightWall_" + j, p, HX1 + 0.16f, z, 90f, 0f);
        }
        // low candy-tile front lip on the camera side (dollhouse cut: 1.0 m tall pink tiles kept low by using... full 3m would block view)
    }

    static void CandyDressing()
    {
        var p = new GameObject("Dressing").transform; p.SetParent(setRoot, false);
        float S = 2.0f; // candy props scaled up: giant sweets, LN3 style
        // --- conveyor line along the hall, middle ---
        var belts = new GameObject("CandyBelts").transform; belts.SetParent(p, false);
        float bz = -4.2f;
        for (int n = 0; n < 9; n++)
            Place("Candy", "candy_belt_straight", "Belt_" + n, belts, 8f + n * 2f, bz, 90f, 0f, S);
        Place("Candy", "candy_belt_end_stop", "Belt_End", belts, 8f + 9 * 2f, bz, 90f, 0f, S);
        // sweets on the belt
        string[] sweets = { "wrapped_candy", "donut", "cookie", "cupcake", "gummy_bear", "lollipop" };
        for (int n = 0; n < 9; n++)
            Place("Candy", sweets[n % sweets.Length], "BeltSweet_" + n, belts, 8.6f + n * 2f, bz, 30f * n, 0.53f * S, S * 1.6f);
        // second belt line, crossing
        for (int n = 0; n < 4; n++)
            Place("Candy", "candy_belt_straight", "BeltB_" + n, belts, 33f, -1.2f - n * 0f + n * 0f, 0f, 0f, S);
        // --- storage: sugar sacks, crate stacks, egg crates ---
        Place("Candy", "sugar_sack", "Sack_0", p, 2.2f, -7.6f, 15f, 0f, S);
        Place("Candy", "sugar_sack", "Sack_1", p, 3.3f, -7.9f, -20f, 0f, S);
        Place("Candy", "sugar_sack", "Sack_2", p, 2.7f, -7.7f, 40f, 1.3f, S);
        Place("Candy", "candy_crate_stack", "Crates_0", p, 5.2f, -7.7f, 5f, 0f, S);
        Place("Candy", "egg_crate", "Eggs_0", p, 6.8f, -7.9f, -10f, 0f, S);
        Place("Candy", "candy_jar", "Jar_0", p, 6.6f, -6.6f, 0f, 0f, S * 1.5f);
        Place("Candy", "candy_cane_post", "Cane_0", p, 1.0f, -1.2f, 0f, 0f, 3f);
        Place("Candy", "candy_cane_post", "Cane_1", p, 42.2f, -1.2f, 0f, 0f, 3f);
        // giant sweets lying around
        Place("Candy", "gummy_bear", "GiantGummy_0", p, 30f, -7.2f, 25f, 0f, 6f);
        Place("Candy", "donut", "GiantDonut_0", p, 14f, -1.6f, 0f, 0f, 5f, 1f, new Vector3(80f, 0f, 10f));
        Place("Candy", "lollipop", "GiantLolly_0", p, 38f, -7.4f, 0f, 0f, 6f, 1f, new Vector3(0f, 0f, 75f));
        Place("Candy", "cupcake", "Cupcake_0", p, 20f, -7.5f, 0f, 0f, 4f);
        Place("Candy", "wrapped_candy", "Wrapped_0", p, 23f, -1.4f, 35f, 0f, 4f);
        Place("Candy", "cookie", "Cookie_0", p, 11f, -7.6f, 0f, 0f, 5f);
        Place("Candy", "candy_crate_stack", "Crates_1", p, 40.5f, -7.6f, -8f, 0f, S);
        Place("Candy", "sugar_sack", "Sack_3", p, 36f, -7.8f, 30f, 0f, S);
        // --- industrial dressing from the abandoned industrial sampler and mill floor ---
        Place("AIK", "AIK_MOD_Column_Concrete_8m", "Column_0", p, 10.8f, -8.3f, 0f, 0f);
        Place("AIK", "AIK_MOD_Column_Concrete_8m", "Column_1", p, 32.4f, -8.3f, 0f, 0f);
        Place("MillFloor", "SKC-Shop_B07-SAMPLER_016_Derelict_LOD0", "Cabinet_0", p, 16.5f, -8.6f, 0f, 0f);
        Place("MillFloor", "SKC-Shop_B07-SAMPLER_016_Derelict_LOD0", "Cabinet_1", p, 27f, -8.6f, 0f, 0f);
        Place("AIK", "AIK_MD_Drum_200L", "Drum_0", p, 18.2f, -8.0f, 0f, 0f, 1.5f);
        Place("AIK", "AIK_MD_Drum_200L", "Drum_1", p, 19.1f, -8.2f, 40f, 0f, 1.5f);
        Place("AIK", "AIK_LG_IBC", "IBC_0", p, 35.5f, -8.0f, 10f, 0f, 1.3f);
        Place("AIK", "AIK_SM_CableSpool_Small", "Spool_0", p, 25f, -1.3f, 0f, 0f, 2.5f);
        Place("AIK", "AIK_MD_Tarp_Heap", "Tarp_0", p, 29f, -8.0f, 20f, 0f, 1.5f);
        Place("AIK", "AIK_LG_Duct_Fallen", "Duct_0", p, 21.5f, -1.5f, 70f, 0f, 1.5f);
        // catwalk along the back wall, high up
        for (int n = 0; n < 12; n++)
            Place("MillFloor", "SKC-Shop_B07-SAMPLER_010_Derelict_LOD0", "Catwalk_" + n, p, 1.8f + n * 3.6f, ZB + 0.55f, 0f, 3.6f);
        // pendant lamps
        for (int n = 0; n < 6; n++)
            Place("AIK", "AIK_SM_Lamp_EnamelPendant_Drop1m", "Lamp_" + n, p, 3.6f + n * 7.2f, -4.5f, 0f, 4.3f, 1.6f);
    }

    static void CandySurroundings()
    {
        var root = new GameObject("Surroundings_Backdrop").transform; root.SetParent(setRoot, false);
        // ground outside the hall: the same candy checker tiles, slightly dimmed, so no black empty floor
        int gi = 0;
        for (float x = HX0 - 41f; x <= HX1 + 41f; x += 2f)
            for (float z = ZB - 21f; z <= ZF + 41f; z += 2f)
            {
                bool inside = x > HX0 - 0.1f && x < HX1 + 0.1f && z > ZB - 0.1f && z < ZF + 0.1f;
                if (inside) continue;
                float dist = Mathf.Max(0f, Mathf.Max(HX0 - x, x - HX1), Mathf.Max(ZB - z, z - ZF));
                float k = Mathf.Lerp(0.78f, 0.5f, Mathf.Clamp01(dist / 30f));
                Place("Candy", "floor_checker", "Ground_" + gi, root, x, z, 0f, -0.06f, 1.012f, k);
                gi++;
            }
        // more factory halls behind the back wall
        int bi = 0;
        for (int row = 0; row < 3; row++)
        {
            float z = ZB - 7f - row * 9f;
            float k = row == 0 ? 0.8f : (row == 1 ? 0.64f : 0.5f);
            for (float x = HX0 - 30f; x <= HX1 + 30f; x += 3.6f, bi++)
            {
                Place("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", $"BackHall_{row}_{bi}", root, x, z, 0f, -0.02f, 1f, k);
                if ((bi % 3) == 0) Place("AIK", "AIK_MOD_Column_Concrete_8m", $"BackCol_{row}_{bi}", root, x + 1.8f, z + 3f, 0f, -0.02f, 1f, k);
            }
        }
        // end walls seen from outside: pink candy tile panels on the outer faces
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? HX0 - 0.5f : HX1 + 0.5f;
            int k = 0;
            for (float z = ZB + 1f; z < ZF + 0.1f; z += 2f, k++)
                for (int h = 0; h < 2; h++)
                    Place("Candy", "wall_tile_pink", $"EndDado_{side}_{k}_{h}", root, x, z, side == 0 ? -90f : 90f, h * 3f, 1f, 0.8f);
        }
        // front of camera side: candy storage rows and a low pink tiled wall, dimmed into fog
        int fi = 0;
        for (float x = HX0 - 24f; x <= HX1 + 24f; x += 2f, fi++)
            Place("Candy", "wall_tile_pink", "FrontWall_" + fi, root, x, ZF + 22f, 180f, -0.02f, 1f, 0.62f);
        for (float x = HX0 - 20f; x <= HX1 + 20f; x += 7f)
        {
            Place("Candy", "sugar_sack", "FrontSack_" + x, root, x, ZF + 9f, x * 7f, -0.02f, 2.4f, 0.8f);
            Place("Candy", "candy_crate_stack", "FrontCrate_" + x, root, x + 2.8f, ZF + 11f, x * 3f, -0.02f, 2.4f, 0.8f);
            Place("Candy", "candy_jar", "FrontJar_" + x, root, x + 4.6f, ZF + 8f, 0f, -0.02f, 3f, 0.8f);
            Place("AIK", "AIK_MD_Drum_200L", "FrontDrum_" + x, root, x - 1.8f, ZF + 13f, 0f, -0.02f, 1.6f, 0.8f);
        }
    }

    static void CandyLighting()
    {
        DirLight("FillLight", new Color(0.95f, 0.75f, 0.82f), 0.7f, new Vector3(50f, 160f, 0));
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.40f, 0.25f, 0.34f);
        RenderSettings.fogDensity = 0.014f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.40f, 0.31f, 0.36f);
        var lights = new GameObject("PracticalLights").transform;
        for (int n = 0; n < 6; n++)
            Pt(lights, "Pendant_" + n, new Vector3(3.6f + n * 7.2f, 4.2f, -4.5f), new Color(1f, 0.82f, 0.72f), 11f, 3.2f);
    }

    // =====================================================================
    // Chapter 3 Carnevale test (fair grounds)
    // =====================================================================
    public const string CarnivalScene = Root + "/Scenes/SN_Test_Carnival.unity";

    public static void BuildCarnival()
    {
        log = new StringBuilder();
        darkCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        setRoot = new GameObject("Ch3_Test_Carnival_Set").transform;
        var g = new GameObject("Ground_Grass").transform; g.SetParent(setRoot, false);
        // Kenney castle ground tile 1x1 m, flat green grass. Scale 4 -> 4 m tiles, slight overlap.
        int gi = 0;
        for (float x = -44f; x <= 88f; x += 3.96f)
            for (float z = -44f; z <= 44f; z += 3.96f)
                Place("KenneyCastle", "ground", "Grass_" + (gi++), g, x, z, 0f, -0.02f, 4f);
        // dirt fair rows (Wandering Fair) laid as paths
        var paths = new GameObject("DirtPaths").transform; paths.SetParent(setRoot, false);
        int pi = 0;
        for (float x = 0f; x <= 44f; x += 4f)
            Place("Fair", "fair-row-wide-01", "Path_" + (pi++), paths, x, -3.5f, 0f, 0.0f);
        // back row: fair booths and toy stalls facing the camera
        var back = new GameObject("BackBooths").transform; back.SetParent(setRoot, false);
        float[] bx = { 3f, 9.5f, 16f, 22.5f, 29f, 35.5f, 41f };
        for (int i = 0; i < bx.Length; i++)
        {
            if (i % 2 == 0) Place("Fair", "fair-booth-stall-01", "Booth_" + i, back, bx[i], -9.5f, 0f, 0f);
            else Place("Fair", "fair-toy-stall-01", "ToyStall_" + i, back, bx[i], -8.8f, 0f, 0f);
        }
        // booth gables as side walls between booths
        for (int i = 0; i < bx.Length - 1; i++)
            Place("Fair", "fair-booth-gable-01", "Gable_" + i, back, (bx[i] + bx[i + 1]) / 2f, -10.5f, 90f, 0f);
        // lantern strings between posts along the back
        for (int i = 0; i < 9; i++)
            Place("Fair", "fair-lantern-string-4m-01", "Lanterns_" + i, back, 2f + i * 5f, -6.8f, 0f, 0f);
        // middle: rides and attractions
        var mid = new GameObject("Attractions").transform; mid.SetParent(setRoot, false);
        Place("Park", "SM_OP_Merry_Go_Round", "MerryGoRound", mid, 21f, -6.5f, 0f, 0f, 1.8f);
        Place("Park", "SM_OP_Park_Gazebo", "Gazebo", mid, 33f, -6.2f, 0f, 0f, 1.2f);
        Place("Fair", "fair-bowtop-wagon-01", "Wagon_0", mid, 6f, -6.5f, 10f, 0f);
        Place("Fair", "fair-bowtop-wagon-01", "Wagon_1", mid, 41f, -2f, -70f, 0f);
        Place("Park", "SM_OP_Swing_Set", "Swings", mid, 12f, -1.5f, 0f, 0f, 1.2f);
        Place("Park", "SM_OP_Slide", "Slide", mid, 28f, -1.2f, 180f, 0f, 1.1f);
        Place("Park", "SM_OP_Play_Tower", "PlayTower", mid, 36f, -1.5f, 0f, 0f);
        // props
        var props = new GameObject("Props").transform; props.SetParent(setRoot, false);
        float[] px = { 1.5f, 13f, 18f, 25f, 31f, 38.5f };
        for (int i = 0; i < px.Length; i++)
        {
            Place("Fair", "fair-barrel-01", "Barrel_" + i, props, px[i], -7.2f, 20f * i, 0f, 1.3f);
            Place("Fair", "fair-hay-bale-01", "Hay_" + i, props, px[i] + 1.2f, -7.4f, 15f * i, 0f, 1.3f);
        }
        for (int i = 0; i < 6; i++)
            Place("Park", "SM_OP_Picnic_Table", "Picnic_" + i, props, 4f + i * 7.5f, 1.2f, 0f, 0f);
        // rope barriers along the front edge of the path
        for (int i = 0; i < 11; i++)
            Place("Fair", "fair-rope-barrier-01", "Rope_" + i, props, 2f + i * 4f, 2.6f, 0f, 0f);
        // surroundings: more booths, wagons, park rides fading into fog
        var sur = new GameObject("Surroundings_Backdrop").transform; sur.SetParent(setRoot, false);
        for (int i = 0; i < 14; i++)
        {
            float x = -20f + i * 6.5f;
            if (i % 3 == 0) Place("Fair", "fair-booth-stall-01", "BackBooth2_" + i, sur, x, -20f, 0f, 0f, 1f, 0.75f);
            else if (i % 3 == 1) Place("Park", "SM_OP_Park_Gazebo", "BackGazebo_" + i, sur, x, -21f, 0f, 0f, 1.1f, 0.75f);
            else Place("Fair", "fair-bowtop-wagon-01", "BackWagon_" + i, sur, x, -19f, 30f, 0f, 1f, 0.75f);
            Place("Fair", "fair-lantern-string-4m-01", "BackLanterns_" + i, sur, x, -16f, 0f, 0f, 1f, 0.8f);
        }
        for (int i = 0; i < 12; i++)
        {
            float x = -18f + i * 7f;
            Place("Fair", "fair-toy-stall-01", "FrontStall_" + i, sur, x, 14f + (i % 2) * 3f, 180f, 0f, 1f, 0.7f);
            Place("Park", i % 2 == 0 ? "SM_OP_Swing_Set" : "SM_OP_Seesaw", "FrontRide_" + i, sur, x + 3f, 9f, 0f, 0f, 1f, 0.75f);
        }
        BuildGameplay(new Vector3(4f, 0.05f, -3.2f), 90f, new Color(0.16f, 0.12f, 0.24f), new Vector3(-3f, 6.0f, 13f), new Vector3(2.5f, 1.0f, -3.5f));
        DirLight("MoonFill", new Color(0.75f, 0.72f, 0.95f), 0.55f, new Vector3(50f, 160f, 0));
        DirLight("WarmKey", new Color(1f, 0.85f, 0.65f), 0.6f, new Vector3(40f, 20f, 0));
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.20f, 0.15f, 0.28f);
        RenderSettings.fogDensity = 0.014f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.40f, 0.36f, 0.46f);
        var lights = new GameObject("PracticalLights").transform;
        for (int n = 0; n < 9; n++)
            Pt(lights, "LanternLight_" + n, new Vector3(2f + n * 5f, 3.0f, -6.5f), new Color(1f, 0.75f, 0.45f), 9f, 2.5f);
        Save(scene, CarnivalScene, "carnival_build.txt");
        EditorApplication.Exit(0);
    }
}
