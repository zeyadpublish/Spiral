// Spiral Nightmares - Chapter 2 "Candy Factory", Acts 1-4 (8 rooms each), playable.
// Visible geometry is instantiated only from already-imported downloaded packs (Candy, CartoonFactory, MillFloor, AIK,
// OGAIndustrial, PolyHaven, Facade, Warehouse). Only collision boxes, triggers and lights are invisible.
// Never writes any Chapter 1 scene.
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

public static class SNCh2CandyActsBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string O = Root + "/Models/OtherMaps/";
    const string OutDir = "/workspace/spiral-nightmares/_ch2";
    public static int Act = 1;
    const float X0 = 0f, XMax = 120f;
    const float ZF = -7.5f, ZB = 7.5f;          // play floor front (camera side) / back
    const float WallZ = 8.0f;                    // back wall inner face
    static StringBuilder log;
    static Transform roomsRoot;
    static Dictionary<int, Transform> roomRoots = new Dictionary<int, Transform>();
    static Dictionary<string, Material> tintCache = new Dictionary<string, Material>();
    static int placed, missing;

    static string ScenePath => Root + "/Scenes/SN_Ch2_Act" + Act + "_CandyFactory.unity";
    static string NextScene => Act < 4 ? "SN_Ch2_Act" + (Act + 1) + "_CandyFactory" : "";
    static string[] RoomNames => Act == 1 ? new[] { "Room1_Loading_Yard_Gate", "Room2_Yard_Lever_and_Gate", "Room3_Crate_and_Pressure_Plate", "Room4_Into_the_Candy_Halls", "Room5_Sugar_Storage", "Room6_Twin_Plates", "Room7_Wrapping_Hall", "Room8_Portcullis_and_Mirror" }
        : Act == 2 ? new[] { "Room1_Conveyor_Entry", "Room2_Belt_Lever_and_Gate", "Room3_Crate_on_the_Belt_Plate", "Room4_Boiler_Room_Pull", "Room5_Pipe_Junction", "Room6_Twin_Plates_Boilers", "Room7_Vat_Feed_Line", "Room8_Gate_and_Mirror" }
        : Act == 3 ? new[] { "Room1_Cellar_Entry", "Room2_Pipe_Shaft_Patrol", "Room3_Crate_Cover_Route", "Room4_Cellar_Search", "Room5_The_Chase", "Room6_Refuge_Boiler_Nook", "Room7_Mechanisms_Under_Watch", "Room8_Gate_and_Mirror" }
        : new[] { "Room1_Vat_Hall_Approach", "Room2_Syrup_Pipe_Gallery", "Room3_Broken_Vat", "Room4_Valve_Cabinet_Room", "Room5_Overseer_Vat_Hall_West", "Room6_Overseer_Vat_Hall_Middle", "Room7_Overseer_Vat_Hall_East", "Room8_Mirror_of_the_Factory" };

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

    public static void BuildAct1() { Act = 1; Build(); EditorApplication.Exit(0); }
    public static void BuildAct2() { Act = 2; Build(); EditorApplication.Exit(0); }
    public static void BuildAct3() { Act = 3; Build(); EditorApplication.Exit(0); }
    public static void BuildAct4() { Act = 4; Build(); EditorApplication.Exit(0); }
    public static void BuildAll()
    {
        for (int a = 1; a <= 4; a++) { Act = a; Build(); }
        EditorApplication.Exit(0);
    }

    public static void Build()
    {
        log = new StringBuilder();
        placed = 0; missing = 0;
        roomRoots.Clear(); tintCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        roomsRoot = new GameObject("Ch2_Act" + Act + "_Rooms").transform;

        BuildFloorsAndWalls();
        BuildSurroundings();
        if (Act == 1) Act1(); else if (Act == 2) Act2(); else if (Act == 3) Act3(); else Act4();
        BuildGameplay();
        Lighting();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        log.AppendLine($"Scene saved {ScenePath}. placed={placed} missing={missing}");
        Directory.CreateDirectory(OutDir);
        File.AppendAllText(OutDir + "/build.txt", log.ToString());
        AssetDatabase.SaveAssets();
        Debug.Log("[SNCh2CandyActsBuilder]\n" + log);
    }

    // ---------------- placement helpers ----------------
    static string ModelPath(string pack, string model)
    {
        string a = O + pack + "/" + model + ".fbx";
        if (File.Exists(a)) return a;
        string b = O + pack + "/" + model + ".obj";
        if (File.Exists(b)) return b;
        return a;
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

    // Tint: multiplies base colour (for mood / dimming backdrops). Copies go to Assets/.../Ch2Tint (small .mat files).
    static Material Tint(Material src, Color k)
    {
        if (!src) return null;
        string key = AssetDatabase.GetAssetPath(src) + "|" + src.name + "|" + ColorUtility.ToHtmlStringRGB(k);
        if (tintCache.TryGetValue(key, out var m) && m) return m;
        string dir = Root + "/Models/OtherMaps/Ch2Tint";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root + "/Models/OtherMaps", "Ch2Tint");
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
    static Color Dim(float k) => new Color(k, k, k);

    // Place a pack model: bounds centre x/z at (x,z), bounds bottom at bottomY.
    static GameObject P(string pack, string model, string name, float x, float z, float yaw = 0f, float bottomY = 0f, float scale = 1f, bool collide = false, Transform parent = null, float dark = 1f, Vector3? extraEuler = null)
    {
        var go = InstPath(ModelPath(pack, model), name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        var baseRot = go.transform.localRotation;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * (extraEuler.HasValue ? Quaternion.Euler(extraEuler.Value) : Quaternion.identity) * baseRot;
        Snap(go, x, z, bottomY);
        if (dark < 0.999f) ApplyTint(go, Dim(dark));
        if (collide) Collide(go);
        return go;
    }
    static GameObject PTop(string pack, string model, string name, float x, float z, float yaw, float topY, float scale = 1f, Transform parent = null, float dark = 1f)
    {
        var go = InstPath(ModelPath(pack, model), name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * go.transform.localRotation;
        SnapTop(go, x, z, topY);
        if (dark < 0.999f) ApplyTint(go, Dim(dark));
        return go;
    }
    static GameObject PR(string path, string name, float x, float z, float yaw, Transform parent = null, float scale = 1f)
    {
        var go = InstPath(path, name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * src.transform.rotation;
        if (scale != 1f) go.transform.localScale = src.transform.localScale * scale;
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

    // ---------------- floors, walls ----------------
    // Floor styles per act: returns (pack, model, scale, step)
    static bool YardPart(float x) => Act == 1 && x < 45f;

    static void FloorTile(string name, float x, float z, float yaw, Transform parent, float dark, bool collide)
    {
        GameObject g;
        if (YardPart(x) && Mathf.Abs(z) < 7.6f)
            g = PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", name, x, z, yaw, 0f, 1f, parent, dark);
        else if (Act == 3)
            g = PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", name, x, z, yaw, 0f, 1f, parent, dark);
        else if (Act == 2)
            g = PTop("CartoonFactory", "floor_tile", name, x, z, yaw, 0f, 1.012f, parent, dark);
        else
            g = PTop("Candy", "floor_checker", name, x, z, yaw, 0f, 1.012f, parent, dark);
        if (collide) Collide(g);
    }

    static void BuildFloorsAndWalls()
    {
        var terrain = new GameObject("Terrain_Floors_Walls").transform;
        // play floor
        var fl = new GameObject("PlayFloor").transform; fl.SetParent(terrain, false);
        int n = 0;
        if (Act == 3 || Act == 1)
        {
            // mix: slabs 3.6 for yard / cellar, candy checker elsewhere
        }
        for (float x = 1f; x < XMax; x += 2f)
            for (float z = -7f; z <= 7f; z += 2f)
            {
                if (YardPart(x) || Act == 3) continue;
                FloorTile("Floor_" + (n++), x, z, 0f, fl, 1f, true);
            }
        // slab floors (3.6 m) for yard and cellar
        for (float x = 1.8f; x < XMax; x += 3.6f)
            for (float z = -5.4f; z <= 5.41f; z += 3.6f)
            {
                if (!(YardPart(x) || Act == 3)) continue;
                FloorTile("Slab_" + (n++), x, z, 0f, fl, 1f, true);
            }
        // invisible safety floor under the play area
        Box("SafetyFloor", new Vector3(60f, -0.55f, 0f), new Vector3(130f, 1f, 18f), false, terrain);

        // back wall
        var bw = new GameObject("BackWall").transform; bw.SetParent(terrain, false);
        BuildBackWall(bw);
        // end walls
        for (float z = -5.7f; z <= 7.6f; z += 3.6f)
        {
            var a = P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "WestWall_" + z.ToString("F0"), X0 - 0.16f, z, 90f, -0.05f, 1f, true, terrain);
            var b = P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "EastWall_" + z.ToString("F0"), XMax + 0.16f, z, 90f, -0.05f, 1f, true, terrain);
        }
        var bnd = new GameObject("InvisibleBoundaries").transform; bnd.SetParent(terrain, false);
        Box("Bound_Front", new Vector3(60f, 3f, ZF - 0.3f), new Vector3(126f, 8f, 0.5f), false, bnd);
        Box("Bound_Back", new Vector3(60f, 3f, ZB + 0.3f), new Vector3(126f, 8f, 0.5f), false, bnd);
        Box("Bound_West", new Vector3(X0 - 0.3f, 3f, 0), new Vector3(0.5f, 8f, 18f), false, bnd);
        Box("Bound_East", new Vector3(XMax + 0.3f, 3f, 0), new Vector3(0.5f, 8f, 18f), false, bnd);
    }

    static void BuildBackWall(Transform bw)
    {
        int i = 0;
        if (Act == 1)
        {
            // yard: brick factory facades with loading doors; halls: mill walls with pink candy tile dado
            string[] fac = { "facade_garage_12m", "facade_windows_12m", "facade_door_12m", "facade_windows_12m" };
            for (int f = 0; f < 4; f++)
                P("Facade", fac[f], "YardFacade_" + f, 6f + f * 12f, WallZ + 0.25f, 180f, -0.05f, 1f, true, bw);
            for (float x = 49.8f; x < XMax; x += 3.6f, i++)
            {
                P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "BackWall_" + i, x, WallZ + 0.16f, 180f, -0.05f, 1f, true, bw);
            }
            for (float x = 49f; x < XMax; x += 2f)
                P("Candy", "wall_tile_pink", "BackDado_" + x.ToString("F0"), x, WallZ - 0.13f, 180f, 0f, 1f, false, bw);
            // columns along the yard facade
            for (int c = 0; c < 5; c++) P("AIK", "AIK_MOD_Column_Concrete_8m", "YardColumn_" + c, 0.2f + c * 12f, WallZ - 0.5f, 0f, -0.02f, 1f, true, bw);
            P("Warehouse", "SM_OP_Loading_Dock_Door", "DockDoor_Yard", 18f, WallZ - 0.4f, 180f, 0f, 1f, false, bw);
            P("PolyHaven", "rollershutter_door_1k", "Shutter_Yard", 40f, WallZ - 0.2f, 180f, 0f, 1.2f, false, bw);
        }
        else if (Act == 2)
        {
            for (float x = 1.8f; x < XMax; x += 3.6f, i++)
                P("MillFloor", i % 4 == 2 ? "SKC-Shop_B07-SAMPLER_001_Clean_LOD0" : "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "BackWall_" + i, x, WallZ + 0.16f, 180f, -0.05f, 1f, true, bw);
            // pipe runs high along the back wall
            for (int p = 0; p < 16; p++)
                P("PolyHaven", p % 2 == 0 ? "modular_industrial_pipes_01_pipe02" : "modular_industrial_pipes_01_pipe01", "BackPipe_" + p, 4f + p * 7.5f, WallZ - 0.35f, 0f, 3.9f, 2.2f, false, bw, 1f, new Vector3(0f, 0f, 90f));
            for (int c = 0; c < 9; c++) P("AIK", "AIK_MOD_Column_Concrete_8m", "Column_" + c, 7.2f + c * 14.4f, WallZ - 0.5f, 0f, -0.02f, 1f, true, bw);
        }
        else if (Act == 3)
        {
            for (float x = 2f; x < XMax; x += 4f, i++)
                P("AIK", "AIK_MOD_Wall_Brick_Shutter_4m", "BackBrick_" + i, x, WallZ + 0.15f, 180f, -0.05f, 1f, true, bw);
            for (int p = 0; p < 12; p++)
                P("OGAIndustrial", p % 3 == 0 ? "pipe_02" : (p % 3 == 1 ? "pipe_03" : "pipe_04"), "BackPipeRun_" + p, 5f + p * 10f, WallZ - 0.9f, 90f, 2.6f, 0.55f, false, bw);
            // catwalk along the back, high
            for (int c = 0; c < 34; c++)
                P("MillFloor", "SKC-Shop_B07-SAMPLER_010_Derelict_LOD0", "Catwalk_" + c, 1.8f + c * 3.6f, WallZ - 0.6f, 0f, 3.4f, 1f, false, bw);
        }
        else
        {
            for (float x = 1.8f; x < XMax; x += 3.6f, i++)
                P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", "BackWall_" + i, x, WallZ + 0.16f, 180f, -0.05f, 1f, true, bw);
            for (float x = 1f; x < 60f; x += 2f)
                P("Candy", "wall_tile_pink", "BackDado_" + x.ToString("F0"), x, WallZ - 0.13f, 180f, 0f, 1f, false, bw, 0.85f);
            for (int c = 0; c < 9; c++) P("AIK", "AIK_MOD_Column_Concrete_8m", "Column_" + c, 7.2f + c * 14.4f, WallZ - 0.5f, 0f, -0.02f, 1f, true, bw);
        }
    }

    static void BuildSurroundings()
    {
        var root = new GameObject("Surroundings_Backdrop").transform;
        // solid underlay of textured slabs beneath everything, so any seam between tiles never shows the background
        int ui = 0;
        for (float x = -63f; x <= 183f; x += 3.6f)
            for (float z = -63f; z <= 63f; z += 3.6f)
                PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "Underlay_" + (ui++), x, z, 0f, -0.12f, 1.02f, root, Act == 3 ? 0.7f : 0.55f);
        // ground all around: textured tiles, dimmed with distance
        int gi = 0;
        if (Act == 1 || Act == 2)
        {
            for (float x = -60f; x <= 180f; x += 2f)
                for (float z = -60f; z <= 60f; z += 2f)
                {
                    if (x > -1f && x < XMax + 1f && z > ZF - 0.5f && z < WallZ + 0.4f) continue;
                    float dist = Mathf.Max(0f, Mathf.Max(-x, x - XMax), Mathf.Max(ZF - z, z - WallZ));
                    float k = Mathf.Lerp(0.8f, 0.5f, Mathf.Clamp01(dist / 35f));
                    if (Act == 1 && x < 45f && z < ZF)
                        PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "Ground_" + gi, x, z, 0f, -0.03f, 0.56f, root, k);
                    else if (Act == 2)
                        PTop("CartoonFactory", "floor_tile", "Ground_" + gi, x, z, 0f, -0.03f, 1.012f, root, k);
                    else
                        PTop("Candy", "floor_checker", "Ground_" + gi, x, z, 0f, -0.03f, 1.012f, root, k);
                    gi++;
                }
        }
        else
        {
            for (float x = -61.2f; x <= 181f; x += 3.6f)
                for (float z = -61.2f; z <= 61f; z += 3.6f)
                {
                    if (x > -1.8f && x < XMax + 1.8f && z > ZF - 1.8f && z < WallZ + 1.8f) continue;
                    float dist = Mathf.Max(0f, Mathf.Max(-x, x - XMax), Mathf.Max(ZF - z, z - WallZ));
                    float k = Mathf.Lerp(0.85f, 0.5f, Mathf.Clamp01(dist / 35f));
                    PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "Ground_" + gi, x, z, 0f, -0.03f, 1f, root, k);
                    gi++;
                }
        }
        // behind the back wall: more factory, dimmed into fog
        int bi = 0;
        for (int row = 0; row < 2; row++)
        {
            float z = WallZ + 9f + row * 16f;
            float k = row == 0 ? 0.78f : 0.6f;
            if (Act == 1 || Act == 4)
            {
                string[] fac = { "facade_windows_12m", "facade_garage_12m", "facade_door_12m" };
                for (float x = -48f; x <= 168f; x += 12f, bi++)
                    P("Facade", fac[bi % 3], $"BackFacade_{row}_{bi}", x, z, 180f, -0.05f, row == 0 ? 1f : 1.3f, false, root, k);
            }
            else
            {
                for (float x = -48f; x <= 168f; x += 3.6f, bi++)
                {
                    if (Act == 3) P("AIK", "AIK_MOD_Wall_Brick_Shutter_4m", $"BackBrick_{row}_{bi}", x, z, 180f, -0.05f, 1.1f, false, root, k);
                    else P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", $"BackHall_{row}_{bi}", x, z, 180f, -0.05f, 1f, false, root, k);
                }
            }
        }
        if (Act == 3 || Act == 4 || Act == 2)
        {
            P("OGAIndustrial", "chimney_mat", "BackChimney_1", 20f, WallZ + 34f, 0f, -0.05f, 0.8f, false, root, 0.55f);
            P("OGAIndustrial", "chimney_mat", "BackChimney_2", 95f, WallZ + 38f, 0f, -0.05f, 0.9f, false, root, 0.5f);
            P("OGAIndustrial", "tank_sphere_mat", "BackSphere", 60f, WallZ + 30f, 0f, 0f, 1.2f, false, root, 0.6f);
            P("OGAIndustrial", "tower_2_mat", "BackTower", 135f, WallZ + 36f, 0f, -0.05f, 0.7f, false, root, 0.55f);
        }
        else
        {
            P("OGAIndustrial", "chimney_mat", "BackChimney_1", 80f, WallZ + 36f, 0f, -0.05f, 0.8f, false, root, 0.55f);
            P("Warehouse", "SM_OP_Shipping_Container", "BackContainer", -20f, WallZ + 20f, 0f, 0f, 1f, false, root, 0.7f);
        }
        // camera side (front): low scenery so the near ground is not empty, dimmed
        for (float x = -20f; x <= 140f; x += 8f)
        {
            float z = ZF - 9f - (Mathf.Abs(x) % 3f);
            if (Act == 1)
            {
                if (x < 45f) { P("Warehouse", "SM_OP_Pallet_Stack", "FrontPallet_" + x, x, z, x * 7f, -0.02f, 1.4f, false, root, 0.75f); P("AIK", "AIK_MD_Drum_200L", "FrontDrum_" + x, x + 3f, z + 1f, 0f, -0.02f, 1.5f, false, root, 0.75f); }
                else { P("Candy", "sugar_sack", "FrontSack_" + x, x, z, x * 7f, -0.02f, 2.4f, false, root, 0.8f); P("Candy", "candy_crate_stack", "FrontCrate_" + x, x + 3f, z + 1.5f, x * 3f, -0.02f, 2.4f, false, root, 0.8f); }
            }
            else if (Act == 2)
            {
                P("CartoonFactory", "crate_wood", "FrontCrate_" + x, x, z, x * 5f, -0.02f, 3f, false, root, 0.8f);
                P("AIK", "AIK_MD_Drum_200L", "FrontDrum_" + x, x + 3f, z + 1f, 0f, -0.02f, 1.6f, false, root, 0.75f);
                P("CartoonFactory", "pallet", "FrontPallet_" + x, x + 5f, z + 2f, x * 3f, -0.02f, 1.5f, false, root, 0.8f);
            }
            else if (Act == 3)
            {
                P("AIK", "AIK_MD_Drum_200L", "FrontDrum_" + x, x, z, 0f, -0.02f, 1.8f, false, root, 0.7f);
                P("OGAIndustrial", "pipe_05", "FrontPipe_" + x, x + 3.5f, z + 2f, x * 9f, -0.02f, 0.6f, false, root, 0.65f);
                P("AIK", "AIK_MD_Tarp_Heap", "FrontTarp_" + x, x + 6f, z, x * 4f, -0.02f, 1.8f, false, root, 0.7f);
            }
            else
            {
                P("Candy", "candy_jar", "FrontJar_" + x, x, z, 0f, -0.02f, 3.2f, false, root, 0.75f);
                P("AIK", "AIK_LG_IBC", "FrontIBC_" + x, x + 3.5f, z + 1.5f, x * 3f, -0.02f, 1.4f, false, root, 0.7f);
                P("Candy", "sugar_sack", "FrontSack_" + x, x + 6f, z, x * 7f, -0.02f, 2.4f, false, root, 0.75f);
            }
        }
    }

    // ---------------- mechanisms ----------------
    static GameObject PushCrate(string name, float x, float z, float scale = 3f)
    {
        GameObject crate;
        if (Act == 1 && x < 45f) crate = P("Warehouse", "SM_OP_Pallet_Stack", name, x, z, 8f, 0f, 1.1f);
        else if (Act == 3) crate = P("CartoonFactory", "crate_wood", name, x, z, 8f, 0f, scale * 1.05f);
        else if (Act == 2) crate = P("CartoonFactory", "crate_wood", name, x, z, 8f, 0f, scale);
        else crate = P("Candy", "candy_crate_stack", name, x, z, 8f, 0f, scale * 0.95f);
        if (!crate) return null;
        var rb = crate.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var bc = crate.AddComponent<BoxCollider>(); FitBoxWorld(crate, bc);
        crate.AddComponent<SNPushable>();
        return crate;
    }
    static GameObject PullCabinet(string name, float x, float z, float yaw, Vector3 axis)
    {
        GameObject cab;
        if (Act == 2 || Act == 4) cab = P("Warehouse", "SM_OP_Roll_Cage", name, x, z, yaw, 0f, 1.1f);
        else if (Act == 3) cab = P("MillFloor", "SKC-Shop_B07-SAMPLER_016_Derelict_LOD0", name, x, z, yaw, 0f, 1f);
        else cab = P("Warehouse", "SM_OP_Roll_Cage", name, x, z, yaw, 0f, 1.1f);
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
        var cap = PTop("CartoonFactory", "pallet", name + "_Cap", x, z, 0f, 0.1f, 1.7f, root.transform);
        var pl = root.AddComponent<SNPressurePlate>();
        pl.cap = cap.transform;
        var bc = root.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(2.2f, 0.8f, 2.2f);
        return pl;
    }
    // Divider across the corridor at x with an opening in the middle closed by a gate.
    static Transform Divider(float x, string gateName)
    {
        var p = ParentFor(x + 1f);
        float[] zs = { -6.0f, -3.4f, 3.4f, 6.0f };
        foreach (float z in zs)
        {
            if (Act == 3)
            {
                var dw = P("AIK", "AIK_MOD_Wall_Brick_Shutter_4m", $"Divider_{x:F0}_{z:F0}", x, z - 2.0f, 90f, -0.05f, 0.8f, true, p);
                if (dw) { var ls = dw.transform.localScale; dw.transform.localScale = new Vector3(ls.x, ls.y, ls.z * 0.75f); Snap(dw, x, z - 2.0f, -0.05f); }
            }
            else
            {
                var dw = P("MillFloor", "SKC-Shop_B07-SAMPLER_001_Derelict_LOD0", $"Divider_{x:F0}_{z:F0}", x, z, 90f, -0.05f, 1f, true, p);
                if (dw) { var ls = dw.transform.localScale; dw.transform.localScale = new Vector3(ls.x, ls.y, ls.z * 0.5f); Snap(dw, x, z, -0.05f); }
            }
        }
        // gate: iron gate (Poly Haven), scaled to fill the 3.6 m opening
        var pc = P("PolyHaven", "large_iron_gate_1k", gateName, x, 0f, 90f, -0.05f, 1.3f, false, p);
        Collide(pc);
        // invisible blocker filling the opening above/beside the gate so nothing slips around it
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
        var mirror = PR(Root + "/Models/Props/MagicMirror_Portal.fbx", "MagicMirror_Portal", x, 6.0f, 180f, p);
        Snap(mirror, x, 6.0f, 0f);
        Collide(mirror);
        PointLight("MirrorLight", WB(mirror).center + new Vector3(0, 0.5f, -1.5f), new Color(0.6f, 0.8f, 1f), 8f, 3.5f, p);
        var exit = Box("ActExit_Trigger", new Vector3(x - 0.5f, 1.5f, 4.0f), new Vector3(4f, 3f, 4f), true, p);
        var ae = exit.AddComponent<SNActExit>();
        if (!string.IsNullOrEmpty(next)) { var fl = exit.AddComponent<SNActFlow>(); fl.exit = ae; fl.nextScene = next; }
        var mt = exit.AddComponent<SNMirrorTransition>(); mt.exit = ae; mt.mirror = mirror ? mirror.transform : null;
    }
    static SNUsable FindLever(string n) => GameObject.Find(n).GetComponent<SNUsable>();

    static void Belt(string prefix, float x0, float x1, float z, float scale, string pack = "Candy")
    {
        float step = 1.0f * scale;
        int n = 0;
        for (float x = x0; x <= x1; x += step, n++)
            P(pack, pack == "Candy" ? "candy_belt_straight" : "conveyor_straight", prefix + "_" + n, x, z, 90f, 0f, scale, true);
    }

    static void Lamp(string name, float x, float z, float dropTop = 6.2f)
    {
        var l = P("AIK", "AIK_SM_Lamp_EnamelPendant_Drop1m", name, x, z, 0f, 0f, 1.6f);
        if (!l) return;
        var b = WB(l);
        l.transform.position += new Vector3(0, dropTop - b.max.y, 0);
    }

    // ======================= ACT 1 : Arrival - Loading Yard & Candy Halls =======================
    static void Act1()
    {
        // R1 loading yard gate
        P("Warehouse", "SM_OP_Shipping_Container", "Container_A1R1", 6f, 6.0f, 0f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Forklift", "Forklift_A1R1", 10.5f, 5.2f, 200f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Pallet_Stack", "Pallets_A1R1", 3.5f, -5.5f, 15f, 0f, 1.2f, true);
        P("Candy", "candy_cane_post", "Cane_A1R1", 13.5f, -5.8f, 0f, 0f, 3f);
        P("CartoonFactory", "safety_cone", "Cone_A1R1", 8f, -4.5f, 0f, 0f, 1.6f);
        // R2 lever opens gate at x=30
        Lever("Lever_Gate_A1R2", 25.5f, 4.5f);
        P("Warehouse", "SM_OP_Parcel_Stack", "Parcels_A1R2", 18f, 6.0f, 0f, 0f, 1.2f, true);
        P("Warehouse", "SM_OP_Pallet_Rack", "Rack_A1R2", 21f, 6.2f, 0f, 0f, 1f, true);
        P("AIK", "AIK_MD_Drum_200L", "Drum_A1R2", 28f, -5.8f, 0f, 0f, 1.4f, true);
        var g2 = Divider(30f, "Gate_A1R2");
        GateLink(g2, new[] { FindLever("Lever_Gate_A1R2") }, null);
        // R3 crate on plate opens gate at x=45
        PushCrate("Crate_Pushable_A1R3", 35f, -2.5f);
        var p3 = Plate("Plate_A1R3", 41f, 2.6f);
        var g3 = Divider(45f, "Gate_A1R3");
        GateLink(g3, null, new[] { p3 });
        P("Warehouse", "SM_OP_Roll_Cage", "RollCage_A1R3", 33f, 6.0f, 10f, 0f, 1f, true);
        P("Warehouse", "SM_OP_Hand_Truck", "HandTruck_A1R3", 43f, -5.8f, 30f, 0f, 1.2f, true);
        // R4 into the candy halls; pull the roll cage away from the lever alcove
        PullCabinet("RollCage_Pullable_A1R4", 52f, 4.6f, 180f, Vector3.forward);
        Lever("Lever_Gate_A1R4", 53f, 6.6f);
        var g4 = Divider(60f, "Gate_A1R4");
        GateLink(g4, new[] { FindLever("Lever_Gate_A1R4") }, null);
        P("Candy", "sugar_sack", "Sack_A1R4a", 47.5f, 6.2f, 15f, 0f, 2.2f, true);
        P("Candy", "candy_jar", "Jar_A1R4", 57.5f, -5.8f, 0f, 0f, 3.2f, true);
        P("Candy", "candy_cane_post", "Cane_A1R4", 46.5f, -6.2f, 0f, 0f, 3.2f);
        // R5 sugar storage
        P("Candy", "sugar_sack", "Sack_A1R5a", 64f, 6.0f, 10f, 0f, 2.4f, true);
        P("Candy", "sugar_sack", "Sack_A1R5b", 65.4f, 6.2f, -20f, 0f, 2.4f, true);
        P("Candy", "sugar_sack", "Sack_A1R5c", 64.7f, 6.1f, 40f, 1.5f, 2.4f);
        P("Candy", "candy_crate_stack", "Crates_A1R5", 69f, 6.2f, 5f, 0f, 2.4f, true);
        P("Candy", "gummy_bear", "GiantGummy_A1R5", 72f, -5.6f, 25f, 0f, 7f, true);
        PushCrate("Crate_Pushable_A1R5", 67f, 1.5f);
        // R6 twin plates
        var p6a = Plate("Plate_A1R6a", 79f, -3f);
        var p6b = Plate("Plate_A1R6b", 79f, 3f);
        PushCrate("Crate_Pushable_A1R6", 76.5f, -5.5f);
        var g6 = Divider(83f, "Gate_A1R6");
        GateLink(g6, null, new[] { p6a, p6b });
        P("Candy", "donut", "GiantDonut_A1R6", 81f, 6.0f, 0f, 0f, 6f, false, null, 1f, new Vector3(80f, 0f, 10f));
        // R7 wrapping hall
        Belt("Belt_A1R7", 87f, 95f, 4.6f, 2f);
        P("Candy", "wrapped_candy", "Wrapped_A1R7a", 89f, 4.6f, 20f, 1.06f, 5f);
        P("Candy", "cupcake", "Cupcake_A1R7", 92f, 4.6f, 0f, 1.06f, 4f);
        P("Candy", "lollipop", "GiantLolly_A1R7", 98f, -5.8f, 0f, 0f, 6f, false, null, 1f, new Vector3(0f, 0f, 75f));
        P("Candy", "egg_crate", "Eggs_A1R7", 86.5f, -6f, -10f, 0f, 2.6f, true);
        // R8 portcullis and mirror
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var g8 = Divider(111f, "Gate_A1R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        PushCrate("Crate_Pushable_A1R8", 105.5f, -3.8f);
        Mirror(117f, NextScene);
        P("Candy", "candy_cane_post", "Cane_A1R8a", 114f, 6.6f, 0f, 0f, 3.4f);
        P("Candy", "candy_cane_post", "Cane_A1R8b", 119.2f, 6.6f, 0f, 0f, 3.4f);
        for (int i = 0; i < 8; i++) Lamp("Lamp_A1_" + i, 7f + i * 15f, 2.5f);
    }

    // ======================= ACT 2 : Mechanisms - Conveyor & Boiler Rooms =======================
    static void Act2()
    {
        // R1 conveyor entry
        Belt("Belt_A2R1", 3f, 13f, 4.4f, 2f, "CartoonFactory");
        P("CartoonFactory", "conveyor_end_stop", "BeltEnd_A2R1", 15f, 4.4f, 90f, 0f, 2f);
        P("Candy", "wrapped_candy", "Sweet_A2R1a", 6f, 4.4f, 10f, 1.06f, 4.5f);
        P("Candy", "donut", "Sweet_A2R1b", 10f, 4.4f, 0f, 1.06f, 5f);
        P("CartoonFactory", "sign_warning", "Sign_A2R1", 2f, -5.8f, 0f, 0f, 1.6f);
        P("CartoonFactory", "pallet", "Pallet_A2R1", 12f, -5.8f, 15f, 0f, 1.5f, true);
        // R2 lever opens gate
        Lever("Lever_Gate_A2R2", 25.5f, 4.5f);
        P("OGAIndustrial", "tank_control_panel_mat", "Panel_A2R2", 19f, 6.2f, 180f, 0f, 0.8f, true);
        P("AIK", "AIK_LG_Transformer", "Transformer_A2R2", 28f, 6.4f, 180f, 0f, 1.3f, true);
        var g2 = Divider(30f, "Gate_A2R2");
        GateLink(g2, new[] { FindLever("Lever_Gate_A2R2") }, null);
        Belt("Belt_A2R2", 17f, 27f, -4.8f, 2f, "CartoonFactory");
        // R3 crate onto plate
        PushCrate("Crate_Pushable_A2R3", 35f, -2.5f);
        var p3 = Plate("Plate_A2R3", 41f, 2.6f);
        var g3 = Divider(45f, "Gate_A2R3");
        GateLink(g3, null, new[] { p3 });
        P("CartoonFactory", "gear_small", "Gear_A2R3", 33f, 6.2f, 0f, 0f, 6f, false, null, 1f, new Vector3(90f, 0f, 0f));
        P("AIK", "AIK_LG_DrillPress", "DrillPress_A2R3", 38f, 6.3f, 180f, 0f, 1.3f, true);
        // R4 boiler room pull
        PullCabinet("RollCage_Pullable_A2R4", 52f, 4.6f, 180f, Vector3.forward);
        Lever("Lever_Gate_A2R4", 53f, 6.6f);
        var g4 = Divider(60f, "Gate_A2R4");
        GateLink(g4, new[] { FindLever("Lever_Gate_A2R4") }, null);
        P("OGAIndustrial", "tank_2_mat", "Boiler_A2R4", 48f, 6.0f, 180f, 0f, 0.75f, true);
        P("OGAIndustrial", "pipe_11", "BoilerPipes_A2R4", 57f, 6.0f, 0f, 0f, 0.6f, true);
        // R5 pipe junction
        P("OGAIndustrial", "pipe_10", "PipeJunction_A2R5", 67f, 5.6f, 0f, 0f, 0.6f, true);
        P("OGAIndustrial", "tank_capsule_mat", "Capsule_A2R5", 72f, 5.8f, 0f, 0f, 0.55f, true);
        PushCrate("Crate_Pushable_A2R5", 66.5f, -3.5f);
        P("AIK", "AIK_LG_Duct_Fallen", "Duct_A2R5", 71f, -5.8f, 70f, 0f, 1.6f, true);
        // R6 twin plates with boilers
        var p6a = Plate("Plate_A2R6a", 79f, -3f);
        var p6b = Plate("Plate_A2R6b", 79f, 3f);
        PushCrate("Crate_Pushable_A2R6", 76.5f, -5.5f);
        var g6 = Divider(83f, "Gate_A2R6");
        GateLink(g6, null, new[] { p6a, p6b });
        P("OGAIndustrial", "tank_mat", "Boiler_A2R6", 80f, 6.0f, 180f, 0f, 0.6f, true);
        // R7 vat feed line
        Belt("Belt_A2R7", 86f, 98f, 4.4f, 2f);
        P("Candy", "cookie", "Sweet_A2R7", 90f, 4.4f, 0f, 1.06f, 5f);
        P("OGAIndustrial", "tank_2_mat", "FeedTank_A2R7", 99f, 6.0f, 180f, 0f, 0.7f, true);
        P("AIK", "AIK_LG_IBC", "IBC_A2R7", 87f, -6f, 10f, 0f, 1.3f, true);
        // R8
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var g8 = Divider(111f, "Gate_A2R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
        P("OGAIndustrial", "pipe_09", "Pipes_A2R8", 115f, 6.4f, 90f, 0f, 0.6f);
        for (int i = 0; i < 8; i++) Lamp("Lamp_A2_" + i, 7f + i * 15f, 2.0f);
    }

    // ======================= ACT 3 : Gauntlet - Cellars & Pipe Shafts =======================
    static void Act3()
    {
        // R1 entry
        P("OGAIndustrial", "pipe_01", "PipeShaft_A3R1", 6f, 5.8f, 0f, 0f, 0.55f, true);
        P("AIK", "AIK_MD_Drum_200L", "Drum_A3R1a", 11f, -5.8f, 0f, 0f, 1.5f, true);
        P("AIK", "AIK_MD_Drum_200L", "Drum_A3R1b", 12f, -5.4f, 30f, 0f, 1.5f, true);
        Lamp("Lamp_A3R1", 6.5f, 2.5f);
        // R2 patrol
        for (int c = 0; c < 4; c++)
        {
            P("AIK", "AIK_LG_IBC", $"Cover_IBC_A3R2_{c}", 17f + c * 3.4f, 4.8f, 0f, 0f, 1.3f, true);
            P("CartoonFactory", "crate_wood", $"Cover_Crate_A3R2_{c}", 18.5f + c * 3.4f, -5.0f, 20f * c, 0f, 3.2f, true);
        }
        var d2 = Doll("GiantDoll_Patrol_A3R2", 22f, 6f, 4.5f, 180f, SNGiantDoll.Mood.Patrol);
        d2.waypoints = Waypoints("DollPath_A3R2", new Vector3(18f, 0, 2.5f), new Vector3(28f, 0, 2.5f));
        var r2 = d2.gameObject.AddComponent<SNDollCatchReturn>(); r2.doll = d2;
        var s2 = new GameObject("SafeSpot_A3R2").transform; s2.position = new Vector3(15.5f, 0.15f, 0f); r2.safeSpot = s2;
        d2.viewDistance = 10f;
        // R3 cover route
        P("OGAIndustrial", "pipe_05", "Pipe_A3R3a", 35f, 4.5f, 90f, 0f, 0.8f, true);
        P("OGAIndustrial", "pipe_05", "Pipe_A3R3b", 40f, 4.5f, 90f, 0f, 0.8f, true);
        P("AIK", "AIK_LG_Duct_Fallen", "Duct_A3R3", 38f, -5.6f, 80f, 0f, 1.8f, true);
        // R4 search
        var d4 = Doll("GiantDoll_Search_A3R4", 52f, -2f, 5f, 90f, SNGiantDoll.Mood.Patrol);
        d4.waypoints = Waypoints("DollPath_A3R4", new Vector3(48f, 0, -1f), new Vector3(57f, 0, 2f));
        var r4 = d4.gameObject.AddComponent<SNDollCatchReturn>(); r4.doll = d4;
        var s4 = new GameObject("SafeSpot_A3R4").transform; s4.position = new Vector3(45.5f, 0.15f, -3f); r4.safeSpot = s4;
        P("OGAIndustrial", "tank_2_mat", "Tank_A3R4", 50f, 6.0f, 180f, 0f, 0.7f, true);
        P("Warehouse", "SM_OP_Pallet_Rack", "Rack_A3R4", 57f, 6.2f, 0f, 0f, 1f, true);
        P("AIK", "AIK_MD_Tarp_Heap", "Tarp_A3R4", 53f, -5.6f, 0f, 0f, 1.8f);
        // R5 chase
        var d5 = Doll("GiantDoll_Chase_A3R5", 63f, 5.5f, 5f, 180f, SNGiantDoll.Mood.Dormant);
        d5.waypoints = Waypoints("DollPath_A3R5", new Vector3(64f, 0, 0f), new Vector3(74f, 0, 0f));
        var wake = Box("DollWake_Trigger_A3R5", new Vector3(62.5f, 2f, 0f), new Vector3(1f, 5f, 16f), true);
        var w = wake.AddComponent<SNDollWake>(); w.doll = d5;
        P("OGAIndustrial", "pipe_09", "Pipe_A3R5", 68f, -5.8f, 90f, 0f, 0.7f, true);
        P("AIK", "AIK_MD_Drum_200L", "Drum_A3R5", 72f, 6.0f, 0f, 0f, 1.6f, true);
        // R6 refuge
        P("OGAIndustrial", "tank_mat", "Boiler_A3R6", 80f, 5.8f, 180f, 0f, 0.55f, true);
        P("AIK", "AIK_MD_Bench_Locker", "Bench_A3R6", 83f, -5.8f, 0f, 0f, 1.6f, true);
        PointLight("RefugeLight_A3R6", new Vector3(82f, 3.5f, 0f), new Color(0.7f, 0.85f, 1f), 8f, 2.5f);
        // R7 mechanisms under watch
        PushCrate("Crate_Pushable_A3R7", 93f, -2f);
        PullCabinet("Locker_Pullable_A3R7", 98f, 4.5f, 180f, Vector3.forward);
        P("OGAIndustrial", "control_terminal_mat", "Terminal_A3R7", 101f, 6.2f, 180f, 0f, 0.6f, true);
        // R8
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var g8 = Divider(111f, "Gate_A3R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
        P("OGAIndustrial", "pipe_11", "Pipes_A3R8", 115f, 6.2f, 0f, 0f, 0.55f);
        for (int i = 1; i < 8; i++) if (i != 5) Lamp("Lamp_A3_" + i, 7f + i * 15f, 1.5f);
    }

    // ======================= ACT 4 : Boss & Mirror - Overseer's Vat Hall =======================
    static void Act4()
    {
        // R1
        P("Candy", "candy_cane_post", "Cane_A4R1", 4f, 5.8f, 0f, 0f, 3.4f);
        P("OGAIndustrial", "pipe_04", "Pipes_A4R1", 9f, 6.0f, 90f, 0f, 0.6f, true);
        Lamp("Lamp_A4R1", 8f, 2.5f);
        // R2 syrup pipe gallery
        P("OGAIndustrial", "pipe_10", "PipeGallery_A4R2", 21f, 5.6f, 0f, 0f, 0.6f, true);
        P("Candy", "candy_jar", "SyrupJar_A4R2", 26f, -5.8f, 0f, 0f, 3.5f, true);
        // R3 broken vat
        P("OGAIndustrial", "tank_capsule_mat", "BrokenVat_A4R3", 35f, 5.8f, 0f, 0f, 0.6f, true);
        P("AIK", "AIK_SM_GlassShards", "Shards_A4R3", 38f, -5.6f, 20f, 0.02f, 3f);
        P("Candy", "gummy_bear", "GiantGummy_A4R3", 41f, 5.8f, 25f, 0f, 6f, true);
        // R4 valve cabinet
        PullCabinet("RollCage_Pullable_A4R4", 52f, -3.6f, 0f, Vector3.right);
        P("OGAIndustrial", "tank_control_panel_mat", "ValvePanel_A4R4", 50f, 6.2f, 180f, 0f, 0.8f, true);
        P("AIK", "AIK_LG_IBC", "IBC_A4R4", 56f, -5.8f, 0f, 0f, 1.3f, true);
        // boss hall
        var root = new GameObject("Boss_Overseer").transform;
        P("OGAIndustrial", "tank_2_mat", "Vat_1", 66f, 6.0f, 180f, 0f, 0.85f, true);
        P("OGAIndustrial", "tank_2_mat", "Vat_2", 80f, 6.0f, 180f, 0f, 0.85f, true);
        P("OGAIndustrial", "tank_2_mat", "Vat_3", 92f, 6.0f, 180f, 0f, 0.85f, true);
        var l1 = PullCabinet("VatLock_Pullable_1", 66f, 2.6f, 0f, Vector3.forward);
        var l2 = PullCabinet("VatLock_Pullable_2", 80f, 2.6f, 0f, Vector3.forward);
        var l3 = PullCabinet("VatLock_Pullable_3", 92f, 2.6f, 0f, Vector3.forward);
        P("AIK", "AIK_LG_IBC", "Cover_IBC_1", 72f, 1.2f, 0f, 0f, 1.5f, true);
        P("AIK", "AIK_LG_IBC", "Cover_IBC_2", 86f, 1.2f, 0f, 0f, 1.5f, true);
        P("OGAIndustrial", "pipe_05", "Cover_Pipe_1", 76f, -1.0f, 0f, 0f, 0.8f, true);
        P("AIK", "AIK_MD_Drum_200L", "Cover_Drum_2", 89f, -1.0f, 0f, 0f, 2f, true);
        var block = PushCrate("SugarCrate_Pushable_Boss", 70f, -5.8f, 3.4f);
        var plate = Plate("Plate_Boss", 96f, -3.5f);
        P("OGAIndustrial", "tank_sphere_holder_mat", "HangingVatWeight_Boss", 96f, -3.5f, 0f, 4.4f, 0.6f);
        var doll = Doll("GiantDoll_Boss_Placeholder", 84f, 0.5f, 7f, 180f, SNGiantDoll.Mood.Patrol);
        doll.waypoints = Waypoints("DollPath_Boss", new Vector3(66f, 0, -0.5f), new Vector3(80f, 0, -0.5f), new Vector3(94f, 0, -0.5f));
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
        cp.position = new Vector3(62f, 0.15f, -1f);
        bf.checkpoint = cp;
        P("OGAIndustrial", "pipe_09", "Pipes_A4R8", 115f, 6.4f, 90f, 0f, 0.6f);
        for (int i = 1; i < 8; i++) Lamp("Lamp_A4_" + i, 7f + i * 15f, 1.5f);
        PointLight("VatGlow_1", new Vector3(66f, 2.5f, 4f), new Color(1f, 0.45f, 0.55f), 9f, 2.5f);
        PointLight("VatGlow_2", new Vector3(92f, 2.5f, 4f), new Color(1f, 0.45f, 0.55f), 9f, 2.5f);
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
        cam.backgroundColor = Act == 1 ? new Color(0.40f, 0.27f, 0.35f) : Act == 2 ? new Color(0.30f, 0.20f, 0.12f) : Act == 3 ? new Color(0.06f, 0.08f, 0.11f) : new Color(0.26f, 0.10f, 0.16f);
        cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f;
        var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camGo.transform.position = archer.transform.position + new Vector3(-6f, 7.5f, -17f);
        camGo.transform.LookAt(archer.transform.position + Vector3.up * 1.2f);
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
            var g = Box($"RoomTrigger_{r}", new Vector3(cx, 2f, 0f), new Vector3(15f, 6f, ZB - ZF), true, rt);
            var m = g.AddComponent<SNRoomMarker>();
            m.roomIndex = r; m.roomName = RoomNames[r - 1];
        }
    }

    static void Lighting()
    {
        var sun = new GameObject("FillLight");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, 150f, 0);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = AmbientMode.Flat;
        if (Act == 1)
        {
            // warm pink-slate dusk
            l.intensity = 0.75f; l.color = new Color(0.95f, 0.78f, 0.84f);
            RenderSettings.fogColor = new Color(0.40f, 0.27f, 0.35f); RenderSettings.fogDensity = 0.013f;
            RenderSettings.ambientLight = new Color(0.42f, 0.33f, 0.38f);
        }
        else if (Act == 2)
        {
            // caramel amber machine hall
            l.intensity = 0.6f; l.color = new Color(1f, 0.82f, 0.6f);
            RenderSettings.fogColor = new Color(0.30f, 0.20f, 0.12f); RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientLight = new Color(0.40f, 0.32f, 0.24f);
        }
        else if (Act == 3)
        {
            // cold dark cellar blue-grey
            l.intensity = 0.5f; l.color = new Color(0.62f, 0.72f, 0.88f);
            RenderSettings.fogColor = new Color(0.07f, 0.09f, 0.13f); RenderSettings.fogDensity = 0.018f;
            RenderSettings.ambientLight = new Color(0.27f, 0.31f, 0.39f);
        }
        else
        {
            // deep cherry / magenta vat hall
            l.intensity = 0.55f; l.color = new Color(1f, 0.7f, 0.75f);
            RenderSettings.fogColor = new Color(0.26f, 0.10f, 0.16f); RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientLight = new Color(0.36f, 0.24f, 0.28f);
        }
        var lights = new GameObject("PracticalLights").transform;
        Color pc = Act == 3 ? new Color(0.75f, 0.85f, 1f) : (Act == 2 ? new Color(1f, 0.7f, 0.38f) : (Act == 4 ? new Color(1f, 0.6f, 0.62f) : new Color(1f, 0.82f, 0.72f)));
        for (int i = 0; i < 8; i++)
            PointLight("Practical_" + i, new Vector3(7f + i * 15f, 4.3f, 2f), pc, 12f, Act == 3 ? 2.6f : 3.2f, lights);
    }
}
