// Spiral Nightmares - Chapter 4 "Abandoned Institute / Hospital", Acts 1-4 (8 rooms each), playable.
// Visible geometry only from the already-imported free CGTrader "Abandoned Hospital" F07 pack (Models/HospitalF07, dollhouse cutaway
// meshes already made for SN_Test_Hospital) plus the shared Lever / MagicMirror_Portal props and the PolyHaven iron gate.
// Only collision boxes, triggers and lights are invisible. Never writes Chapter 1, 2 or 3 scenes.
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

public static class SNCh4InstituteActsBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string H = Root + "/Models/HospitalF07/";
    const string CutDir = H + "Cutaway";
    const string O = Root + "/Models/OtherMaps/";
    const string OutDir = "/workspace/spiral-nightmares/_hosp/ch4";
    public static int Act = 1;
    const float X0 = 0f, XMax = 120f;
    // Hospital set: camera on +Z looking toward -Z. Corridor z in [-3.3, 0.2], wards behind z in [-11.5, -3.3].
    const float ZF = 0.35f, ZB = -11.6f;
    static StringBuilder log;
    static Transform roomsRoot;
    static Dictionary<int, Transform> roomRoots = new Dictionary<int, Transform>();
    static Dictionary<string, Material> tintCache = new Dictionary<string, Material>();
    static int placed, missing;

    static string ScenePath => Root + "/Scenes/SN_Ch4_Act" + Act + "_AbandonedInstitute.unity";
    static string NextScene => Act < 4 ? "SN_Ch4_Act" + (Act + 1) + "_AbandonedInstitute" : "";
    static string[] RoomNames => Act == 1 ? new[] { "Room1_Asylum_Entrance", "Room2_Reception_Lever_and_Gate", "Room3_Records_Crate_and_Plate", "Room4_Offices_Pull", "Room5_Waiting_Hall", "Room6_Twin_Plates_Offices", "Room7_Admin_Corridor", "Room8_Gate_and_Mirror" }
        : Act == 2 ? new[] { "Room1_Hydrotherapy_Entry", "Room2_Pump_Lever_and_Gate", "Room3_Laundry_Cart_and_Plate", "Room4_Bath_Hall_Pull", "Room5_Medical_Ward", "Room6_Twin_Plates_Ward", "Room7_Treatment_Rooms", "Room8_Gate_and_Mirror" }
        : Act == 3 ? new[] { "Room1_Padded_Corridor_Entry", "Room2_Corridor_Patrol", "Room3_Curtain_Cover_Route", "Room4_Basement_Search", "Room5_The_Chase_Basement", "Room6_Refuge_Store", "Room7_Mechanisms_Under_Watch", "Room8_Gate_and_Mirror" }
        : new[] { "Room1_Mirror_Hall_Approach", "Room2_Observation_Wards", "Room3_Hypnosis_Room", "Room4_Cabinet_Lock_Room", "Room5_Hypnotists_Mirror_Hall_West", "Room6_Hypnotists_Mirror_Hall_Middle", "Room7_Hypnotists_Mirror_Hall_East", "Room8_Mirror_of_the_Institute" };

    // Per-act architecture: which pieces each segment uses, and mood tints.
    static bool UseCorridor => Act != 2;          // Act 2 (hydrotherapy) is ward halls only, open to the camera
    static bool UseWard => Act != 3;              // Act 3 (padded corridors / basement) is corridor only
    static float WardShiftZ => Act == 2 ? 3.3f : 0f;   // Act 2 wards moved forward into the corridor band
    static Color ArchTint => Act == 1 ? new Color(1.0f, 1.0f, 0.97f)
        : Act == 2 ? new Color(0.70f, 0.92f, 1.08f)
        : Act == 3 ? new Color(0.98f, 0.90f, 0.60f)
        : new Color(1.02f, 0.70f, 0.72f);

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
            SNCh4Verify.Run();
        }
        catch (System.Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
        EditorApplication.Exit(0);
    }

    public static void Build()
    {
        log = new StringBuilder();
        placed = 0; missing = 0;
        roomRoots.Clear(); tintCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        roomsRoot = new GameObject("Ch4_Act" + Act + "_Rooms").transform;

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
        Debug.Log("[SNCh4InstituteActsBuilder]\n" + log);
    }

    // ---------------- hospital asset helpers ----------------
    static GameObject LoadH(string model) => AssetDatabase.LoadAssetAtPath<GameObject>(H + "Meshes/" + model + ".fbx");

    static void ApplyMats(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                string mn = mats[i].name.Replace(" (Instance)", "");
                var o = AssetDatabase.LoadAssetAtPath<Material>(H + "Materials/" + mn + ".mat");
                if (o) mats[i] = o;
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
            if (n.StartsWith("UCX_") || n.Contains("_LOD1") || n.Contains("_LOD2") || n.Contains("_LOD3") || n.Contains("collision"))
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
        string dir = H + "Ch4Tint";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(H.TrimEnd('/'), "Ch4Tint");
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

    // Hospital prop: bounds centre at (x,z), bottom at bottomY. euler replaces yaw when given (e.g. toppled).
    static GameObject P(string model, string name, float x, float z, float yaw = 0f, float bottomY = 0f, float scale = 1f, bool collide = false, Transform parent = null, Vector3? euler = null, Color? tint = null)
    {
        var go = InstPath(H + "Meshes/" + model + ".fbx", name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        var src = LoadH(model);
        ApplyMats(go);
        go.transform.localRotation = (euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.Euler(0, yaw, 0)) * src.transform.localRotation;
        Snap(go, x, z, bottomY);
        Color k = tint ?? ArchTint;
        if (!Same(k, Color.white)) ApplyTint(go, k);
        if (collide) Collide(go);
        return go;
    }
    // Non-hospital model (props, gate) by asset path.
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
    static void FitBoxWorld(GameObject g, BoxCollider bc)
    {
        var b = WB(g);
        bc.center = g.transform.InverseTransformPoint(b.center);
        var ls = g.transform.lossyScale;
        bc.size = new Vector3(b.size.x / Mathf.Abs(ls.x), b.size.y / Mathf.Abs(ls.y), b.size.z / Mathf.Abs(ls.z));
    }

    // ---------------- architecture ----------------
    // Places a dollhouse-cut F07 architecture piece whose segment origin is at (ox, 0, oz).
    static GameObject PlaceArch(string model, string name, Transform parent, Vector3 origin, float yaw, Color tint, bool shadows = true)
    {
        var src = LoadH(model);
        if (!src) { log.AppendLine("MISSING " + model); missing++; return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        ApplyMats(go);
        HideHelpers(go);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.gameObject.activeInHierarchy || !mf.sharedMesh) continue;
            var cut = AssetDatabase.LoadAssetAtPath<Mesh>(CutDir + "/" + model + "_cut_v2.asset");
            if (cut) mf.sharedMesh = cut;
        }
        var baseRot = src.transform.localRotation;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * baseRot;
        go.transform.localPosition = origin;
        if (!Same(tint, Color.white)) ApplyTint(go, tint);
        if (!shadows) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        placed++;
        return go;
    }

    static Mesh FloorMesh(string model) => AssetDatabase.LoadAssetAtPath<Mesh>(CutDir + "/" + model + "_flooronly_v2.asset");

    // Real textured hospital floor tiles (floor-only copies of the F07 architecture) for gaps and backdrop ground.
    static GameObject FloorTile(Transform parent, Mesh mesh, string name, float cx, float cz, float yaw, float topY, Color tint)
    {
        if (!mesh) return null;
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = g.AddComponent<MeshRenderer>();
        var src = AssetDatabase.LoadAssetAtPath<Material>(H + "Materials/MI_F07_Arch_Floor_Vinyl_A.mat");
        mr.sharedMaterial = Same(tint, Color.white) ? src : Tint(src, tint);
        mr.shadowCastingMode = ShadowCastingMode.Off;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = mr.bounds;
        g.transform.position += new Vector3(cx - b.center.x, topY - b.max.y, cz - b.center.z);
        return g;
    }

    static void BuildArchitecture()
    {
        var terrain = new GameObject("Terrain_Architecture").transform;
        var wardFloor = FloorMesh("SM_F07_Arch_ward");
        for (int s = 0; s < 8; s++)
        {
            float ox = 15f * (s + 1);
            var seg = new GameObject("Segment_" + s).transform;
            seg.SetParent(ParentFor(ox - 7.5f), false);
            if (UseCorridor) PlaceArch("SM_F07_Arch_corridor", "Arch_Corridor_" + s, seg, new Vector3(ox, 0, 0), 0f, ArchTint);
            if (UseWard) PlaceArch("SM_F07_Arch_ward", "Arch_Ward_" + s, seg, new Vector3(ox, 0, WardShiftZ), 0f, ArchTint);
            // gaps between ward wings: floor at ward level (only where wards leave gaps)
            if (UseWard && wardFloor)
                FloorTile(seg, wardFloor, "Gap_Floor_" + s, ox, -7.4f + WardShiftZ, 0f, -0.004f, ArchTint * (Act == 2 ? 0.62f : 0.85f));
            DressSegment(seg, s, ox);
        }
        if (UseWard && wardFloor) {
            FloorTile(terrain, wardFloor, "Gap_Floor_End", XMax, -7.4f + WardShiftZ, 0f, -0.004f, ArchTint * (Act == 2 ? 0.62f : 0.85f));
            FloorTile(terrain, wardFloor, "Gap_Floor_West", X0, -7.4f + WardShiftZ, 0f, -0.004f, ArchTint * (Act == 2 ? 0.62f : 0.85f));
        }

        // invisible collision: floor + boundaries
        var bnd = new GameObject("InvisibleBoundaries").transform; bnd.SetParent(terrain, false);
        float zFront = ZF, zBack = Act == 3 ? -3.45f : (Act == 2 ? ZB + WardShiftZ : ZB);
        float zc = (zFront + zBack) / 2f, zd = zFront - zBack;
        Box("SafetyFloor", new Vector3(60f, -0.3f, zc), new Vector3(124f, 0.5f, zd + 1f), false, bnd);
        Box("Bound_Front", new Vector3(60f, 3f, zFront + 0.2f), new Vector3(126f, 8f, 0.4f), false, bnd);
        Box("Bound_Back", new Vector3(60f, 3f, zBack - 0.2f), new Vector3(126f, 8f, 0.4f), false, bnd);
        Box("Bound_West", new Vector3(X0 - 0.3f, 3f, zc), new Vector3(0.5f, 8f, zd + 2f), false, bnd);
        Box("Bound_East", new Vector3(XMax + 0.3f, 3f, zc), new Vector3(0.5f, 8f, zd + 2f), false, bnd);
        // end doors
        if (UseCorridor)
        {
            P("SM_F07_Door_Leaf_Hospital_Vision_0m86", "Door_End_West", X0 + 0.1f, -1.6f, 90f);
            P("SM_F07_Door_Leaf_Hospital_Vision_0m86_R", "Door_End_East", XMax - 0.1f, -1.6f, 90f);
        }
    }

    // Built-in dressing of the architecture per segment (rails, wall fittings), varied by act and segment.
    static void DressSegment(Transform seg, int s, float ox)
    {
        float wx(float lx) => ox + lx; // segment-local x in [-15, 0]
        if (UseCorridor)
        {
            for (int i = 0; i < 7; i++)
            {
                float x = wx(-14f + i * 2f + 1f);
                bool torn = ((s + i + Act) % 5 == 0) || (Act == 3 && (i + s) % 3 == 0);
                P(torn ? "SM_F07_Rail_Bumper_Corridor_Wall_2m_Torn" : "SM_F07_Rail_Bumper_Corridor_Wall_2m", (torn ? "Rail_Torn_" : "Rail_") + s + "_" + i, x, -3.17f, 0f, 0f, 1f, false, seg);
            }
            if (Act == 1)
            {
                if (s % 2 == 0) P("SM_F07_Sign_Wall_Ward_4", "Sign_Ward_" + s, wx(-13.6f), -3.18f, 0f, 1.9f, 1f, false, seg);
                else P("SM_F07_Sign_Wall_Store", "Sign_Store_" + s, wx(-13.6f), -3.18f, 0f, 1.9f, 1f, false, seg);
                P("SM_F07_Clock_Wall_Ward_Stopped", "Clock_" + s, wx(-7.5f), -3.18f, 0f, 2.1f, 1f, false, seg);
            }
            else if (Act == 3)
            {
                P("SM_F07_Decal_Damp_Streak" + (s % 2 == 0 ? "" : "_B"), "Damp_" + s, wx(-6f - (s % 3)), -3.19f, 0f, 0.5f, 1f, false, seg);
                P("SM_F07_Placard_No_Entry", "NoEntry_" + s, wx(-2.2f), -3.18f, 0f, 1.7f, 1f, false, seg);
                P("SM_F07_Trunking_Bedhead_Gas_2m_Ripped", "Trunking_" + s, wx(-10.5f), -3.18f, 0f, 1.1f, 1f, false, seg);
            }
            else
            {
                P("SM_F07_Sign_Hanging_Direction_Corridor_Dangling", "HangingSign_" + s, wx(-7.5f), -2.6f, 0f, 2.2f, 1f, false, seg);
                P("SM_F07_Placard_Clean_Your_Hands", "Placard_" + s, wx(-3.5f), -3.18f, 0f, 1.4f, 1f, false, seg);
            }
        }
        if (UseWard)
        {
            float wz = -11.26f + WardShiftZ;
            P("SM_F07_Radiator_Cast_Iron_1m2", "Radiator_" + s, wx(-7.5f + (s % 2) * 2f), wz + 0.2f, 0f, 0.05f, 1f, false, seg);
            if (Act == 2) P("SM_F07_Venetian_Blind_150_Broken", "Blind_" + s, wx(-4.6f), wz, 0f, 1.2f, 1f, false, seg);
            if (Act == 4 && s % 2 == 1) P("SM_F07_Decal_Mould_Patch", "Mould_" + s, wx(-10f), wz, 0f, 0.8f, 1f, false, seg);
        }
    }

    static void BuildSurroundings()
    {
        var root = new GameObject("Surroundings_Backdrop").transform;
        var wardFloor = FloorMesh("SM_F07_Arch_ward");
        Color ground = ArchTint * (Act == 3 ? 0.42f : Act == 4 ? 0.40f : 0.5f);
        int gi = 0;
        for (float x = -45f; x <= 165f; x += 8.0f)
            for (float z = -70f; z <= 45f; z += 7.5f)
            {
                bool insideSet = x > -1f && x < XMax + 1f && z > ZB + 0.2f && z < ZF;
                if (insideSet) continue;
                if (wardFloor) FloorTile(root, wardFloor, "Backdrop_Ground_" + (gi++), x, z, 90f * (gi % 4), -0.03f, ground);
            }
        // further institute wings behind the back wall
        int bi = 0;
        float backZ = Act == 3 ? -8.6f + 8.0f : 0f; // act 3 has no wards: bring backdrop wings closer behind the corridor wall
        for (int row = 0; row < 3; row++)
        {
            float dz = -8.6f - row * 8.6f + (Act == 2 ? WardShiftZ : 0f) + (Act == 3 ? 8.2f : 0f);
            float dark = (row == 0 ? 0.62f : (row == 1 ? 0.48f : 0.36f)) * (Act == 3 ? 0.8f : 1f);
            float shift = (row % 2 == 0) ? 7.5f : 0f;
            if (Act == 2) shift += 3.0f;
            for (float x = -30f + shift; x <= XMax + 30f; x += 15f)
                PlaceArch("SM_F07_Arch_ward", $"Backdrop_Ward_{row}_{bi++}", root, new Vector3(x, -0.02f, dz), 0f, ArchTint * dark, false);
        }
        for (int e = 0; e < 2; e++)
        {
            float x = e == 0 ? -15f : XMax + 15f;
            for (int j = 0; j < 2; j++)
                PlaceArch("SM_F07_Arch_ward", $"Backdrop_EndWard_{e}_{j}", root, new Vector3(x + (e == 0 ? -15f * j : 15f * j), -0.02f, Act == 2 ? WardShiftZ : 0f), 0f, ArchTint * (0.55f - 0.1f * j), false);
        }
        // camera side (+Z): corridor shells further out, fading into the fog
        for (float x = -30f; x <= XMax + 30f; x += 15f)
        {
            PlaceArch("SM_F07_Arch_corridor", $"Backdrop_FrontCorridor_A_{x}", root, new Vector3(x, -0.02f, 17f), 0f, ArchTint * 0.42f, false);
            if (Act != 2) PlaceArch("SM_F07_Arch_corridor", $"Backdrop_FrontCorridor_B_{x}", root, new Vector3(x + 7f, -0.02f, 30f), 180f, ArchTint * 0.32f, false);
            else PlaceArch("SM_F07_Arch_ward", $"Backdrop_FrontWard_B_{x}", root, new Vector3(x + 7f, -0.02f, 32f), 180f, ArchTint * 0.32f, false);
        }
    }

    // ---------------- mechanisms ----------------
    static GameObject PushCrate(string name, float x, float z, float scale = 1f)
    {
        GameObject crate;
        if (Act == 2) crate = P("SM_F07_Cart_Linen_Hamper", name, x, z, 8f, 0f, 1.05f * scale);
        else if (Act == 4) crate = P("SM_F07_Cart_Crash_Drawers_Red_Stripped", name, x, z, 8f, 0f, 1.25f * scale);
        else if (Act == 3) crate = P("SM_F07_Box_Medical_Supply_Stack_Open", name, x, z, 8f, 0f, 1.3f * scale);
        else crate = P("SM_F07_Box_Medical_Supply_Stack_Open", name, x, z, 8f, 0f, 1.25f * scale);
        if (!crate) return null;
        var rb = crate.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var bc = crate.AddComponent<BoxCollider>(); FitBoxWorld(crate, bc);
        crate.AddComponent<SNPushable>();
        return crate;
    }
    static GameObject PullCabinet(string name, float x, float z, float yaw, Vector3 axis)
    {
        GameObject cab;
        if (Act == 2) cab = P("SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", name, x, z, yaw);
        else if (Act == 4) cab = P("SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", name, x, z, yaw);
        else cab = P("SM_F07_Cart_Medication_Locking_Blue_Pried", name, x, z, yaw, 0f, 1.2f);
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
        var cap = P("SM_F07_Table_Overbed", name + "_Cap", x, z, 0f, 0f, 1f, false, root.transform);
        if (cap) { var ls = cap.transform.localScale; cap.transform.localScale = new Vector3(ls.x, ls.y * 0.25f, ls.z); SnapTop(cap, x, z, 0.1f); }
        var pl = root.AddComponent<SNPressurePlate>();
        pl.cap = cap ? cap.transform : root.transform;
        var bc = root.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(2.2f, 0.8f, 2.2f);
        return pl;
    }
    // Divider across the corridor/ward depth at x with an opening in the middle closed by an iron gate.
    static Transform Divider(float x, string gateName)
    {
        var p = ParentFor(x + 1f);
        float zBack = Act == 3 ? -3.45f : (Act == 2 ? ZB + WardShiftZ : ZB);
        float zMid = (-1.6f + zBack) / 2f;
        // side blockers: hospital beds / cabinets standing across the depth on both sides of the gate
        float[] zs = Act == 3 ? new float[] { -2.9f } : new float[] { zBack + 1.6f, -0.2f };
        int k = 0;
        foreach (float z in zs)
        {
            if (Act == 3) { k++; continue; } // corridor only: gate spans most of the corridor, sides blocked invisibly below
            if (k == 0) P("SM_F07_Bed_Hospital_Ward_Bare", $"Divider_{x:F0}_{k}", x, z, 90f, 0f, 1.15f, true, p);
            else P("SM_F07_Counter_Nurse_Station_L_3m2_Ransacked", $"Divider_{x:F0}_{k}", x, z, 90f, 0f, 1.0f, true, p);
            k++;
        }
        var pc = PR(O + "PolyHaven/large_iron_gate_1k.fbx", gateName, x, zMid, 90f, p, 1.3f);
        Snap(pc, x, zMid, -0.05f);
        Collide(pc);
        // invisible blockers filling the depth beside and above the gate so nothing slips past
        float gHalf = 1.6f;
        Box(gateName + "_SideBlock_Back", new Vector3(x, 2.5f, (zBack + zMid - gHalf) / 2f), new Vector3(0.4f, 5f, Mathf.Max(0.1f, (zMid - gHalf) - zBack)), false, p);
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
        float mz = Act == 3 ? -2.9f : (Act == 2 ? -7.6f : -9.8f);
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

    // ======================= ACT 1 : Arrival - Asylum Entrance & Offices (pale clinical green-grey) =======================
    static void Act1()
    {
        P("SM_F07_Seating_Beam_Hospital_Teal_5_Vandalised", "Seating_A1R1", 6f, -2.75f, 0f);
        P("SM_F07_Counter_Nurse_Station_L_3m2_Ransacked", "NurseStation_A1R1", 10.5f, -6.5f, 180f, 0f, 1f, true);
        P("SM_F07_Chair_Task_Mesh_Navy", "TaskChair_A1R1", 9f, -8.2f, 30f);
        P("SM_F07_Wall_Phone_Handset_Off", "WallPhone_A1R1", 3f, -3.18f, 0f, 1.5f);
        P("SM_F07_Papers_Scattered_Floor", "Papers_A1R1", 4.5f, -1.2f, 20f, 0.004f);
        P("SM_F07_Bin_Pedal_Clinical", "Bin_A1R1", 13.8f, -2.8f);
        Lever("Lever_Gate_A1R2", 25.5f, -5.5f);
        P("SM_F07_Chair_Stacking_Grey_Steel", "Chair_A1R2", 19f, -9.5f, 180f);
        P("SM_F07_Chair_Stacking_Grey_Steel_Toppled", "ChairToppled_A1R2", 21f, -8.8f, 120f);
        P("SM_F07_Wheelchair_Steel_Navy_Sling_Broken", "Wheelchair_A1R2", 28f, -2.4f, 200f, 0f, 1f, true);
        var g2 = Divider(30f, "Gate_A1R2");
        GateLink(g2, new[] { FindLever("Lever_Gate_A1R2") }, null);
        PushCrate("Box_Pushable_A1R3", 35f, -2.0f);
        var p3 = Plate("Plate_A1R3", 41f, -6.6f);
        var g3 = Divider(45f, "Gate_A1R3");
        GateLink(g3, null, new[] { p3 });
        P("SM_F07_Box_Medical_Supply_Tipped_Spilled", "SpilledBox_A1R3", 37f, -9.8f, 160f);
        P("SM_F07_Patient_Chart_Clipboard", "Clipboard_A1R3", 43f, -1.0f, 0f, 0.004f);
        PullCabinet("Cart_Pullable_A1R4", 52f, -8.6f, 90f, Vector3.forward);
        Lever("Lever_Gate_A1R4", 53f, -10.4f);
        var g4 = Divider(60f, "Gate_A1R4");
        GateLink(g4, new[] { FindLever("Lever_Gate_A1R4") }, null);
        P("SM_F07_Trolley_Instrument_Stainless_Empty", "Trolley_A1R4", 57.5f, -9.6f, 180f, 0f, 1f, true);
        P("SM_F07_Trolley_Stretcher_Toppled", "Stretcher_A1R4", 48f, -1.4f, 70f);
        P("SM_F07_Bed_Hospital_Ward_Bare", "Bed_A1R5", 66f, -9.0f, 0f, 0f, 1f, true);
        P("SM_F07_Locker_Bedside_Ward", "Locker_A1R5", 68.2f, -10.6f, 0f, 0f, 1f, true);
        P("SM_F07_Bed_Hospital_Ward_Bare", "Bed_A1R5b", 72f, -9.0f, 0f, 0f, 1f, true);
        P("SM_F07_Seating_Beam_Hospital_Teal_5_Vandalised", "Seating_A1R5", 70f, -2.75f, 0f);
        PushCrate("Box_Pushable_A1R5", 66f, -1.6f);
        var p6a = Plate("Plate_A1R6a", 79f, -2.2f);
        var p6b = Plate("Plate_A1R6b", 79f, -8.6f);
        PushCrate("Box_Pushable_A1R6", 76.5f, -9.8f);
        var g6 = Divider(83f, "Gate_A1R6");
        GateLink(g6, null, new[] { p6a, p6b });
        P("SM_F07_Screen_Curtain_Ward_Mobile_Torn", "Screen_A1R6", 81f, -6f, 90f);
        P("SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Half", "Curtain_A1R7", 88f, -9.5f, 0f);
        P("SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Torn", "Curtain_A1R7b", 94f, -9.5f, 0f);
        P("SM_F07_Debris_Plaster_Paint_Wall_Foot", "Plaster_A1R7", 91f, -3.0f, 0f);
        P("SM_F07_Glass_Shards_Floor", "Glass_A1R7", 96f, -2.4f);
        Lever("Lever_Portcullis", 108.6f, -3.0f);
        var g8 = Divider(111f, "Gate_A1R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        PushCrate("Box_Pushable_A1R8", 105.5f, -1.6f);
        Mirror(117f, NextScene);
        P("SM_F07_Stand_IV_Four_Hook_Empty", "IVStand_A1R8", 114.5f, -10.4f);
    }

    // ======================= ACT 2 : Mechanisms - Hydrotherapy & Medical Wards (cold fluorescent cyan-slate) =======================
    static void Act2()
    {
        // wards shifted +3.3 in z: ward floor z in [-8.2, 0.1], back wall inner face z ~ -8.0
        P("SM_F07_Bed_ICU_Electric_Stripped", "ICUBed_A2R1", 6f, -5.6f, 0f, 0f, 1f, true);
        P("SM_F07_Pendant_Ceiling_ICU_Boom_Stripped", "Boom_A2R1", 6f, -7.4f, 0f, 2.0f);
        P("SM_F07_Monitor_Patient_Stand_Dead", "Monitor_A2R1", 8.4f, -6.6f, 200f);
        P("SM_F07_Ventilator_ICU_Stand_Dead", "Ventilator_A2R1", 11.5f, -6.8f, 180f, 0f, 1f, true);
        Lever("Lever_Gate_A2R2", 25.5f, -2.0f);
        P("SM_F07_Trolley_Instrument_Stainless_Empty", "Trolley_A2R2", 19f, -6.6f, 180f, 0f, 1f, true);
        P("SM_F07_Stand_IV_Four_Hook_Empty", "IV_A2R2", 28f, -7.2f);
        var g2 = Divider(30f, "Gate_A2R2");
        GateLink(g2, new[] { FindLever("Lever_Gate_A2R2") }, null);
        PushCrate("Hamper_Pushable_A2R3", 35f, -1.6f);
        var p3 = Plate("Plate_A2R3", 41f, -5.4f);
        var g3 = Divider(45f, "Gate_A2R3");
        GateLink(g3, null, new[] { p3 });
        P("SM_F07_Cart_Linen_Hamper", "Hamper_A2R3", 38f, -6.8f, 0f, 0f, 1f, true);
        PullCabinet("Cabinet_Pullable_A2R4", 52f, -6.6f, 0f, Vector3.forward);
        Lever("Lever_Gate_A2R4", 53f, -7.6f);
        var g4 = Divider(60f, "Gate_A2R4");
        GateLink(g4, new[] { FindLever("Lever_Gate_A2R4") }, null);
        P("SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", "Cabinet_A2R4", 57f, -7.2f, 180f, 0f, 1f, true);
        P("SM_F07_Bed_Hospital_Ward_Bare", "Bed_A2R5", 66f, -5.8f, 0f, 0f, 1f, true);
        P("SM_F07_Bed_Hospital_Ward_Bare", "Bed_A2R5b", 71f, -5.8f, 0f, 0f, 1f, true);
        P("SM_F07_Trunking_Bedhead_Gas_2m", "Trunking_A2R5", 68.5f, -7.95f, 0f, 1.1f);
        P("SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Torn", "Curtain_A2R5", 68.5f, -4.2f, 90f);
        PushCrate("Hamper_Pushable_A2R5", 66.5f, -1.2f);
        var p6a = Plate("Plate_A2R6a", 79f, -1.8f);
        var p6b = Plate("Plate_A2R6b", 79f, -6.4f);
        PushCrate("Hamper_Pushable_A2R6", 76.5f, -7.2f);
        var g6 = Divider(83f, "Gate_A2R6");
        GateLink(g6, null, new[] { p6a, p6b });
        P("SM_F07_Screen_Curtain_Ward_Mobile_Torn", "Screen_A2R6", 81.5f, -4.5f, 90f);
        P("SM_F07_Bed_ICU_Electric_Stripped", "ICUBed_A2R7", 88f, -5.8f, 0f, 0f, 1f, true);
        P("SM_F07_Monitor_Patient_Stand_Dead", "Monitor_A2R7", 90.5f, -6.8f, 180f);
        P("SM_F07_Wheelchair_Steel_Navy_Sling_Broken", "Wheelchair_A2R7", 95f, -6.6f, 30f, 0f, 1f, true);
        Lever("Lever_Portcullis", 108.6f, -2.0f);
        var g8 = Divider(111f, "Gate_A2R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
        P("SM_F07_Stand_IV_Four_Hook_Empty", "IV_A2R8", 114.5f, -7.4f);
    }

    // ======================= ACT 3 : Gauntlet - Padded Corridors & Basement Wards (sickly olive-ochre dim) =======================
    static void Act3()
    {
        P("SM_F07_Debris_Ceiling_Tiles_A", "CeilingDebris_A3R1", 7f, -1.6f, 15f, 0.004f);
        P("SM_F07_Light_Troffer_2x4_Diffuser_Open", "FallenTroffer_A3R1", 11f, -1.2f, 25f);
        for (int c = 0; c < 4; c++)
        {
            P("SM_F07_Screen_Curtain_Ward_Mobile_Torn", $"Cover_Screen_A3R2_{c}", 17f + c * 3.4f, -2.8f, 0f, 0f, 1f, true);
            P("SM_F07_Cart_Linen_Hamper", $"Cover_Hamper_A3R2_{c}", 18.5f + c * 3.4f, -0.7f, 20f * c, 0f, 1f, true);
        }
        var d2 = Doll("GiantDoll_Patrol_A3R2", 22f, -1.8f, 4.0f, 0f, SNGiantDoll.Mood.Patrol);
        d2.waypoints = Waypoints("DollPath_A3R2", new Vector3(18f, 0, -1.8f), new Vector3(28f, 0, -1.8f));
        var r2 = d2.gameObject.AddComponent<SNDollCatchReturn>(); r2.doll = d2;
        var s2 = new GameObject("SafeSpot_A3R2").transform; s2.position = new Vector3(15.5f, 0.15f, -1.5f); r2.safeSpot = s2;
        d2.viewDistance = 10f;
        P("SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Half", "Curtain_A3R3a", 35f, -2.9f, 0f);
        P("SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Torn", "Curtain_A3R3b", 40f, -2.9f, 0f);
        P("SM_F07_Trolley_Stretcher_Toppled", "Stretcher_A3R3", 38f, -0.9f, 10f);
        var d4 = Doll("GiantDoll_Search_A3R4", 52f, -1.8f, 4.2f, 270f, SNGiantDoll.Mood.Patrol);
        d4.waypoints = Waypoints("DollPath_A3R4", new Vector3(48f, 0, -1.8f), new Vector3(57f, 0, -1.6f));
        var r4 = d4.gameObject.AddComponent<SNDollCatchReturn>(); r4.doll = d4;
        var s4 = new GameObject("SafeSpot_A3R4").transform; s4.position = new Vector3(45.5f, 0.15f, -1.5f); r4.safeSpot = s4;
        P("SM_F07_Bed_Hospital_Ward_Bare", "Bed_A3R4", 57f, -2.4f, 0f, 0f, 1f, true);
        P("SM_F07_Debris_Ceiling_Tiles_B", "CeilingDebris_A3R4", 50f, -1.0f, 40f, 0.004f);
        var d5 = Doll("GiantDoll_Chase_A3R5", 63f, -1.8f, 4.2f, 0f, SNGiantDoll.Mood.Dormant);
        d5.waypoints = Waypoints("DollPath_A3R5", new Vector3(64f, 0, -1.8f), new Vector3(74f, 0, -1.8f));
        var wake = Box("DollWake_Trigger_A3R5", new Vector3(62.5f, 2f, -1.6f), new Vector3(1f, 5f, 5f), true);
        var w = wake.AddComponent<SNDollWake>(); w.doll = d5;
        P("SM_F07_Wheelchair_Steel_Navy_Sling_Broken", "Wheelchair_A3R5", 68f, -0.8f, 0f);
        P("SM_F07_Door_Leaf_Hospital_Vision_0m92_S", "DoorFallen_A3R5", 72f, -1.2f, 0f, 0f, 1f, false, null, new Vector3(90f, 30f, 0f));
        P("SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", "RefugeCabinet_A3R6", 80f, -2.6f, 180f, 0f, 1f, true);
        P("SM_F07_Box_Medical_Supply_Tipped_Spilled", "SpilledBox_A3R6", 83f, -1.0f, 0f);
        PointLight("RefugeLight_A3R6", new Vector3(82f, 3.0f, -1.6f), new Color(0.95f, 0.85f, 0.5f), 7f, 2.5f);
        PushCrate("Box_Pushable_A3R7", 93f, -1.0f);
        PullCabinet("Cart_Pullable_A3R7", 98f, -2.5f, 90f, Vector3.forward);
        Lever("Lever_Portcullis", 108.6f, -2.6f);
        var g8 = Divider(111f, "Gate_A3R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
        P("SM_F07_Stand_IV_Four_Hook_Empty", "IV_A3R8", 114.5f, -2.9f);
    }

    // ======================= ACT 4 : Boss & Mirror - The Hypnotist's Mirror Hall (deep surgical crimson-teal) =======================
    static void Act4()
    {
        P("SM_F07_Counter_Nurse_Station_L_3m2_Ransacked", "NurseStation_A4R1", 6f, -7.0f, 180f, 0f, 1f, true);
        P("SM_F07_Seating_Beam_Hospital_Teal_5_Vandalised", "Seating_A4R1", 10f, -2.75f, 0f);
        P("SM_F07_Bed_Hospital_Ward_Bare", "Bed_A4R2", 19f, -9.2f, 0f, 0f, 1f, true);
        P("SM_F07_Screen_Curtain_Ward_Mobile_Torn", "Screen_A4R2", 24f, -6.0f, 90f, 0f, 1f, true);
        P("SM_F07_Bed_ICU_Electric_Stripped", "ICUBed_A4R3", 35f, -9.0f, 0f, 0f, 1f, true);
        P("SM_F07_Pendant_Ceiling_ICU_Boom_Stripped", "Boom_A4R3", 35f, -10.6f, 0f, 2.0f);
        P("SM_F07_Monitor_Patient_Stand_Dead", "Monitor_A4R3", 38f, -1.2f, 20f);
        PullCabinet("Cabinet_Pullable_A4R4", 52f, -2.4f, 0f, Vector3.right);
        P("SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", "Cabinet_A4R4", 56f, -10.2f, 180f, 0f, 1f, true);
        var root = new GameObject("Boss_Hypnotist").transform;
        var l1 = PullCabinet("CabinetLock_Pullable_1", 66f, -8.6f, 0f, Vector3.forward);
        var l2 = PullCabinet("CabinetLock_Pullable_2", 80f, -8.6f, 0f, Vector3.forward);
        var l3 = PullCabinet("CabinetLock_Pullable_3", 92f, -8.6f, 0f, Vector3.forward);
        P("SM_F07_Bed_Hospital_Ward_Bare", "Cover_Bed_1", 72f, -6.4f, 0f, 0f, 1f, true);
        P("SM_F07_Screen_Curtain_Ward_Mobile_Torn", "Cover_Screen_2", 86f, -6.4f, 0f, 0f, 1f, true);
        P("SM_F07_Cart_Linen_Hamper", "Cover_Hamper_1", 76f, -4.6f, 0f, 0f, 1f, true);
        P("SM_F07_Trolley_Instrument_Stainless_Empty", "Cover_Trolley_2", 89f, -4.6f, 0f, 0f, 1f, true);
        var block = PushCrate("CrashCart_Pushable_Boss", 70f, -1.4f, 1.1f);
        var plate = Plate("Plate_Boss", 96f, -2.2f);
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
        P("SM_F07_Stand_IV_Four_Hook_Empty", "IV_A4R8", 115f, -10.6f);
        PointLight("HallGlow_Teal_1", new Vector3(66f, 3f, -6f), new Color(0.3f, 0.9f, 0.85f), 10f, 2.8f);
        PointLight("HallGlow_Teal_2", new Vector3(92f, 3f, -6f), new Color(0.3f, 0.9f, 0.85f), 10f, 2.8f);
        PointLight("HallGlow_Crimson", new Vector3(80f, 3.5f, -2f), new Color(1f, 0.25f, 0.25f), 12f, 2.6f);
    }

    static void BuildGameplay()
    {
        var archerPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Timmy_Archer.prefab");
        var tinkPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Kaya_Tinkerer.prefab");
        float sz = Act == 3 ? -1.6f : -1.8f;
        var archer = (GameObject)PrefabUtility.InstantiatePrefab(archerPf);
        archer.transform.position = new Vector3(4.6f, 0.15f, sz);
        archer.transform.rotation = Quaternion.Euler(0, 90f, 0);
        var tink = (GameObject)PrefabUtility.InstantiatePrefab(tinkPf);
        tink.transform.position = new Vector3(3.4f, 0.15f, sz - 0.8f);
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
        rig.offset = CamOffset;   // camera on +Z, the open dollhouse side of the hospital set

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
            var g = Box($"RoomTrigger_{r}", new Vector3(cx, 2f, -5.5f), new Vector3(15f, 6f, 13f), true, rt);
            var m = g.AddComponent<SNRoomMarker>();
            m.roomIndex = r; m.roomName = RoomNames[r - 1];
        }
    }

    public static Vector3 CamOffset => new Vector3(-6f, 7.5f, 17f);

    static Color FogColor() => Act == 1 ? new Color(0.20f, 0.25f, 0.23f) : Act == 2 ? new Color(0.07f, 0.17f, 0.22f) : Act == 3 ? new Color(0.10f, 0.10f, 0.05f) : new Color(0.16f, 0.05f, 0.07f);

    static void Lighting()
    {
        var sun = new GameObject("FillLight");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(52f, 330f, 0);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fogColor = FogColor();
        Color pc;
        if (Act == 1)
        {
            // pale clinical green-grey
            l.intensity = 0.75f; l.color = new Color(0.86f, 0.94f, 0.88f);
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.ambientLight = new Color(0.40f, 0.45f, 0.42f);
            pc = new Color(0.80f, 0.95f, 0.86f);
        }
        else if (Act == 2)
        {
            // cold fluorescent cyan-slate
            l.intensity = 0.6f; l.color = new Color(0.66f, 0.86f, 1f);
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientLight = new Color(0.26f, 0.37f, 0.45f);
            pc = new Color(0.55f, 0.88f, 1f);
        }
        else if (Act == 3)
        {
            // sickly olive-ochre dim
            l.intensity = 0.35f; l.color = new Color(0.92f, 0.86f, 0.55f);
            RenderSettings.fogDensity = 0.026f;
            RenderSettings.ambientLight = new Color(0.22f, 0.21f, 0.12f);
            pc = new Color(1f, 0.84f, 0.42f);
        }
        else
        {
            // deep surgical crimson-teal
            l.intensity = 0.5f; l.color = new Color(1f, 0.55f, 0.55f);
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.ambientLight = new Color(0.36f, 0.20f, 0.22f);
            pc = new Color(1f, 0.38f, 0.36f);
        }
        var lights = new GameObject("PracticalLights").transform;
        for (int i = 0; i < 8; i++)
        {
            PointLight("Practical_Corridor_" + i, new Vector3(7f + i * 15f, 2.8f, -1.6f), pc, 10f, Act == 3 ? 2.2f : 2.6f, lights);
            if (Act != 3) PointLight("Practical_Ward_" + i, new Vector3(7.5f + i * 15f, 2.8f, -7.4f + WardShiftZ), pc, 10f, 2.2f, lights);
        }
        if (Act == 4)
            for (int i = 0; i < 4; i++)
                PointLight("Teal_" + i, new Vector3(12f + i * 30f, 3.0f, -9f), new Color(0.3f, 0.9f, 0.85f), 10f, 2.2f, lights);
    }
}
