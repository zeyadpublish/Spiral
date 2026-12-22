// Spiral Nightmares - Chapter 3 "Floating Carnevale", Acts 1-4 (8 rooms each), playable.
// Visible geometry only from already-imported packs: Wandering Fair, OP Park, Pier, Village, KenneyCastle, MillFloor, PolyHaven,
// plus the already-imported Carnival/Circus packs re-baked locally with their own colours baked into textures (CarnivalBaked, CircusBaked).
// Only collision boxes, triggers and lights are invisible. Never writes Chapter 1 or Chapter 2 scenes.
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

public static class SNCh3CarnivalActsBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string O = Root + "/Models/OtherMaps/";
    const string OutDir = "/workspace/spiral-nightmares/_ch3";
    public static int Act = 1;
    const float X0 = 0f, XMax = 120f;
    const float ZF = -7.5f, ZB = 7.5f;
    const float WallZ = 8.0f;
    static StringBuilder log;
    static Transform roomsRoot;
    static Dictionary<int, Transform> roomRoots = new Dictionary<int, Transform>();
    static Dictionary<string, Material> tintCache = new Dictionary<string, Material>();
    static int placed, missing;

    static string ScenePath => Root + "/Scenes/SN_Ch3_Act" + Act + "_FloatingCarnevale.unity";
    static string NextScene => Act < 4 ? "SN_Ch3_Act" + (Act + 1) + "_FloatingCarnevale" : "";
    static string[] RoomNames => Act == 1 ? new[] { "Room1_Ticket_Plaza", "Room2_Plaza_Lever_and_Gate", "Room3_Crate_and_Pressure_Plate", "Room4_Midway_Stalls", "Room5_Midway_Games", "Room6_Twin_Plates_Carousel", "Room7_Lantern_Walk", "Room8_Arch_and_Mirror" }
        : Act == 2 ? new[] { "Room1_Big_Top_Entry", "Room2_Ring_Lever_and_Gate", "Room3_Crate_on_the_Ring_Plate", "Room4_Clockwork_Ride_Pull", "Room5_Performers_Ring", "Room6_Twin_Plates_Carousel", "Room7_Cage_and_Cannon_Line", "Room8_Gate_and_Mirror" }
        : Act == 3 ? new[] { "Room1_Mirror_Maze_Entry", "Room2_Maze_Patrol", "Room3_Mirror_Cover_Route", "Room4_Backstage_Search", "Room5_The_Chase_Backstage", "Room6_Refuge_Tent", "Room7_Mechanisms_Under_Watch", "Room8_Gate_and_Mirror" }
        : new[] { "Room1_Arena_Approach", "Room2_Performer_Tents", "Room3_Ring_Curtain", "Room4_Cage_Lock_Room", "Room5_Ringmasters_Arena_West", "Room6_Ringmasters_Arena_Middle", "Room7_Ringmasters_Arena_East", "Room8_Mirror_of_the_Carnevale" };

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
            FixBakedImports();
            for (int a = 1; a <= 4; a++) { Act = a; Build(); }
        }
        catch (System.Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
        EditorApplication.Exit(0);
    }

    // Make sure the locally baked Carnival/Circus copies use their baked colour textures.
    static void FixBakedImports()
    {
        AssetDatabase.Refresh();
        foreach (var pack in new[] { "CarnivalBaked", "CircusBaked" })
        {
            string dir = O + pack;
            if (!AssetDatabase.IsValidFolder(dir)) continue;
            foreach (var f in Directory.GetFiles(dir, "*.fbx"))
            {
                string fp = f.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(fp);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/textures/" + name + "_vc.png");
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fp);
                bool ok = go != null && tex != null;
                if (ok)
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        foreach (var m in r.sharedMaterials)
                            if (!m || !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") == null) ok = false;
                if (ok) continue;
                var mi = AssetImporter.GetAtPath(fp) as ModelImporter;
                if (mi == null || tex == null) { Debug.LogWarning("baked import issue " + fp); continue; }
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();
                string mdir = dir + "/Materials";
                if (!AssetDatabase.IsValidFolder(mdir)) AssetDatabase.CreateFolder(dir, "Materials");
                string mp = mdir + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
                mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", 0.2f);
                EditorUtility.SetDirty(mat);
                var remap = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                mi.AddRemap(remap, mat);
                mi.SaveAndReimport();
                Debug.Log("baked material fixed " + fp);
            }
        }
        AssetDatabase.SaveAssets();
    }

    public static void BuildAndVerify()
    {
        for (int a = 1; a <= 4; a++) { Act = a; Build(); }
        SNCh3Verify.Run();
    }

    public static void Build()
    {
        log = new StringBuilder();
        placed = 0; missing = 0;
        roomRoots.Clear(); tintCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        roomsRoot = new GameObject("Ch3_Act" + Act + "_Rooms").transform;

        BuildFloorsAndWalls();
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
        Debug.Log("[SNCh3CarnivalActsBuilder]\n" + log);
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

    static Material Tint(Material src, Color k)
    {
        if (!src) return null;
        string key = AssetDatabase.GetAssetPath(src) + "|" + src.name + "|" + ColorUtility.ToHtmlStringRGB(k);
        if (tintCache.TryGetValue(key, out var m) && m) return m;
        string dir = O + "Ch3Tint";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(O.TrimEnd('/'), "Ch3Tint");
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

    static GameObject P(string pack, string model, string name, float x, float z, float yaw = 0f, float bottomY = 0f, float scale = 1f, bool collide = false, Transform parent = null, float dark = 1f, Vector3? extraEuler = null)
    {
        var go = InstPath(ModelPath(pack, model), name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        var baseRot = go.transform.localRotation;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * (extraEuler.HasValue ? Quaternion.Euler(extraEuler.Value) : Quaternion.identity) * baseRot;
        Snap(go, x, z, bottomY);
        if (dark < 0.999f || dark > 1.001f) ApplyTint(go, new Color(dark, dark, dark));
        if (tintAll.HasValue) ApplyTint(go, tintAll.Value);
        if (collide) Collide(go);
        return go;
    }
    static Color? tintAll = null;
    static GameObject PTop(string pack, string model, string name, float x, float z, float yaw, float topY, float scale = 1f, Transform parent = null, Color? tint = null)
    {
        var go = InstPath(ModelPath(pack, model), name, parent ? parent : ParentFor(x), scale);
        if (!go) return null;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * go.transform.localRotation;
        SnapTop(go, x, z, topY);
        if (tint.HasValue) ApplyTint(go, tint.Value);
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

    // ---------------- floors, walls, floating decks ----------------
    static Color under0() => Act == 1 ? new Color(0.55f, 0.5f, 0.62f) : Act == 2 ? new Color(0.6f, 0.45f, 0.38f) : Act == 3 ? new Color(0.35f, 0.5f, 0.52f) : new Color(0.5f, 0.3f, 0.28f);
    static Color FloorTint => Act == 1 ? new Color(1.0f, 0.92f, 1.0f) : Act == 2 ? new Color(1.05f, 0.85f, 0.72f) : Act == 3 ? new Color(0.42f, 0.66f, 0.68f) : new Color(0.62f, 0.36f, 0.30f);

    static void FloorPiece(string name, float x, float z, float sx, float sz, Transform parent, Color tint, float topY, bool collide)
    {
        GameObject g;
        if (Act == 1)
        {
            g = PTop("Fair", "fair-row-wide-01", name, x, z, 0f, topY, sx, parent, tint);
            if (g) { var ls = g.transform.localScale; g.transform.localScale = new Vector3(ls.x, ls.y, ls.z * (sz / sx)); SnapTop(g, x, z, topY); }
        }
        else if (Act == 3) g = PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Clean_LOD0", name, x, z, 0f, topY, sx, parent, tint);
        else g = PTop("Village", "Floor_UnevenBrick", name, x, z, Act == 4 ? 90f : 0f, topY, sx, parent, tint);
        if (collide) Collide(g);
    }

    static void BuildFloorsAndWalls()
    {
        var terrain = new GameObject("Terrain_Floors_Walls").transform;
        var fl = new GameObject("PlayFloor").transform; fl.SetParent(terrain, false);
        // play floor: a few large textured pieces (lean scenes), overlapped slightly so no seams show
        int n = 0;
        if (Act == 1)
        {
            for (float x = 7f; x < XMax + 7f; x += 15.6f)
                for (int k = 0; k < 2; k++)
                    FloorPiece("PlayFloor_" + (n++), x, k == 0 ? -3.9f : 4.1f, 4.0f, 2.35f, fl, FloorTint, 0f, true);
        }
        else
        {
            float step = Act == 3 ? 14.4f : 16f;
            float sc = Act == 3 ? step / 3.6f : step / 2f;
            for (float x = step * 0.5f - 1f; x < XMax + step * 0.5f; x += step)
                for (float z = -7.5f + step * 0.5f - 0.2f; z < 8.2f; z += step)
                    FloorPiece("PlayFloor_" + (n++), x, z, sc * 1.01f, sc, fl, FloorTint, 0f, true);
        }
        Box("SafetyFloor", new Vector3(60f, -0.55f, 0f), new Vector3(130f, 1f, 18f), false, terrain);

        var bw = new GameObject("BackWall").transform; bw.SetParent(terrain, false);
        BuildBackWall(bw);

        // floating deck: solid textured slab band under the play floor edges, so the deck reads as a thick floating platform
        var deck = new GameObject("FloatingDeck_Underside").transform; deck.SetParent(terrain, false);
        int di = 0;
        Color deckC = under0() * 0.8f;
        for (float x = 6f; x < XMax + 8f; x += 14f, di++)
        {
            var ef = PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "DeckEdge_Front_" + di, x, ZF - 0.2f, 0f, -0.05f, 4f, deck, deckC);
            var eb = PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "DeckEdge_Back_" + di, x, WallZ + 0.4f, 0f, -0.05f, 4f, deck, deckC * 0.9f);
            foreach (var e in new[] { ef, eb }) if (e) { var ls = e.transform.localScale; e.transform.localScale = new Vector3(ls.x, ls.y * 8f, ls.z); var b = WB(e); e.transform.position += new Vector3(0, -0.05f - b.max.y, 0); }
        }
        // end walls
        for (float z = -5.5f; z <= 7.6f; z += 6.5f)
        {
            EndWall("WestWall_" + z.ToString("F0"), X0 - 0.3f, z, 90f, terrain);
            EndWall("EastWall_" + z.ToString("F0"), XMax + 0.3f, z, -90f, terrain);
        }
        var bnd = new GameObject("InvisibleBoundaries").transform; bnd.SetParent(terrain, false);
        Box("Bound_Front", new Vector3(60f, 3f, ZF - 0.3f), new Vector3(126f, 8f, 0.5f), false, bnd);
        Box("Bound_Back", new Vector3(60f, 3f, ZB + 0.3f), new Vector3(126f, 8f, 0.5f), false, bnd);
        Box("Bound_West", new Vector3(X0 - 0.3f, 3f, 0), new Vector3(0.5f, 8f, 18f), false, bnd);
        Box("Bound_East", new Vector3(XMax + 0.3f, 3f, 0), new Vector3(0.5f, 8f, 18f), false, bnd);
    }

    static void EndWall(string name, float x, float z, float yaw, Transform parent)
    {
        if (Act == 3) P("CarnivalBaked", "mirror_maze_front", name, x, z, yaw + 90f, -0.05f, 1.3f, true, parent, 0.8f);
        else if (Act == 2) P("CircusBaked", "small_tent", name, x, z, yaw, -0.05f, 1.6f, true, parent, 0.85f);
        else P("Fair", "fair-booth-stall-01", name, x, z, yaw + 90f, -0.05f, 1.2f, true, parent, 0.85f);
    }

    static void BuildBackWall(Transform bw)
    {
        int i = 0;
        if (Act == 1)
        {
            // midway: fair booths and toy stalls alternating along the back, lantern strings between
            for (float x = 2.8f; x < XMax + 2f; x += 5.6f, i++)
            {
                if (i % 3 == 2) P("Fair", "fair-toy-stall-01", "BackToyStall_" + i, x, WallZ + 1.0f, 180f, -0.05f, 1.25f, true, bw);
                else P("Fair", "fair-booth-stall-01", "BackBooth_" + i, x, WallZ + 1.1f, 180f, -0.05f, 1.0f, true, bw);
            }
            for (float x = 0f; x < XMax; x += 4.9f)
                P("Fair", "fair-lantern-string-4m-01", "BackLanterns_" + x.ToString("F0"), x + 2.4f, WallZ - 0.3f, 0f, 0f, 1f, false, bw);
        }
        else if (Act == 2)
        {
            // big top: circus tents and game booths, circus string lights above
            for (float x = 4f; x < XMax + 4f; x += 8.6f, i++)
            {
                if (i % 2 == 0) P("CircusBaked", "big_top", "BackBigTop_" + i, x, WallZ + 4.6f, 180f, -0.05f, 1.0f, true, bw, 0.9f);
                else P("CircusBaked", "game_booth", "BackGameBooth_" + i, x, WallZ + 1.0f, 180f, -0.05f, 1.6f, true, bw);
            }
            for (float x = 0f; x < XMax; x += 4.1f)
                P("CircusBaked", "string_lights", "BackStringLights_" + x.ToString("F0"), x + 2f, WallZ - 0.4f, 0f, 3.6f, 1.1f, false, bw);
        }
        else if (Act == 3)
        {
            // mirror maze: mirror maze facades, then backstage small tents
            for (float x = 3.2f; x < XMax + 3f; x += 6.5f, i++)
            {
                if (x < 75f) P("CarnivalBaked", "mirror_maze_front", "BackMirrorMaze_" + i, x, WallZ + 0.7f, 180f, -0.05f, 1.3f, true, bw, 0.9f);
                else if (i % 2 == 0) P("CircusBaked", "small_tent", "BackSmallTent_" + i, x, WallZ + 1.6f, 180f, -0.05f, 1.7f, true, bw, 0.85f);
                else P("CarnivalBaked", "fortune_teller_tent", "BackFortuneTent_" + i, x, WallZ + 1.8f, 180f, -0.05f, 1.5f, true, bw, 0.8f);
            }
        }
        else
        {
            // arena: big tops and carnival tents ringing the ringmaster's arena, iron fence between
            for (float x = 4.5f; x < XMax + 4f; x += 9f, i++)
            {
                if (i % 2 == 0) P("CarnivalBaked", "big_top_tent", "BackBigTop_" + i, x, WallZ + 3.6f, 180f, -0.05f, 1.25f, true, bw, 0.85f);
                else P("CircusBaked", "big_top", "BackCircusTop_" + i, x, WallZ + 4.6f, 180f, -0.05f, 1.0f, true, bw, 0.8f);
            }
            for (float x = 1.2f; x < XMax; x += 2.4f)
                P("CarnivalBaked", "iron_fence", "BackFence_" + x.ToString("F0"), x, WallZ - 0.1f, 0f, -0.02f, 1f, true, bw);
        }
    }

    static void BuildSurroundings()
    {
        var root = new GameObject("Surroundings_Backdrop").transform;
        // large textured ground plates around and below the floating deck (dimmed with distance), so no voids
        int ui = 0;
        Color under = Act == 1 ? new Color(0.55f, 0.55f, 0.7f) : Act == 2 ? new Color(0.6f, 0.45f, 0.38f) : Act == 3 ? new Color(0.35f, 0.5f, 0.52f) : new Color(0.5f, 0.3f, 0.28f);
        float gstep = 40f;
        for (float x = -80f; x <= 200f; x += gstep)
            for (float z = -80f; z <= 90f; z += gstep)
            {
                if (Act == 2 || Act == 4) PTop("Village", "Floor_UnevenBrick", "Underlay_" + (ui++), x, z, 0f, -4.5f, gstep / 2f * 1.02f, root, under);
                else if (Act == 3) PTop("MillFloor", "SKC-Shop_B07-SAMPLER_010_Derelict_LOD0", "Underlay_" + (ui++), x, z, 0f, -4.5f, gstep / 3.6f * 1.02f, root, under * 1.6f);
                else PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "Underlay_" + (ui++), x, z, 0f, -4.5f, gstep / 3.6f * 1.02f, root, under * 1.4f);
            }
        // floating neighbour decks / islands
        int fi = 0;
        for (float x = -40f; x <= 160f; x += 25f, fi++)
        {
            float zf = ZF - 22f - (fi % 2) * 8f;
            float dy = -1.5f - (fi % 3);
            PTop("MillFloor", "SKC-Shop_B07-SAMPLER_008_Plain_Derelict_LOD0", "FloatDeck_Front_" + fi, x, zf, 0f, dy, 4.2f, root, under * 1.5f);
            var s = P("MillFloor", "SKC-Shop_B07-SAMPLER_005_Derelict_LOD0", "FloatDeckSupport_" + fi, x, zf, 0f, 0f, 1.2f, false, root, 0.7f);
            if (s) { var b = WB(s); s.transform.position += new Vector3(0, dy - 0.2f - b.max.y, 0); }
            if (fi % 2 == 0) P("CarnivalBaked", fi % 4 == 0 ? "ferris_wheel" : "carousel", "FloatRide_" + fi, x, zf, 180f, dy, 1.6f, false, root, 0.75f);
            else P("CircusBaked", "small_tent", "FloatTent_" + fi, x, zf, 180f, dy, 2f, false, root, 0.75f);
        }
        // behind the back wall: big silhouettes in the fog
        int bi = 0;
        for (float x = -40f; x <= 160f; x += 22f, bi++)
        {
            float z = WallZ + 22f + (bi % 2) * 10f;
            if (Act == 1)
            {
                if (bi % 3 == 0) P("CarnivalBaked", "ferris_wheel", "FarFerris_" + bi, x, z, 180f, -0.05f, 2.2f, false, root, 0.7f);
                else if (bi % 3 == 1) P("CarnivalBaked", "big_top_tent", "FarBigTop_" + bi, x, z, 180f, -0.05f, 2f, false, root, 0.7f);
                else P("CarnivalBaked", "roller_coaster_piece", "FarCoaster_" + bi, x, z, 180f, -0.05f, 2.4f, false, root, 0.7f);
            }
            else if (Act == 2)
            {
                if (bi % 2 == 0) P("CircusBaked", "ferris_wheel", "FarFerris_" + bi, x, z, 180f, -0.05f, 1.4f, false, root, 0.65f);
                else P("CircusBaked", "big_top", "FarBigTop_" + bi, x, z, 180f, -0.05f, 2f, false, root, 0.7f);
            }
            else if (Act == 3)
            {
                if (bi % 3 == 0) P("CarnivalBaked", "haunted_house", "FarHaunted_" + bi, x, z, 180f, -0.05f, 2f, false, root, 0.6f);
                else if (bi % 3 == 1) P("CircusBaked", "small_tent", "FarTent_" + bi, x, z, 180f, -0.05f, 2.6f, false, root, 0.6f);
                else P("CarnivalBaked", "dead_tree", "FarDeadTree_" + bi, x, z, 180f, -0.05f, 3f, false, root, 0.6f);
            }
            else
            {
                if (bi % 2 == 0) P("CarnivalBaked", "big_top_tent", "FarBigTop_" + bi, x, z, 180f, -0.05f, 2.4f, false, root, 0.6f);
                else P("CarnivalBaked", "swing_chair_ride", "FarSwingRide_" + bi, x, z, 180f, -0.05f, 2f, false, root, 0.6f);
            }
        }
    }

    // ---------------- mechanisms ----------------
    static GameObject PushCrate(string name, float x, float z, float scale = 1f)
    {
        GameObject crate;
        if (Act == 2) crate = P("Fair", "fair-barrel-01", name, x, z, 8f, 0f, 1.5f * scale);
        else if (Act == 3) crate = P("Village", "Prop_Crate", name, x, z, 8f, 0f, 1.15f * scale);
        else if (Act == 4) crate = P("CircusBaked", "circus_ball", name, x, z, 8f, 0f, 1.1f * scale);
        else crate = P("Village", "Prop_Crate", name, x, z, 8f, 0f, 1.2f * scale);
        if (!crate) return null;
        var rb = crate.AddComponent<Rigidbody>(); rb.mass = 12f; rb.constraints = RigidbodyConstraints.FreezeRotation;
        var bc = crate.AddComponent<BoxCollider>(); FitBoxWorld(crate, bc);
        crate.AddComponent<SNPushable>();
        return crate;
    }
    static GameObject PullCabinet(string name, float x, float z, float yaw, Vector3 axis)
    {
        GameObject cab;
        if (Act == 2) cab = P("CircusBaked", "lion_cage", name, x, z, yaw, 0f, 1.0f);
        else if (Act == 4) cab = P("CircusBaked", "lion_cage", name, x, z, yaw, 0f, 1.0f);
        else if (Act == 3) cab = P("Fair", "fair-bowtop-wagon-01", name, x, z, yaw, 0f, 0.6f);
        else cab = P("Fair", "fair-bowtop-wagon-01", name, x, z, yaw, 0f, 0.6f);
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
        var cap = PTop("Fair", "fair-hay-bale-01", name + "_Cap", x, z, 0f, 0.12f, 1.8f, root.transform);
        if (cap) { var ls = cap.transform.localScale; cap.transform.localScale = new Vector3(ls.x, ls.y * 0.3f, ls.z); SnapTop(cap, x, z, 0.12f); }
        var pl = root.AddComponent<SNPressurePlate>();
        pl.cap = cap ? cap.transform : root.transform;
        var bc = root.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(2.2f, 0.8f, 2.2f);
        return pl;
    }
    // Divider across the corridor at x with an opening in the middle closed by a gate.
    static Transform Divider(float x, string gateName)
    {
        var p = ParentFor(x + 1f);
        float[] zs = { -5.6f, 5.6f };
        foreach (float z in zs)
        {
            GameObject dw;
            if (Act == 3) dw = P("CarnivalBaked", "mirror_maze_front", $"Divider_{x:F0}_{z:F0}", x, z, 90f, -0.05f, 0.8f, true, p);
            else if (Act == 2) dw = P("CircusBaked", "game_booth", $"Divider_{x:F0}_{z:F0}", x, z, 90f, -0.05f, 1.4f, true, p);
            else if (Act == 4) dw = P("CircusBaked", "small_tent", $"Divider_{x:F0}_{z:F0}", x, z, 90f, -0.05f, 1.45f, true, p);
            else dw = P("Fair", "fair-booth-stall-01", $"Divider_{x:F0}_{z:F0}", x, z, 90f, -0.05f, 0.75f, true, p);
        }
        var pc = P("PolyHaven", "large_iron_gate_1k", gateName, x, 0f, 90f, -0.05f, 1.3f, false, p);
        Collide(pc);
        // invisible blocker filling the opening above the gate so nothing slips over it
        Box(gateName + "_TopBlocker", new Vector3(x, 5.5f, 0f), new Vector3(0.4f, 5f, 4.2f), false, p);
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

    // ======================= ACT 1 : Arrival - Ticket Plaza & Midway =======================
    static void Act1()
    {
        P("CarnivalBaked", "carnival_sign_arch", "SignArch_A1R1", 5f, 5.6f, 0f, 0f, 1.3f);
        P("CarnivalBaked", "ticket_booth", "TicketBooth_A1R1", 11f, 6.0f, 180f, 0f, 1.2f, true);
        P("CarnivalBaked", "balloon_bunch", "Balloons_A1R1", 1.5f, 6.4f, 0f, 0f, 1.2f);
        P("Fair", "fair-rope-barrier-01", "Rope_A1R1", 9f, -6.2f, 0f, 0f, 1f);
        P("CarnivalBaked", "popcorn_cart", "Popcorn_A1R1", 13.5f, -6.0f, 20f, 0f, 1f, true);
        Lever("Lever_Gate_A1R2", 25.5f, 4.5f);
        P("CarnivalBaked", "cotton_candy_stand", "CottonCandy_A1R2", 19f, 6.0f, 180f, 0f, 1.1f, true);
        P("Fair", "fair-barrel-01", "Barrel_A1R2", 28f, -6.2f, 0f, 0f, 1.4f, true);
        P("Fair", "fair-hay-bale-01", "Hay_A1R2", 21f, -6.3f, 15f, 0f, 1.4f, true);
        var g2 = Divider(30f, "Gate_A1R2");
        GateLink(g2, new[] { FindLever("Lever_Gate_A1R2") }, null);
        PushCrate("Crate_Pushable_A1R3", 35f, -2.5f);
        var p3 = Plate("Plate_A1R3", 41f, 2.6f);
        var g3 = Divider(45f, "Gate_A1R3");
        GateLink(g3, null, new[] { p3 });
        P("CarnivalBaked", "ring_toss_stall", "RingToss_A1R3", 37f, 6.0f, 180f, 0f, 1.2f, true);
        P("CarnivalBaked", "strength_tester", "StrengthTester_A1R3", 43f, -6.0f, 0f, 0f, 1f, true);
        PullCabinet("Wagon_Pullable_A1R4", 52f, 4.6f, 90f, Vector3.forward);
        Lever("Lever_Gate_A1R4", 53f, 6.6f);
        var g4 = Divider(60f, "Gate_A1R4");
        GateLink(g4, new[] { FindLever("Lever_Gate_A1R4") }, null);
        P("CarnivalBaked", "duck_shooting_gallery", "DuckGallery_A1R4", 57.5f, 6.0f, 180f, 0f, 1.1f, true);
        P("Fair", "fair-bowtop-wagon-01", "Wagon_A1R4", 47.5f, -6.0f, 0f, 0f, 0.8f, true);
        P("CarnivalBaked", "carousel", "Carousel_A1R5", 68f, 5.0f, 0f, 0f, 1.0f, true);
        P("Fair", "fair-barrel-01", "Barrel_A1R5", 73f, -6.2f, 0f, 0f, 1.4f, true);
        PushCrate("Crate_Pushable_A1R5", 66f, -3.5f);
        var p6a = Plate("Plate_A1R6a", 79f, -3f);
        var p6b = Plate("Plate_A1R6b", 79f, 3f);
        PushCrate("Crate_Pushable_A1R6", 76.5f, -5.5f);
        var g6 = Divider(83f, "Gate_A1R6");
        GateLink(g6, null, new[] { p6a, p6b });
        P("Park", "SM_OP_Merry_Go_Round", "MerryGoRound_A1R6", 77f, 6.0f, 0f, 0f, 1.3f, true);
        for (int i = 0; i < 3; i++) P("CarnivalBaked", "string_lights_pole", "LightPole_A1R7_" + i, 87f + i * 5f, 6.4f, 0f, 0f, 1.2f);
        P("CarnivalBaked", "swing_chair_ride", "SwingRide_A1R7", 97f, 5.6f, 0f, 0f, 0.9f, true);
        P("CarnivalBaked", "trash_bin_and_bench", "Bench_A1R7", 90f, -6.2f, 0f, 0f, 1.1f, true);
        P("CarnivalBaked", "skull_pumpkin_lantern", "Pumpkin_A1R7", 94f, -6.4f, 0f, 0f, 1.3f);
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var g8 = Divider(111f, "Gate_A1R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        PushCrate("Crate_Pushable_A1R8", 105.5f, -3.8f);
        Mirror(117f, NextScene);
        P("CarnivalBaked", "balloon_bunch", "Balloons_A1R8a", 114f, 6.6f, 0f, 0f, 1.2f);
        P("CarnivalBaked", "balloon_bunch", "Balloons_A1R8b", 119.3f, 6.6f, 0f, 0f, 1.2f);
    }

    // ======================= ACT 2 : Mechanisms - Big Top & Clockwork Rides =======================
    static void Act2()
    {
        P("CircusBaked", "ticket_sign", "TicketSign_A2R1", 3f, 6.2f, 180f, 0f, 1.2f);
        P("CircusBaked", "podium", "Podium_A2R1", 8f, 5.8f, 0f, 0f, 1.2f, true);
        P("CircusBaked", "hoop_stand", "Hoops_A2R1", 12f, -6.0f, 0f, 0f, 1f);
        P("CircusBaked", "balloon_bunch", "Balloons_A2R1", 1.5f, -6.2f, 0f, 0f, 1f);
        Lever("Lever_Gate_A2R2", 25.5f, 4.5f);
        P("CircusBaked", "cannon", "Cannon_A2R2", 19f, 6.0f, 160f, 0f, 1.2f, true);
        P("CircusBaked", "stilts", "Stilts_A2R2", 28f, -6.2f, 0f, 0f, 1.1f);
        var g2 = Divider(30f, "Gate_A2R2");
        GateLink(g2, new[] { FindLever("Lever_Gate_A2R2") }, null);
        PushCrate("Barrel_Pushable_A2R3", 35f, -2.5f);
        var p3 = Plate("Plate_A2R3", 41f, 2.6f);
        var g3 = Divider(45f, "Gate_A2R3");
        GateLink(g3, null, new[] { p3 });
        P("CircusBaked", "carousel", "Carousel_A2R3", 38f, 5.2f, 0f, 0f, 1f, true);
        PullCabinet("LionCage_Pullable_A2R4", 52f, 4.6f, 0f, Vector3.forward);
        Lever("Lever_Gate_A2R4", 53f, 6.6f);
        var g4 = Divider(60f, "Gate_A2R4");
        GateLink(g4, new[] { FindLever("Lever_Gate_A2R4") }, null);
        P("CircusBaked", "swing_ride", "SwingRide_A2R4", 57f, -5.6f, 0f, 0f, 0.8f, true);
        P("CircusBaked", "trapeze", "Trapeze_A2R5", 67f, 6.4f, 0f, 0f, 1.1f);
        P("CircusBaked", "tightrope", "Tightrope_A2R5", 72f, 6.2f, 0f, 0f, 1f);
        P("CircusBaked", "stage_stool", "Stool_A2R5", 69f, 4.8f, 0f, 0f, 1.3f);
        PushCrate("Barrel_Pushable_A2R5", 66.5f, -3.5f);
        P("CircusBaked", "juggling_pins", "Pins_A2R5", 71f, -6.2f, 0f, 0f, 2f);
        var p6a = Plate("Plate_A2R6a", 79f, -3f);
        var p6b = Plate("Plate_A2R6b", 79f, 3f);
        PushCrate("Barrel_Pushable_A2R6", 76.5f, -5.5f);
        var g6 = Divider(83f, "Gate_A2R6");
        GateLink(g6, null, new[] { p6a, p6b });
        P("CircusBaked", "helter_slide", "HelterSlide_A2R6", 77f, 5.6f, 180f, 0f, 1f, true);
        P("CircusBaked", "lion_cage", "LionCage_A2R7", 88f, 6.0f, 180f, 0f, 1.3f, true);
        P("CircusBaked", "cannon", "Cannon_A2R7", 95f, 6.0f, 200f, 0f, 1.3f, true);
        P("CircusBaked", "bumper_car", "BumperCar_A2R7", 91f, -6.0f, 30f, 0f, 1f, true);
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var g8 = Divider(111f, "Gate_A2R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
        P("CircusBaked", "podium", "Podium_A2R8", 114.5f, 6.4f, 0f, 0f, 1.2f);
        P("CircusBaked", "balloon_bunch", "Balloons_A2R8", 119.3f, 6.6f, 0f, 0f, 1.1f);
    }

    // ======================= ACT 3 : Gauntlet - Mirror Maze & Backstage Tents =======================
    static void Act3()
    {
        P("CarnivalBaked", "mirror_maze_front", "MazeFront_A3R1", 7f, 6.6f, 180f, 0f, 1f, true);
        P("CarnivalBaked", "skull_pumpkin_lantern", "Pumpkin_A3R1", 12f, -6.2f, 0f, 0f, 1.3f);
        for (int c = 0; c < 4; c++)
        {
            P("CarnivalBaked", "mirror_maze_front", $"Cover_Mirror_A3R2_{c}", 17f + c * 3.4f, 5.6f, 0f, 0f, 0.55f, true);
            P("Village", "Prop_Crate", $"Cover_Crate_A3R2_{c}", 18.5f + c * 3.4f, -5.6f, 20f * c, 0f, 1.2f, true);
        }
        var d2 = Doll("GiantDoll_Patrol_A3R2", 22f, 6f, 4.5f, 180f, SNGiantDoll.Mood.Patrol);
        d2.waypoints = Waypoints("DollPath_A3R2", new Vector3(18f, 0, 2.5f), new Vector3(28f, 0, 2.5f));
        var r2 = d2.gameObject.AddComponent<SNDollCatchReturn>(); r2.doll = d2;
        var s2 = new GameObject("SafeSpot_A3R2").transform; s2.position = new Vector3(15.5f, 0.15f, 0f); r2.safeSpot = s2;
        d2.viewDistance = 10f;
        P("CarnivalBaked", "mirror_maze_front", "Mirror_A3R3a", 35f, 5.8f, 180f, 0f, 0.9f, true);
        P("CarnivalBaked", "mirror_maze_front", "Mirror_A3R3b", 40f, 5.8f, 180f, 0f, 0.9f, true);
        P("Fair", "fair-bowtop-wagon-01", "Wagon_A3R3", 38f, -6.0f, 0f, 0f, 0.7f, true);
        var d4 = Doll("GiantDoll_Search_A3R4", 52f, -2f, 5f, 90f, SNGiantDoll.Mood.Patrol);
        d4.waypoints = Waypoints("DollPath_A3R4", new Vector3(48f, 0, -1f), new Vector3(57f, 0, 2f));
        var r4 = d4.gameObject.AddComponent<SNDollCatchReturn>(); r4.doll = d4;
        var s4 = new GameObject("SafeSpot_A3R4").transform; s4.position = new Vector3(45.5f, 0.15f, -3f); r4.safeSpot = s4;
        P("Fair", "fair-bowtop-wagon-01", "Wagon_A3R4", 57f, -6.0f, 10f, 0f, 0.8f, true);
        P("CarnivalBaked", "evil_clown_statue", "ClownStatue_A3R4", 50f, -6.2f, 0f, 0f, 1.2f, true);
        var d5 = Doll("GiantDoll_Chase_A3R5", 63f, 5.5f, 5f, 180f, SNGiantDoll.Mood.Dormant);
        d5.waypoints = Waypoints("DollPath_A3R5", new Vector3(64f, 0, 0f), new Vector3(74f, 0, 0f));
        var wake = Box("DollWake_Trigger_A3R5", new Vector3(62.5f, 2f, 0f), new Vector3(1f, 5f, 16f), true);
        var w = wake.AddComponent<SNDollWake>(); w.doll = d5;
        P("CarnivalBaked", "ghost", "GhostProp_A3R5", 68f, -6.2f, 0f, 0f, 1.3f);
        P("CircusBaked", "small_tent", "Tent_A3R5", 72f, 6.0f, 180f, 0f, 1.2f, true);
        P("CircusBaked", "fortune_tent", "RefugeTent_A3R6", 80f, 5.6f, 180f, 0f, 1.2f, true);
        P("Fair", "fair-barrel-01", "Barrel_A3R6", 83f, -6.0f, 0f, 0f, 1.5f, true);
        PointLight("RefugeLight_A3R6", new Vector3(82f, 3.5f, 0f), new Color(0.6f, 0.95f, 0.95f), 8f, 2.5f);
        PushCrate("Crate_Pushable_A3R7", 93f, -2f);
        PullCabinet("Wagon_Pullable_A3R7", 98f, 4.5f, 90f, Vector3.forward);
        P("CarnivalBaked", "fortune_teller_tent", "FortuneTent_A3R7", 92f, 6.0f, 180f, 0f, 1f, true);
        Lever("Lever_Portcullis", 108.6f, 2.2f);
        var g8 = Divider(111f, "Gate_A3R8");
        GateLink(g8, new[] { FindLever("Lever_Portcullis") }, null);
        Mirror(117f, NextScene);
        P("CarnivalBaked", "tombstone", "Tomb_A3R8", 114.5f, 6.6f, 180f, 0f, 1.1f);
    }

    // ======================= ACT 4 : Boss & Mirror - Ringmaster's Arena =======================
    static void Act4()
    {
        P("CircusBaked", "ticket_booth", "TicketBooth_A4R1", 5f, 6.0f, 180f, 0f, 1.1f, true);
        P("CarnivalBaked", "carnival_sign_arch", "SignArch_A4R1", 10f, 5.8f, 0f, 0f, 1.1f);
        P("CarnivalBaked", "iron_fence", "Fence_A4R2a", 19f, -6.6f, 0f, 0f, 1.2f);
        P("CircusBaked", "fortune_tent", "Tent_A4R2", 24f, 6.0f, 180f, 0f, 1.3f, true);
        P("CircusBaked", "clown_figure", "Clown_A4R3", 35f, 6.2f, 180f, 0f, 1.4f, true);
        P("CircusBaked", "podium", "Podium_A4R3", 40f, 6.0f, 0f, 0f, 1.4f, true);
        P("CarnivalBaked", "circus_cannon", "Cannon_A4R3", 38f, -6.0f, 20f, 0f, 1.2f, true);
        PullCabinet("Cage_Pullable_A4R4", 52f, -3.6f, 0f, Vector3.right);
        P("CircusBaked", "lion_cage", "Cage_A4R4", 56f, 6.0f, 180f, 0f, 1.2f, true);
        var root = new GameObject("Boss_Ringmaster").transform;
        var l1 = PullCabinet("CageLock_Pullable_1", 66f, 2.6f, 0f, Vector3.forward);
        var l2 = PullCabinet("CageLock_Pullable_2", 80f, 2.6f, 0f, Vector3.forward);
        var l3 = PullCabinet("CageLock_Pullable_3", 92f, 2.6f, 0f, Vector3.forward);
        P("CircusBaked", "podium", "Cover_Podium_1", 72f, 1.2f, 0f, 0f, 1.6f, true);
        P("CircusBaked", "lion_cage", "Cover_Cage_2", 86f, 1.2f, 0f, 0f, 1.0f, true);
        P("CircusBaked", "stage_stool", "Cover_Stool_1", 76f, -1.0f, 0f, 0f, 2.2f, true);
        P("Fair", "fair-barrel-01", "Cover_Barrel_2", 89f, -1.0f, 0f, 0f, 2f, true);
        var block = PushCrate("Ball_Pushable_Boss", 70f, -5.8f, 1.2f);
        var plate = Plate("Plate_Boss", 96f, -3.5f);
        P("CircusBaked", "circus_ball", "HangingBallWeight_Boss", 96f, -3.5f, 0f, 4.4f, 1.4f);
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
        P("CircusBaked", "trapeze", "Trapeze_A4R8", 115f, 6.6f, 0f, 0f, 1f);
        PointLight("ArenaGlow_1", new Vector3(66f, 3f, 3f), new Color(1f, 0.7f, 0.35f), 10f, 2.8f);
        PointLight("ArenaGlow_2", new Vector3(92f, 3f, 3f), new Color(1f, 0.7f, 0.35f), 10f, 2.8f);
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
        cam.backgroundColor = FogColor();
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

    static Color FogColor() => Act == 1 ? new Color(0.17f, 0.16f, 0.34f) : Act == 2 ? new Color(0.36f, 0.14f, 0.10f) : Act == 3 ? new Color(0.07f, 0.17f, 0.19f) : new Color(0.20f, 0.05f, 0.06f);

    static void Lighting()
    {
        var sun = new GameObject("FillLight");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(Act == 1 ? 22f : 50f, 150f, 0);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fogColor = FogColor();
        if (Act == 1)
        {
            // twilight indigo-gold
            l.intensity = 0.8f; l.color = new Color(1f, 0.82f, 0.55f);
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.ambientLight = new Color(0.36f, 0.35f, 0.52f);
        }
        else if (Act == 2)
        {
            // warm crimson-amber
            l.intensity = 0.75f; l.color = new Color(1f, 0.72f, 0.48f);
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientLight = new Color(0.50f, 0.34f, 0.26f);
        }
        else if (Act == 3)
        {
            // eerie teal-violet
            l.intensity = 0.55f; l.color = new Color(0.55f, 0.85f, 0.85f);
            RenderSettings.fogDensity = 0.02f;
            RenderSettings.ambientLight = new Color(0.26f, 0.34f, 0.40f);
        }
        else
        {
            // deep oxblood-gold
            l.intensity = 0.65f; l.color = new Color(1f, 0.66f, 0.42f);
            RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientLight = new Color(0.42f, 0.25f, 0.22f);
        }
        var lights = new GameObject("PracticalLights").transform;
        Color pc = Act == 1 ? new Color(1f, 0.82f, 0.5f) : Act == 2 ? new Color(1f, 0.62f, 0.3f) : Act == 3 ? new Color(0.45f, 0.9f, 0.9f) : new Color(1f, 0.72f, 0.38f);
        for (int i = 0; i < 8; i++)
            PointLight("Practical_" + i, new Vector3(7f + i * 15f, 4.3f, 1.5f), pc, 13f, Act == 3 ? 2.8f : 3.2f, lights);
        if (Act == 3)
            for (int i = 0; i < 4; i++)
                PointLight("Violet_" + i, new Vector3(12f + i * 30f, 3.5f, 5f), new Color(0.62f, 0.4f, 0.95f), 10f, 2.4f, lights);
    }
}
