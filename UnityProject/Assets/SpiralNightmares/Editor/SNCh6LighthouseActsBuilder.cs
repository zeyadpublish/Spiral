// Spiral Nightmares - Chapter 6 "Mirror Lighthouse & True Finale", Acts 1-4 (8 rooms each), playable.
// Visible geometry only from already-imported free coastal packs used by SN_Test_Coast (KenneyCoast, Village, Pier, PolyHaven coast/fort,
// LighthouseCoastBaked = LighthouseCoast with its flat colours baked to PNG textures) plus the shared Lever / MagicMirror_Portal props and the iron gate.
// Only collision boxes, triggers and lights are invisible. Never writes Chapter 1-5 scenes.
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

public static class SNCh6LighthouseActsBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string O = Root + "/Models/OtherMaps/";
    const string OutDir = "/workspace/spiral-nightmares/_hosp/ch6";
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

    static string ScenePath => Root + "/Scenes/SN_Ch6_Act" + Act + "_MirrorLighthouse.unity";
    static string NextScene => Act < 4 ? "SN_Ch6_Act" + (Act + 1) + "_MirrorLighthouse" : "";
    static string[] RoomNames => Act == 1 ? new[] { "Room1_Flooded_Quay_Arrival", "Room2_Harbour_Lever_and_Gate", "Room3_Dock_Crate_and_Plate", "Room4_Net_Loft_Pull", "Room5_Fish_Market_Row", "Room6_Twin_Plates_Jetty", "Room7_Sunken_Street", "Room8_Gate_and_Mirror" }
        : Act == 2 ? new[] { "Room1_Lighthouse_Base_Entry", "Room2_Storm_Lock_Lever_and_Gate", "Room3_Pier_Crate_and_Plate", "Room4_Keeper_Store_Pull", "Room5_Lock_Gates_Pier", "Room6_Twin_Plates_Storm_Lock", "Room7_Breakwater_Walk", "Room8_Gate_and_Mirror" }
        : Act == 3 ? new[] { "Room1_Causeway_Entry", "Room2_Lantern_Gallery_Patrol", "Room3_Rock_Cover_Route", "Room4_Flooded_Causeway_Search", "Room5_The_Chase_Causeway", "Room6_Refuge_Gallery_Nook", "Room7_Mechanisms_Under_Watch", "Room8_Gate_and_Mirror" }
        : new[] { "Room1_Mirror_Room_Approach", "Room2_Hall_of_Reflections", "Room3_Shadow_Antechamber", "Room4_Reflection_Lock_Room", "Room5_Reflected_Shadow_Hall_West", "Room6_Reflected_Shadow_Hall_Middle", "Room7_Reflected_Shadow_Hall_East", "Room8_True_Finale_Mirror" };

    // Per-act tints applied to architecture and dressing.
    static Color ArchTint => Act == 1 ? new Color(0.80f, 0.88f, 1.00f)
        : Act == 2 ? new Color(0.70f, 0.98f, 0.90f)
        : Act == 3 ? new Color(0.66f, 0.64f, 0.98f)
        : new Color(0.90f, 0.84f, 1.06f);
    static Color FloorTint => Act == 1 ? new Color(0.78f, 0.87f, 1.00f)
        : Act == 2 ? new Color(0.66f, 0.96f, 0.88f)
        : Act == 3 ? new Color(0.62f, 0.60f, 0.95f)
        : new Color(0.88f, 0.82f, 1.05f);
    static Color SeaTint => Act == 1 ? new Color(0.62f, 0.74f, 0.92f)
        : Act == 2 ? new Color(0.42f, 0.86f, 0.76f)
        : Act == 3 ? new Color(0.40f, 0.38f, 0.78f)
        : new Color(0.55f, 0.48f, 0.80f);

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
            BindBakedTextures();
            Directory.CreateDirectory(OutDir);
            File.WriteAllText(OutDir + "/build.txt", "");
            for (int a = 1; a <= 4; a++) { Act = a; Build(); }
            SNCh6Verify.Run();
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
        roomsRoot = new GameObject("Ch6_Act" + Act + "_Rooms").transform;
        decoRoot = new GameObject("Ch6_Act" + Act + "_Set").transform;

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
        Debug.Log("[SNCh6LighthouseActsBuilder]\n" + log);
    }

    // LighthouseCoast ships flat colour materials; LighthouseCoastBaked holds copies whose colours were baked to PNG textures.
    static void BindBakedTextures()
    {
        string md = O + LB + "/Materials";
        int bound = 0;
        foreach (var mp in Directory.GetFiles(md, "*.mat"))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp.Replace('\\', '/'));
            if (!m) continue;
            string tp = O + LB + "/Textures/" + m.name + "_tex.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            if (!tex) { AssetDatabase.ImportAsset(tp); tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp); }
            if (!tex) { Debug.LogWarning("No baked texture " + tp); continue; }
            if (m.GetTexture("_BaseMap") != tex) { m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(m); }
            bound++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[SNCh6] baked lighthouse materials bound: " + bound);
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
        string dir = O + "Ch6Tint";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(O.TrimEnd('/'), "Ch6Tint");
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
    static GameObject Col(string name, float x, float z, float scale, Transform parent)
    {
        var go = PR(Root + "/Models/Chapter1/KN_column_large.fbx", name, x, z, 0f, parent, scale);
        Snap(go, x, z, 0f);
        ApplyTint(go, ArchTint * 0.85f);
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
    const string LB = "LighthouseCoastBaked";
    static readonly string[] Piers = { "modular_wooden_pier_section_01", "modular_wooden_pier_section_02", "modular_wooden_pier_section_03", "modular_wooden_pier_section_04" };
    static readonly string[] Houses = { "house_plaster_2f", "house_brick_1f", "house_plaster_1f_small", "house_brick_2f" };

    static void BuildArchitecture()
    {
        // ---- sea around the playable strip (textured Kenney water, large scaled tiles keep scenes lean) ----
        var sea = new GameObject("Sea_Water").transform; sea.SetParent(decoRoot, false);
        int wi = 0;
        float seaTop = Act == 3 ? -0.22f : -0.5f;
        float step = 8.0f;
        for (float x = -56f; x <= 176f; x += step)
            for (float z = -64f; z <= 48f; z += step)
            {
                float dist = Mathf.Max(0f, Mathf.Max(-6f - x, x - 126f), Mathf.Max(-14f - z, z - 4f));
                float k = Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(dist / 40f));
                PTop("KenneyCoast", "water", "Water_" + (wi++), x, z, (wi % 4) * 90f, seaTop, 8.05f, sea, SeaTint * k);
            }

        // ---- walking ground per act ----
        var g = new GameObject("Ground").transform; g.SetParent(decoRoot, false);
        int gi = 0;
        if (Act == 2)
        {
            // storm-lock pier deck: Poly Haven wooden pier planks
            for (float x = -6f; x <= 126f; x += 7.5f)
                for (float z = -12.2f; z <= 2.6f; z += 6.6f)
                    PTop("Pier", "modular_wooden_pier_planks", "Deck_" + (gi++), x, z, 90f, 0.0f, 3.0f, g, FloorTint);
        }
        else if (Act == 4)
        {
            // mirror room floor: village cobbles tinted moonlit silver-violet
            for (float x = -8f; x <= 128f; x += 7f)
                for (float z = -14f; z <= 3f; z += 7f)
                    PTop("Village", "Floor_UnevenBrick", "MirrorFloor_" + (gi++), x, z, (gi % 4) * 90f, 0.0f, 3.5f, g, FloorTint);
        }
        else
        {
            // flooded cobbled quay / causeway: village uneven brick, scaled up
            float sc = Act == 3 ? 3.0f : 3.5f;
            for (float x = -8f; x <= 128f; x += 2f * sc)
                for (float z = -13f; z <= 3f; z += 2f * sc)
                    PTop("Village", "Floor_UnevenBrick", "Cobble_" + (gi++), x, z, (gi % 4) * 90f, 0.0f, sc, g, FloorTint);
        }

        // ---- quay / pier edge along the camera side and back side where water meets the walkway ----
        var edge = new GameObject("Quay_Edges").transform; edge.SetParent(decoRoot, false);
        if (Act == 1 || Act == 3)
        {
            for (float x = -6f; x <= 126f; x += 2f)
                PTop("KenneyCoast", "dock-side", "QuayEdge_" + x, x, ZF + 0.55f, 0f, 0.02f, 2f, edge, ArchTint);
            if (Act == 3)
                for (float x = -6f; x <= 126f; x += 2f)
                    PTop("KenneyCoast", "dock-side", "BackEdge_" + x, x, ZB - 0.55f, 180f, 0.02f, 2f, edge, ArchTint);
        }

        var bw = new GameObject("BackWall").transform; bw.SetParent(decoRoot, false);
        if (Act == 1)
        {
            // flooded coastal town row: village houses standing in the mist behind the quay
            for (int i = 0; i < 11; i++)
                P("Village", Houses[i % Houses.Length], "House_" + i, -8f + i * 13.5f, -16.5f - (i % 2) * 1.2f, (i % 3 == 1) ? 180f : 0f, -0.4f, 1.05f, true, bw);
            for (int i = 0; i < 9; i++)
                P("Village", "Prop_WoodenFence_Single", "Fence_" + i, 2f + i * 14f, -11.0f, 0f, 0f, 1.1f, false, bw);
        }
        else if (Act == 2)
        {
            // lighthouse base: keeper houses, beach huts, rock breakwater and the tall lighthouse
            for (int i = 0; i < 6; i++)
                P("Village", i % 2 == 0 ? "house_brick_1f" : "house_plaster_1f_small", "KeeperBldg_" + i, -4f + i * 25f, -15.5f, (i % 2) * 15f, -0.3f, i % 2 == 0 ? 1.3f : 1.6f, true, bw);
            for (int i = 0; i < 16; i++)
                P(LB, i % 3 == 0 ? "sea_rock_large" : "cliff_chunk", "Breakwater_" + i, -6f + i * 8.5f, -11.6f, i * 37f, -0.6f, 1.1f, true, bw);
            P(LB, "lighthouse_tall", "Lighthouse_Tall", 60f, -24f, 0f, -0.3f, 1.6f, false, bw);
            for (float x = -6f; x <= 126f; x += 7.5f)
                P("Pier", Piers[(int)(Mathf.Abs(x) / 7.5f) % 4], "PierSide_" + x, x, ZF + 2.2f, 90f, -4.2f, 1.0f, false, edge);
        }
        else if (Act == 3)
        {
            // lantern gallery: cliff wall behind, signal lamp posts and small lighthouses along the flooded causeway
            for (int i = 0; i < 5; i++)
                P("PolyHaven", i % 2 == 0 ? "coastal_cliff_01_1k" : "coastal_cliff_02_1k", "CliffWall_" + i, -10f + i * 34f, -17f, 0f, -2.5f, 0.38f, true, bw, null, ArchTint * 0.9f);
            for (int i = 0; i < 10; i++)
                P(LB, "signal_lamp_post", "GalleryLamp_" + i, 4f + i * 12.5f, -9.6f, 0f, 0f, 1.3f, false, bw);
            P(LB, "lighthouse_small", "GalleryLighthouse_1", 30f, -14f, 0f, -0.3f, 1.4f, false, bw);
            P(LB, "lighthouse_small", "GalleryLighthouse_2", 92f, -14f, 0f, -0.3f, 1.4f, false, bw);
        }
        else
        {
            // finale mirror room: old stone fort walls, columns and standing mirrors
            for (int i = 0; i < 4; i++)
                P("PolyHaven", "modular_fort_01_1k", "FortWall_" + i, -8f + i * 42f, -20f, 0f, -0.3f, 0.42f, true, bw, null, ArchTint * 0.85f);
            for (int i = 0; i <= 10; i++)
                Col("MirrorColumn_" + i, -4f + i * 12.8f, -10.0f, 1.3f, bw);
            for (int i = 0; i < 6; i++)
            {
                var m = PR(Root + "/Models/Props/MagicMirror_Portal.fbx", "WallMirror_" + i, 8f + i * 20f, -9.3f, 0f, bw, 1.4f);
                Snap(m, 8f + i * 20f, -9.3f, 0f);
            }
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
        if (Act == 1)
        {
            // far town rows fading into the blue-slate mist, lighthouse on the headland
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 10; i++)
                    P("Village", Houses[(i + row + 1) % Houses.Length], $"BackHouse_{row}_{i}", -30f + i * 17f + row * 6f, -32f - row * 18f, (i % 2) * 90f, -0.45f, 1.15f, false, sur, null, ArchTint * (row == 0 ? 0.72f : 0.52f));
            P(LB, "lighthouse_tall", "BackLighthouse", 104f, -40f, 0f, -0.5f, 1.8f, false, sur, null, ArchTint * 0.7f);
            P("PolyHaven", "dutch_ship_medium_1k", "BackShip", 20f, -46f, 70f, -1.2f, 1f, false, sur, null, ArchTint * 0.6f);
        }
        else if (Act == 2)
        {
            for (int i = 0; i < 6; i++)
                P("PolyHaven", i % 2 == 0 ? "coastal_cliff_02_1k" : "coastal_cliff_01_1k", "BackCliff_" + i, -40f + i * 36f, -48f, i * 20f, -3f, 0.5f, false, sur, null, ArchTint * 0.6f);
            P("PolyHaven", "dutch_ship_medium_1k", "StormShip", 86f, -40f, 110f, -1.2f, 1.1f, false, sur, null, ArchTint * 0.65f);
            P(LB, "sea_stack", "BackSeaStack", -22f, -30f, 0f, -1f, 2.2f, false, sur, null, ArchTint * 0.7f);
        }
        else if (Act == 3)
        {
            for (int i = 0; i < 7; i++)
                P(LB, "sea_stack", "BackSeaStack_" + i, -30f + i * 28f, -36f - (i % 2) * 8f, i * 40f, -1.5f, 2.6f, false, sur, null, ArchTint * 0.65f);
            P(LB, "lighthouse_tall", "BackLighthouse", 60f, -52f, 0f, -0.5f, 2.4f, false, sur, null, ArchTint * 0.7f);
        }
        else
        {
            for (int i = 0; i < 3; i++)
                P("PolyHaven", "modular_fort_01_1k", "BackFort_" + i, -20f + i * 70f, -62f, 180f, -0.5f, 0.7f, false, sur, null, ArchTint * 0.55f);
            for (int i = 0; i < 8; i++)
                P("PolyHaven", "rock_face_01_1k", "BackRock_" + i, -30f + i * 25f, -40f, i * 30f, -1f, 2.5f, false, sur, null, ArchTint * 0.55f);
        }
        if (Act != 4)
        {
            P("PolyHaven", "coastal_cliff_02_1k", "Cliff_L", -44f, -12f, 90f, -3f, 0.6f, false, sur, null, ArchTint * 0.7f);
            P("PolyHaven", "coast_rocks_01_1k", "CoastRocks_R", 150f, -6f, 0f, -1.2f, 0.5f, false, sur, null, ArchTint * 0.7f);
        }

        // foreground (camera side): water, boats, piers and rocks as out-of-focus framing
        for (int i = 0; i < 9; i++)
        {
            float x = -6f + i * 16f;
            if (Act == 1)
            {
                string[] boats = { "boat-fishing-small", "boat-row-large", "boat-sail-a", "boat-row-small" };
                P("KenneyCoast", boats[i % 4], "FrontBoat_" + i, x, 8f + (i % 3) * 3f, i * 35f, -1.3f, 1.6f, false, sur, null, ArchTint * 0.8f);
                P(LB, "mooring_bollard", "FrontBollard_" + i, x + 6f, 4.2f, 0f, 0f, 1.3f, false, sur);
                if (i % 3 == 0) P("KenneyCoast", "buoy", "FrontBuoy_" + i, x + 9f, 16f, 0f, -1.2f, 1.5f, false, sur);
            }
            else if (Act == 2)
            {
                P(LB, "wooden_pier", "FrontPier_" + i, x, 9f, 90f, -2.2f, 1.2f, false, sur, null, ArchTint * 0.8f);
                P(LB, i % 2 == 0 ? "fishing_boat" : "rowboat", "FrontBoat_" + i, x + 7f, 14f + (i % 2) * 3f, i * 25f, -1.4f, 1.3f, false, sur, null, ArchTint * 0.8f);
                P(LB, "lobster_crate", "FrontLobsterCrate_" + i, x + 3f, 4.5f, i * 20f, 0f, 1.4f, false, sur);
            }
            else if (Act == 3)
            {
                P("PolyHaven", "coast_rocks_01_1k", "FrontRocks_" + i, x, 8f + (i % 2) * 3f, i * 30f, -1.0f, 0.18f, false, sur, null, ArchTint * 0.75f);
                P(LB, "kelp_clump", "FrontKelp_" + i, x + 6f, 5f, i * 45f, -0.3f, 1.6f, false, sur);
                P(LB, "sea_rock_small", "FrontSeaRock_" + i, x + 9f, 12f, i * 20f, -0.8f, 1.8f, false, sur, null, ArchTint * 0.75f);
            }
            else
            {
                Col("FrontColumn_" + i, x, 7.5f + (i % 2) * 2f, 1.6f, sur);
                var m = PR(Root + "/Models/Props/MagicMirror_Portal.fbx", "FrontMirror_" + i, x + 7f, 10f, 180f, sur, 1.5f);
                Snap(m, x + 7f, 10f, 0f); ApplyTint(m, ArchTint * 0.8f);
            }
        }
    }

    // ---------------- mechanisms ----------------
    static GameObject PushCrate(string name, float x, float z, float scale = 1f)
    {
        GameObject crate;
        if (Act == 2) crate = P(LB, "lobster_crate", name, x, z, 8f, 0f, 1.7f * scale);
        else if (Act == 3) crate = P("Village", "Prop_Crate", name, x, z, 8f, 0f, 2.0f * scale);
        else crate = P("Village", "Prop_Crate", name, x, z, 8f, 0f, 1.25f * scale);
        if (!crate) return null;
        var rb = crate.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var bc = crate.AddComponent<BoxCollider>(); FitBoxWorld(crate, bc);
        crate.AddComponent<SNPushable>();
        return crate;
    }
    static GameObject PullCabinet(string name, float x, float z, float yaw, Vector3 axis)
    {
        GameObject cab;
        if (Act == 2) cab = P("Village", "Prop_Wagon", name, x, z, yaw, 0f, 2.0f);
        else cab = P("Village", "Prop_Wagon", name, x, z, yaw, 0f, 1.0f);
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
        if (Act == 2) cap = P("Pier", "modular_wooden_pier_planks", name + "_Cap", x, z, 0f, 0f, 0.8f, false, root.transform);
        else cap = P("KenneyCoast", "dock-corner", name + "_Cap", x, z, 0f, 0f, 1.8f, false, root.transform);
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
            P("KenneyCoast", "boat-row-large", $"Divider_{x:F0}_0", x, ZB + 1.6f, 90f, 0f, 1.6f, true, p);
            P("Village", "Prop_Wagon", $"Divider_{x:F0}_1", x, ZF - 1.3f, 90f, 0f, 1.2f, true, p);
        }
        else if (Act == 2)
        {
            P("PolyHaven", "rock_face_01_1k", $"Divider_{x:F0}_0", x, ZB + 2.2f, 90f, 0f, 0.9f, true, p);
            P(LB, "sea_rock_large", $"Divider_{x:F0}_1", x, ZF - 1.2f, 90f, 0f, 1.0f, true, p);
        }
        else if (Act == 3)
        {
            P(LB, "cliff_chunk", $"Divider_{x:F0}_0", x, ZB + 1.6f, 90f, 0f, 1.2f, true, p);
            P(LB, "sea_rock_large", $"Divider_{x:F0}_1", x, ZF - 1.0f, 90f, 0f, 1.0f, true, p);
        }
        else
        {
            Col($"Divider_{x:F0}_0", x, ZB + 1.4f, 1.4f, p);
            Col($"Divider_{x:F0}_1", x, ZF - 0.9f, 1.4f, p);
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

    // ======================= ACT 1 : Arrival - Flooded Coastal Town & Docks (cold blue-slate mist) =======================
    static void Act1()
    {
        StdFlow("A1");
        P("Village", "Prop_Wagon", "Wagon_A1R1", 8f, -8.4f, 10f, 0f, 1f, true);
        P("Village", "Prop_Crate", "Crate_A1R1", 12f, -8.8f, 20f, 0f, 1.1f, true);
        P(LB, "fishing_net_pile", "Nets_A1R1", 2f, -8.8f, 0f, 0f, 1.3f);
        P(LB, "anchor", "Anchor_A1R1", 1.0f, -0.6f, 30f);
        P("KenneyCoast", "boat-row-small", "BeachedBoat_A1R2", 19f, -8.6f, 80f, 0f, 1.3f, true);
        P(LB, "lobster_crate", "LobsterCrates_A1R2", 23f, -8.8f, 15f, 0f, 1.3f);
        P(LB, "life_ring_stand", "LifeRing_A1R3", 38f, -8.8f);
        P("Village", "Prop_Crate", "Crate_A1R3", 42.5f, -0.4f, 20f, 0f, 1.0f);
        P("Village", "Prop_Crate", "Chest_A1R4", 49f, -9.0f, 0f, 0f, 1.4f);
        P("Village", "Prop_Wagon", "Wagon_A1R5", 70f, -8.4f, 190f, 0f, 1f, true);
        P(LB, "fishing_net_pile", "Nets_A1R5", 64f, -9.0f, 40f, 0f, 1.3f);
        P("KenneyCoast", "boat-fishing-small", "BeachedBoat_A1R6", 81f, -8.4f, 100f, 0f, 1.2f, true);
        P(LB, "driftwood_log", "Driftwood_A1R6", 75f, -0.2f, 20f, 0f, 1.3f);
        P("Village", "Prop_Crate", "Crate_A1R7", 88f, -9.0f, 0f, 0f, 1.2f, true);
        P("Village", "Prop_Crate", "Crate_A1R7b", 89.2f, -9.0f, 10f, 1.15f, 1.0f);
        P(LB, "anchor", "Anchor_A1R7", 95f, -8.6f, 70f, 0f, 1.3f);
        P(LB, "mooring_bollard", "Bollard_A1R8", 114.5f, -9.2f, 0f, 0f, 1.4f);
        for (int n = 0; n < 9; n++)
            P(LB, "signal_lamp_post", "QuayLamp_" + n, 2f + n * 14f, -9.4f, 0f, 0f, 1.2f, false, decoRoot);
    }

    // ======================= ACT 2 : Mechanisms - Lighthouse Base, Piers & Storm Locks (stormy teal-emerald) =======================
    static void Act2()
    {
        StdFlow("A2");
        P(LB, "fog_horn", "FogHorn_A2R1", 9f, -8.6f, 20f, 0f, 1.3f, true);
        P(LB, "telescope_stand", "Telescope_A2R1", 3f, -1.0f, 200f, 0f, 1.2f);
        P(LB, "anchor", "Anchor_A2R2", 20f, -8.8f, 0f, 0f, 1.4f);
        P(LB, "lobster_crate", "LobsterCrates_A2R3", 38f, -8.8f, 0f, 0f, 1.4f);
        P("KenneyCoast", "boat-sail-b", "SailBoat_A2R4", 57f, 6.5f, 20f, -1.4f, 1.4f, false, decoRoot);
        P(LB, "life_ring_stand", "LifeRing_A2R5", 69f, -8.8f, 0f, 0f, 1.2f);
        P("Village", "Prop_Crate", "Chest_A2R5", 72f, -0.4f, 15f, 0f, 1.4f);
        P(LB, "mooring_bollard", "Bollard_A2R6", 81.5f, -9.2f, 0f, 0f, 1.5f);
        P(LB, "fishing_net_pile", "Nets_A2R7", 92f, -8.8f, 0f, 0f, 1.4f);
        P("KenneyCoast", "ship-small", "Ship_A2R7", 96f, 12f, 80f, -1.6f, 1.2f, false, decoRoot);
        P(LB, "fog_horn", "FogHorn_A2R8", 114f, -8.8f, 0f, 0f, 1.2f);
        for (int n = 0; n < 6; n++)
            P(LB, "signal_lamp_post", "StormLamp_" + n, 6f + n * 21f, 0.6f, 0f, 0f, 1.2f, false, decoRoot);
    }

    // ======================= ACT 3 : Gauntlet - Lantern Gallery & Flooded Causeway (abyssal indigo-amber) =======================
    static void Act3()
    {
        for (int i = 0; i < 10; i++)
        {
            float x = 6f + i * 12f;
            P(LB, i % 2 == 0 ? "sea_rock_large" : "cliff_chunk", "CoverRock_" + i, x, (i % 3 == 0) ? -0.2f : -8.8f, i * 35f, -0.2f, 0.8f, true);
        }
        P(LB, "driftwood_log", "Driftwood_A3R1", 8f, -1.0f, 25f, 0f, 1.5f, true);
        P(LB, "fishing_net_pile", "Nets_A3R3", 41f, -0.2f, 0f, 0f, 1.4f);
        P("KenneyCoast", "boat-row-large", "WreckBoat_A3R6", 83f, -6.5f, 70f, -0.1f, 1.5f, true);
        P(LB, "kelp_clump", "Kelp_A3R4", 50f, -9.4f, 0f, 0f, 1.6f);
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
        PointLight("RefugeLight_A3R6", new Vector3(82f, 3.0f, -2f), new Color(1f, 0.72f, 0.36f), 7f, 2.5f);
        PushCrate("Crate_Pushable_A3R7", 93f, -1.0f);
        PullCabinet("Wagon_Pullable_A3R7", 98f, -6.5f, 90f, Vector3.forward);
        Lever("Lever_Portcullis", 108.6f, -2.6f);
        var g8 = Divider(111f, "Gate_A3R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
    }

    // ======================= ACT 4 : Boss & Mirror - The Reflected Shadow's Finale Mirror Room (moonlit silver-violet & obsidian) =======================
    static void Act4()
    {
        for (int i = 0; i < 7; i++)
        {
            float x = 8f + i * 17f;
            var m = PR(Root + "/Models/Props/MagicMirror_Portal.fbx", "SideMirror_" + i, x, -0.2f + 0f, 90f, null, 1.1f);
            Snap(m, x, 0.6f, 0f);
        }
        P("PolyHaven", "rock_face_01_1k", "Rock_A4R1", 10f, -6.5f, 20f, 0f, 0.6f, true);
        PullCabinet("Chest_Pullable_A4R4", 52f, -2.4f, 0f, Vector3.right);
        var root = new GameObject("Boss_ReflectedShadow").transform;
        var l1 = PullCabinet("ReflectionLock_Pullable_1", 66f, -7.8f, 0f, Vector3.forward);
        var l2 = PullCabinet("ReflectionLock_Pullable_2", 80f, -7.8f, 0f, Vector3.forward);
        var l3 = PullCabinet("ReflectionLock_Pullable_3", 92f, -7.8f, 0f, Vector3.forward);
        var block = PushCrate("Crate_Pushable_Boss", 70f, -1.0f, 1.1f);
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
        PointLight("MoonGlow_1", new Vector3(66f, 2.5f, -7f), new Color(0.75f, 0.65f, 1f), 12f, 4f);
        PointLight("MoonGlow_2", new Vector3(92f, 2.5f, -7f), new Color(0.75f, 0.65f, 1f), 12f, 4f);
        PointLight("SilverGlow", new Vector3(80f, 3.5f, -2f), new Color(0.85f, 0.85f, 1f), 14f, 3f);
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

    static Color FogColor() => Act == 1 ? new Color(0.36f, 0.43f, 0.52f) : Act == 2 ? new Color(0.10f, 0.30f, 0.28f) : Act == 3 ? new Color(0.06f, 0.05f, 0.16f) : new Color(0.16f, 0.13f, 0.24f);

    static void Lighting()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = FogColor();
        RenderSettings.ambientMode = AmbientMode.Flat;
        Color pc;
        if (Act == 1)
        {
            // cold blue-slate misty fog
            var sun = DirLight("MistSun", new Color(0.72f, 0.80f, 0.95f), 0.75f, new Vector3(50f, 150f, 0));
            sun.shadows = LightShadows.Soft;
            DirLight("SlateFill", new Color(0.60f, 0.68f, 0.82f), 0.3f, new Vector3(30f, -30f, 0));
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.ambientLight = new Color(0.40f, 0.45f, 0.54f);
            pc = new Color(0.75f, 0.84f, 1f);
        }
        else if (Act == 2)
        {
            // stormy teal-emerald sea spray
            DirLight("StormFill", new Color(0.45f, 0.85f, 0.78f), 0.6f, new Vector3(50f, 160f, 0));
            DirLight("SeaKey", new Color(0.55f, 0.95f, 0.80f), 0.35f, new Vector3(35f, 30f, 0));
            RenderSettings.fogDensity = 0.019f;
            RenderSettings.ambientLight = new Color(0.16f, 0.34f, 0.31f);
            pc = new Color(0.55f, 1f, 0.82f);
        }
        else if (Act == 3)
        {
            // eerie deep abyssal indigo with amber lanterns
            DirLight("AbyssFill", new Color(0.42f, 0.40f, 0.85f), 0.45f, new Vector3(50f, 160f, 0));
            DirLight("IndigoKey", new Color(0.50f, 0.48f, 0.95f), 0.25f, new Vector3(35f, 30f, 0));
            RenderSettings.fogDensity = 0.026f;
            RenderSettings.ambientLight = new Color(0.13f, 0.12f, 0.28f);
            pc = new Color(1f, 0.66f, 0.28f);
        }
        else
        {
            // stark moonlit silver-violet and deep obsidian
            DirLight("MoonFill", new Color(0.80f, 0.78f, 1f), 0.8f, new Vector3(55f, 170f, 0));
            DirLight("VioletKey", new Color(0.70f, 0.58f, 1f), 0.35f, new Vector3(30f, 20f, 0));
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientLight = new Color(0.26f, 0.23f, 0.38f);
            pc = new Color(0.82f, 0.74f, 1f);
        }
        var lights = new GameObject("PracticalLights").transform;
        for (int i = 0; i < 8; i++)
        {
            PointLight("Practical_" + i, new Vector3(7f + i * 15f, 3.4f, -4.5f), pc, 12f, Act == 3 ? 3.0f : 2.8f, lights);
            if (Act == 2) PointLight("SeaSprayGlow_" + i, new Vector3(7f + i * 15f, 1.6f, 3.0f), new Color(0.40f, 0.95f, 0.85f), 10f, 2.5f, lights);
            if (Act == 4) PointLight("MirrorGlow_" + i, new Vector3(7f + i * 15f, 3.0f, -8.5f), new Color(0.70f, 0.62f, 1f), 10f, 3f, lights);
        }
    }
}
