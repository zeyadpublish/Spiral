// Spiral Nightmares - Chapter 4 "Abandoned Institute" test scene from the free CGTrader pack
// "Abandoned Hospital Free Horror Hospital Ward and Corridor" (F07), picked by Zeyad.
// Separate test scene: never writes any Chapter 1 scene.
// Visible geometry comes only from the downloaded F07 meshes. The diorama cut (camera-side front wall and
// ceilings removed) is made by deleting triangles from copies of those meshes, like a dollhouse cut.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SNHospitalTestBuilder
{
    const string Root = "Assets/SpiralNightmares";
    const string H = Root + "/Models/HospitalF07/";
    const string CutDir = H + "Cutaway";
    public const string ScenePath = Root + "/Scenes/SN_Test_Hospital.unity";
    const string LogPath = "/workspace/spiral-nightmares/_hosp/build.txt";
    static StringBuilder log;
    static Transform setRoot;
    static int placed;

    // Layout (Unity space). Corridor runs along X. F07 units: unity = (-bx, bz, -by).
    // Segment s corridor occupies x in [15s-15, 15s]; its ward sits behind it (smaller z).
    static readonly int[] Segs = { 0, 1, 2, 3 };

    public static void Build()
    {
        log = new StringBuilder();
        placed = 0;
        Directory.CreateDirectory(CutDir);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        setRoot = new GameObject("Ch4_Test_Hospital_Set").transform;

        foreach (int s in Segs)
        {
            var seg = new GameObject("Segment_" + s).transform;
            seg.SetParent(setRoot, false);
            seg.localPosition = new Vector3(15f * s, 0, 0);
            PlaceArch("SM_F07_Arch_corridor", "Arch_Corridor", seg, true);
            PlaceArch("SM_F07_Arch_ward", "Arch_Ward", seg, false);
            DressCorridor(seg, s);
            DressWard(seg, s);
        }
        BuildBlockers();
        BuildSurroundings();
        BuildGameplay();
        Lighting();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        log.AppendLine("Scene saved " + ScenePath + " placed=" + placed);
        File.WriteAllText(LogPath, log.ToString());
        Debug.Log("[SNHospitalTestBuilder]\n" + log);
        EditorApplication.Exit(0);
    }

    static GameObject Load(string model) => AssetDatabase.LoadAssetAtPath<GameObject>(H + "Meshes/" + model + ".fbx");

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
            if (n.StartsWith("UCX_") || n.Contains("_LOD1") || n.Contains("_LOD2") || n.Contains("_LOD3"))
                t.gameObject.SetActive(false);
        }
        var lg = go.GetComponent<LODGroup>();
        if (lg) lg.enabled = false;
    }

    // ---------------- architecture with dollhouse cut ----------------
    static void PlaceArch(string model, string name, Transform parent, bool corridor)
    {
        var src = Load(model);
        if (!src) { log.AppendLine("MISSING " + model); return; }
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
            string cutPath = CutDir + "/" + model + "_cut_v2.asset";
            var cut = AssetDatabase.LoadAssetAtPath<Mesh>(cutPath);
            if (cut == null)
            {
                cut = CutMesh(mf, corridor, model);
                AssetDatabase.CreateAsset(cut, cutPath);
            }
            mf.sharedMesh = cut;
            var mc = mf.GetComponent<MeshCollider>();
            if (mc) mc.sharedMesh = cut;
        }
        placed++;
    }

    static Mesh CutMesh(MeshFilter mf, bool corridor, string model)
    {
        var src = mf.sharedMesh;
        var m = Object.Instantiate(src);
        m.name = model + "_cut";
        var verts = src.vertices;
        var l2w = mf.transform.localToWorldMatrix;
        // root of segment is at origin when cutting, so world == segment-local
        int removed = 0, kept = 0;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var tris = src.GetTriangles(s);
            var outT = new List<int>(tris.Length);
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = l2w.MultiplyPoint3x4(verts[tris[i]]);
                Vector3 b = l2w.MultiplyPoint3x4(verts[tris[i + 1]]);
                Vector3 c = l2w.MultiplyPoint3x4(verts[tris[i + 2]]);
                Vector3 p = (a + b + c) / 3f;
                bool cut = p.y > 2.95f;                       // ceiling tiles, roof slab, ducts and pipes above
                if (corridor && p.z > -0.30f) cut = true;
                // end walls of each corridor piece, so neighbouring segments join into one long corridor
                if (corridor && (p.x > -0.32f || p.x < -14.68f) && p.y > 0.02f) cut = true;    // camera-side long wall of the corridor (incl. its outer face)
                // dividing wall between corridor (z -3.2) and ward (z -3.32): keep only its lower 1.2 m so the
                // side camera can see into the ward behind it (dollhouse cut)
                if (p.z < -3.0f && p.z > -3.55f && p.y > 1.2f) cut = true;
                // v2: the ward side walls (outer concrete faces) stood as tall dark slabs in the gaps between
                // wards. Cut them down to a 1.0 m dollhouse stub like the dividing wall.
                if (!corridor && (p.x < -11.72f || p.x > -3.28f) && p.y > 1.0f) cut = true;
                if (cut) { removed++; continue; }
                outT.Add(tris[i]); outT.Add(tris[i + 1]); outT.Add(tris[i + 2]); kept++;
            }
            m.SetTriangles(outT, s);
        }
        m.RecalculateBounds();
        log.AppendLine($"cut {model}: kept {kept} tris, removed {removed}");
        return m;
    }

    // ---------------- props (v2: each segment dressed differently) ----------------
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.gameObject.activeInHierarchy).ToArray();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // Place so the bounds centre sits at (x,z) and the bounds bottom at bottomY. Coordinates are segment-local.
    static GameObject P(Transform seg, string model, string name, float x, float z, float yaw = 0f, float bottomY = 0f, Vector3? euler = null)
    {
        var src = Load(model);
        if (!src) { log.AppendLine("MISSING " + model); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = name;
        go.transform.SetParent(seg, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(euler ?? new Vector3(0, yaw, 0)) * src.transform.localRotation;
        ApplyMats(go);
        HideHelpers(go);
        var b = WB(go);
        Vector3 off = seg.InverseTransformPoint(b.center) ;
        float minY = seg.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y;
        go.transform.localPosition += new Vector3(x - off.x, bottomY - minY, z - off.z);
        placed++;
        return go;
    }
    // wall fitting on the corridor back wall (inner face z -3.2)
    static void WC(Transform seg, string model, string name, float x, float y) => P(seg, model, name, x, -3.18f, 0f, y);
    // wall fitting on the ward back window wall (inner face z -11.32)
    static void WW(Transform seg, string model, string name, float x, float y, float z = -11.26f) => P(seg, model, name, x, z, 0f, y);
    // floor decal
    static void D(Transform seg, string model, string name, float x, float z, float yaw) => P(seg, model, name, x, z, yaw, 0.004f);

    static void DressCorridor(Transform seg, int s)
    {
        // bumper rails on the back wall, torn in different places per segment
        for (int i = 0; i < 7; i++)
        {
            float x = -14f + i * 2f + 1f;
            bool torn = (s == 1 && (i == 2 || i == 3)) || (s == 2 && i == 5) || (s == 3 && (i == 0 || i == 4));
            P(seg, torn ? "SM_F07_Rail_Bumper_Corridor_Wall_2m_Torn" : "SM_F07_Rail_Bumper_Corridor_Wall_2m", torn ? "Rail_Torn_" + i : "Rail_" + i, x, -3.17f, 0f);
        }
        if (s == 0) P(seg, "SM_F07_Door_Leaf_Hospital_Vision_0m86", "Door_End_West", -14.9f, -1.6f, 90f);
        if (s == Segs[Segs.Length - 1]) P(seg, "SM_F07_Door_Leaf_Hospital_Vision_0m86_R", "Door_End_East", -0.1f, -1.6f, 90f);

        switch (s)
        {
            case 0: // reception stretch: seating, phone, signs, a toppled stretcher
                P(seg, "SM_F07_Seating_Beam_Hospital_Teal_5_Vandalised", "Seating_Beam", -12.2f, -2.75f, 0f);
                P(seg, "SM_F07_Trolley_Stretcher_Toppled", "Stretcher_Toppled", -8.3f, -1.3f, 70f);
                P(seg, "SM_F07_Wheelchair_Steel_Navy_Sling_Broken", "Wheelchair", -4.4f, -2.4f, 200f);
                P(seg, "SM_F07_Wheel_Wheelchair_Detached", "Wheel_Detached", -3.3f, -1.5f, 30f);
                P(seg, "SM_F07_Bin_Pedal_Clinical", "Bin", -0.8f, -2.8f, 0f);
                P(seg, "SM_F07_Cart_Linen_Hamper", "Linen_Hamper", -14.2f, -2.6f, 15f);
                P(seg, "SM_F07_Papers_Scattered_Floor", "Papers", -6.0f, -1.0f, 20f);
                P(seg, "SM_F07_Debris_Plaster_Paint_Wall_Foot", "Plaster_Debris", -2.0f, -2.9f, 0f);
                P(seg, "SM_F07_Bag_Waste_Yellow_Tied", "Waste_Bag", -1.6f, -0.7f, 0f);
                P(seg, "SM_F07_Sign_Hanging_Direction_Corridor_Dangling", "Sign_Hanging", -6.5f, -2.6f, 0f, 2.25f);
                WC(seg, "SM_F07_Wall_Phone_Handset_Off", "Wall_Phone", -3.0f, 1.5f);
                WC(seg, "SM_F07_Placard_No_Entry", "Placard_NoEntry", -10.0f, 1.7f);
                WC(seg, "SM_F07_Dispenser_Sanitiser_Wall_Broken", "Sanitiser", -9.0f, 1.2f);
                WC(seg, "SM_F07_Sign_Wall_Ward_4", "Sign_Ward", -13.6f, 1.9f);
                D(seg, "SM_F07_Decal_Stain_Floor", "Stain", -5.0f, -1.8f, 0f);
                D(seg, "SM_F07_Decal_Dirt_Drift_2m", "Dirt", -11.0f, -0.5f, 90f);
                P(seg, "SM_F07_Glass_Shards_Floor", "Glass_Shards", -9.4f, -2.6f, 0f);
                break;
            case 1: // collapsed ceiling: tiles everywhere, fallen troffer lights, dangling cables' debris
                P(seg, "SM_F07_Debris_Ceiling_Tiles_A", "Debris_CeilingTiles", -7.5f, -1.6f, 15f);
                P(seg, "SM_F07_Debris_Ceiling_Tiles_B", "Debris_CeilingTiles_B", -10.8f, -1.0f, 40f);
                P(seg, "SM_F07_Debris_Ceiling_Tiles_A", "Debris_CeilingTiles_2", -4.0f, -2.0f, 70f);
                P(seg, "SM_F07_Light_Troffer_2x4_Diffuser_Open", "Fallen_Troffer", -6.2f, -1.2f, 25f, 0f, new Vector3(0f, 25f, 0f));
                P(seg, "SM_F07_Light_Troffer_2x4_Dead", "Fallen_Troffer_2", -12.4f, -2.2f, 0f, 0f, new Vector3(0f, 60f, 0f));
                P(seg, "SM_F07_Chair_Stacking_Grey_Steel_Toppled", "Chair_Toppled", -2.4f, -1.4f, 120f);
                P(seg, "SM_F07_Trolley_Stretcher_Toppled", "Stretcher_Toppled", -9.2f, -2.3f, 10f);
                P(seg, "SM_F07_Door_Leaf_Hospital_Vision_0m92_S", "Door_Fallen", -3.6f, -0.9f, 0f, 0f, new Vector3(90f, 30f, 0f));
                WC(seg, "SM_F07_Cabinet_AED_Wall_Empty", "AED_Cabinet", -1.2f, 1.3f);
                WC(seg, "SM_F07_Sign_Wall_Sluice", "Sign_Sluice", -13.8f, 1.9f);
                P(seg, "SM_F07_Decal_Damp_Streak", "Damp_Streak", -8.0f, -3.19f, 0f, 0.4f);
                P(seg, "SM_F07_Decal_Damp_Streak_B", "Damp_Streak_B", -5.2f, -3.19f, 0f, 0.6f);
                D(seg, "SM_F07_Decal_Stain_Floor", "Stain", -8.6f, -0.8f, 40f);
                P(seg, "SM_F07_Papers_Scattered_Floor", "Papers", -1.5f, -2.4f, 80f);
                break;
            case 2: // supply chaos: linen carts, boxes, spilled supplies, waste
                P(seg, "SM_F07_Cart_Linen_Hamper", "Linen_Hamper", -11.8f, -1.6f, 80f);
                P(seg, "SM_F07_Cart_Linen_Hamper", "Linen_Hamper_2", -10.6f, -2.5f, 10f);
                P(seg, "SM_F07_Box_Medical_Supply_Stack_Open", "Box_Stack", -6.5f, -2.6f, -10f);
                P(seg, "SM_F07_Box_Medical_Supply_Tipped_Spilled", "Box_Tipped", -5.4f, -1.4f, 50f);
                P(seg, "SM_F07_Spill_Medical_Supplies_Floor", "Spill", -7.8f, -1.0f, 20f);
                P(seg, "SM_F07_Bag_Waste_Yellow_Tied", "Waste_Bag", -3.0f, -2.6f, 0f);
                P(seg, "SM_F07_Bag_Waste_Yellow_Tied", "Waste_Bag_2", -2.3f, -2.2f, 40f);
                P(seg, "SM_F07_Bin_Pedal_Clinical", "Bin", -3.6f, -2.8f, 0f);
                P(seg, "SM_F07_Wheelchair_Steel_Navy_Sling_Broken", "Wheelchair", -13.8f, -1.0f, 120f);
                P(seg, "SM_F07_Seating_Beam_Hospital_Teal_5_Vandalised", "Seating_Beam", -1.0f, -0.8f, 90f);
                P(seg, "SM_F07_Paper_Document_Curled_A", "Doc_A", -8.8f, -2.4f, 10f);
                P(seg, "SM_F07_Paper_Document_Curled_B", "Doc_B", -4.4f, -0.6f, 70f);
                WC(seg, "SM_F07_Sign_Wall_Store", "Sign_Store", -12.8f, 1.9f);
                WC(seg, "SM_F07_Placard_Clean_Your_Hands", "Placard_Hands", -4.8f, 1.6f);
                WC(seg, "SM_F07_Socket_Twin_Wall", "Socket", -9.6f, 0.35f);
                D(seg, "SM_F07_Decal_Dirt_Drift_2m", "Dirt", -13.0f, -2.6f, 0f);
                P(seg, "SM_F07_Debris_Plaster_Paint_Wall_Foot", "Plaster_Debris", -0.6f, -2.9f, 0f);
                break;
            default: // flooded-out end: weeds, mould, broken blinds leaning, abandoned wheelchair
                P(seg, "SM_F07_Wheelchair_Steel_Navy_Sling_Broken", "Wheelchair", -7.0f, -1.6f, 160f);
                P(seg, "SM_F07_Weeds_Clump_Pavement_Crack_A", "Weeds", -12.8f, -2.8f, 0f);
                P(seg, "SM_F07_Weeds_Clump_Pavement_Crack_A", "Weeds_2", -4.2f, -2.9f, 80f);
                P(seg, "SM_F07_Weeds_Clump_Pavement_Crack_A", "Weeds_3", -0.8f, -0.6f, 30f);
                P(seg, "SM_F07_Venetian_Blind_150_Broken", "Blind_Fallen", -10.0f, -1.0f, 0f, 0f, new Vector3(90f, 15f, 0f));
                P(seg, "SM_F07_Debris_Ceiling_Tiles_B", "Debris_CeilingTiles_B", -5.4f, -0.8f, 10f);
                P(seg, "SM_F07_Chair_Stacking_Grey_Steel_Toppled", "Chair_Toppled", -9.0f, -2.4f, 200f);
                P(seg, "SM_F07_Trolley_Stretcher_Toppled", "Stretcher_Toppled", -2.6f, -1.8f, 100f);
                P(seg, "SM_F07_Glass_Shards_Floor", "Glass_Shards", -11.4f, -1.6f, 0f);
                P(seg, "SM_F07_Decal_Mould_Patch", "Mould", -6.0f, -3.19f, 0f, 0.3f);
                P(seg, "SM_F07_Decal_Mould_Patch_B", "Mould_B", -13.6f, -3.19f, 0f, 0.2f);
                P(seg, "SM_F07_Decal_Damp_Streak", "Damp_Streak", -3.0f, -3.19f, 0f, 0.5f);
                WC(seg, "SM_F07_Placard_No_Entry", "Placard_NoEntry", -8.4f, 1.7f);
                WC(seg, "SM_F07_Switch_Wall_2Gang", "Switch", -1.4f, 1.2f);
                D(seg, "SM_F07_Decal_Stain_Floor", "Stain", -7.6f, -0.6f, 10f);
                P(seg, "SM_F07_Papers_Scattered_Floor", "Papers", -12.0f, -0.7f, 30f);
                break;
        }
    }

    static void DressWard(Transform seg, int s)
    {
        // ward interior: unity x -12..-3, z -11.32..-3.32
        float[] bx = { -10.6f, -8.3f, -6.0f, -3.9f };
        switch (s)
        {
            case 0: // quiet abandoned ward: bare beds in a row, nurse station, curtains
                for (int i = 0; i < 4; i++)
                {
                    P(seg, "SM_F07_Bed_Hospital_Ward_Bare", "Bed_" + i, bx[i], -10.0f, 0f);
                    if (i != 1) P(seg, "SM_F07_Locker_Bedside_Ward", "Locker_" + i, bx[i] + 0.85f, -10.8f, 180f);
                    if (i == 0 || i == 2) P(seg, "SM_F07_Pillow_Ticking_Stained", "Pillow_" + i, bx[i], -10.6f, 10f, 0.62f);
                }
                P(seg, "SM_F07_Stand_IV_Four_Hook_Empty", "IV_Stand", -7.4f, -9.4f, 0f);
                P(seg, "SM_F07_Trunking_Bedhead_Gas_2m", "Trunking_A", -9.5f, -11.25f, 0f);
                P(seg, "SM_F07_Trunking_Bedhead_Gas_2m_Ripped", "Trunking_B", -5.0f, -11.25f, 0f);
                P(seg, "SM_F07_Screen_Curtain_Ward_Mobile_Torn", "Screen_Curtain", -4.0f, -7.6f, 80f);
                P(seg, "SM_F07_Counter_Nurse_Station_L_3m2_Ransacked", "Nurse_Station", -10.3f, -5.0f, 90f);
                P(seg, "SM_F07_Chair_Task_Mesh_Navy", "Nurse_Chair", -9.2f, -5.6f, 140f);
                P(seg, "SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", "Instrument_Cabinet", -3.5f, -5.6f, -90f);
                P(seg, "SM_F07_Cart_Medication_Locking_Blue_Pried", "Med_Cart", -5.2f, -5.0f, 30f);
                P(seg, "SM_F07_Trolley_Instrument_Stainless_Empty", "Instrument_Trolley", -6.6f, -6.6f, -20f);
                P(seg, "SM_F07_Table_Overbed", "Overbed_Table", -10.6f, -8.6f, 15f);
                P(seg, "SM_F07_Radiator_Cast_Iron_1m2", "Radiator", -7.5f, -11.2f, 0f);
                WW(seg, "SM_F07_Clock_Wall_Ward_Stopped", "Clock", -7.5f, 2.4f, -11.28f);
                P(seg, "SM_F07_Box_Medical_Supply_Stack_Open", "Box_Stack", -4.6f, -4.0f, -15f);
                P(seg, "SM_F07_Chair_Stacking_Grey_Steel", "Chair", -3.6f, -8.8f, 210f);
                P(seg, "SM_F07_Patient_Chart_Clipboard", "Chart", -8.3f, -9.8f, 0f, 0.62f);
                D(seg, "SM_F07_Decal_Dirt_Drift_2m", "Dirt", -6.5f, -4.2f, 0f);
                break;
            case 1: // ICU: electric beds, ventilator, monitors, cubicle curtains, ceiling debris
                P(seg, "SM_F07_Bed_ICU_Electric_Stripped", "Bed_ICU_0", -10.4f, -9.8f, 0f);
                P(seg, "SM_F07_Bed_ICU_Electric_Stripped", "Bed_ICU_1", -7.6f, -9.8f, 0f);
                P(seg, "SM_F07_Bed_Hospital_Ward_Bare", "Bed_2", -4.6f, -10.0f, 0f);
                P(seg, "SM_F07_Ventilator_ICU_Stand_Dead", "Ventilator", -9.0f, -9.6f, 180f);
                P(seg, "SM_F07_Monitor_Patient_Stand_Dead", "Monitor", -6.2f, -9.3f, 170f);
                P(seg, "SM_F07_Stand_IV_Four_Hook_Empty", "IV_Stand", -5.4f, -9.0f, 0f);
                P(seg, "SM_F07_Pendant_Ceiling_ICU_Boom_Stripped", "ICU_Boom_Fallen", -8.4f, -7.4f, 0f, 0f, new Vector3(90f, 20f, 0f));
                P(seg, "SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Torn", "Cubicle_Curtain", -6.6f, -8.6f, 90f, 0.0f);
                P(seg, "SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Half", "Cubicle_Curtain_2", -3.4f, -7.0f, 90f, 0.0f);
                P(seg, "SM_F07_Cart_Crash_Drawers_Red_Stripped", "Crash_Cart", -11.3f, -6.6f, 100f);
                P(seg, "SM_F07_Trunking_Bedhead_Gas_2m_Ripped", "Trunking", -9.0f, -11.25f, 0f);
                P(seg, "SM_F07_Debris_Ceiling_Tiles_A", "Debris_CeilingTiles", -6.0f, -5.6f, 30f);
                P(seg, "SM_F07_Debris_Ceiling_Tiles_B", "Debris_CeilingTiles_B", -9.8f, -4.6f, 75f);
                P(seg, "SM_F07_Light_Troffer_2x4_Flicker", "Fallen_Troffer", -4.6f, -4.6f, 0f);
                P(seg, "SM_F07_Bed_Hospital_Ward_Bare", "Bed_Toppled", -10.6f, -4.6f, 0f, 0f, new Vector3(0f, 70f, 90f));
                WW(seg, "SM_F07_Venetian_Blind_150_Broken", "Blind", -4.6f, 1.3f, -11.22f);
                P(seg, "SM_F07_Decal_Damp_Streak_B", "Damp", -11.0f, -11.28f, 0f, 0.8f);
                D(seg, "SM_F07_Decal_Stain_Floor", "Stain", -7.0f, -6.4f, 0f);
                P(seg, "SM_F07_Glass_Shards_Floor", "Glass_Shards", -5.0f, -6.8f, 0f);
                break;
            case 2: // looted store ward: nurse station ransacked, boxes, carts, papers
                P(seg, "SM_F07_Bed_Hospital_Ward_Bare", "Bed_0", -10.6f, -10.0f, 0f);
                P(seg, "SM_F07_Bed_Hospital_Ward_Bare", "Bed_1", -4.0f, -9.6f, 35f);
                P(seg, "SM_F07_Locker_Bedside_Ward", "Locker_0", -9.7f, -10.8f, 180f);
                P(seg, "SM_F07_Counter_Nurse_Station_L_3m2_Ransacked", "Nurse_Station", -7.4f, -9.8f, 180f);
                P(seg, "SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", "Instrument_Cabinet", -11.4f, -6.8f, 90f);
                P(seg, "SM_F07_Cabinet_Instrument_Stainless_1m2_Looted", "Instrument_Cabinet_2", -11.4f, -5.4f, 90f);
                P(seg, "SM_F07_Box_Medical_Supply_Stack_Open", "Box_Stack", -8.8f, -6.2f, 10f);
                P(seg, "SM_F07_Box_Medical_Supply_Stack_Open", "Box_Stack_2", -8.0f, -6.6f, -20f);
                P(seg, "SM_F07_Box_Medical_Supply_Tipped_Spilled", "Box_Tipped", -6.6f, -5.4f, 60f);
                P(seg, "SM_F07_Spill_Medical_Supplies_Floor", "Spill", -7.2f, -4.4f, 0f);
                P(seg, "SM_F07_Cart_Medication_Locking_Blue_Pried", "Med_Cart", -4.4f, -6.2f, -60f);
                P(seg, "SM_F07_Cart_Crash_Drawers_Red_Stripped", "Crash_Cart", -3.6f, -4.4f, 20f);
                P(seg, "SM_F07_Trolley_Instrument_Stainless_Empty", "Instrument_Trolley", -5.6f, -7.8f, 40f);
                P(seg, "SM_F07_Papers_Scattered_Floor", "Papers", -9.6f, -7.8f, 15f);
                P(seg, "SM_F07_Papers_Scattered_Floor", "Papers_2", -6.0f, -8.6f, 100f);
                P(seg, "SM_F07_Paper_Document_Curled_C", "Doc_C", -10.2f, -8.8f, 0f);
                P(seg, "SM_F07_Chair_Task_Mesh_Navy", "Chair_Task", -6.4f, -10.2f, 200f, 0f, new Vector3(90f, 200f, 0f));
                WW(seg, "SM_F07_Sign_Wall_Store", "Sign_Store", -6.0f, 2.2f, -11.28f);
                P(seg, "SM_F07_Screen_Curtain_Ward_Mobile_Torn", "Screen_Curtain", -9.0f, -4.2f, 10f);
                D(seg, "SM_F07_Decal_Dirt_Drift_2m", "Dirt", -4.0f, -8.0f, 90f);
                break;
            default: // decayed ward: pushed beds, weeds, mould, broken rails
                P(seg, "SM_F07_Bed_Hospital_Ward_Bare", "Bed_0", -10.4f, -9.8f, 25f);
                P(seg, "SM_F07_Bed_Hospital_Ward_Bare", "Bed_1", -7.8f, -10.2f, -15f);
                P(seg, "SM_F07_Bed_ICU_Electric_Stripped", "Bed_ICU", -4.4f, -9.6f, 10f);
                P(seg, "SM_F07_Locker_Bedside_Ward", "Locker_Tipped", -9.0f, -8.4f, 0f, 0f, new Vector3(0f, 30f, 90f));
                P(seg, "SM_F07_Rail_Bed_Side_Broken_Off", "Bed_Rail_Broken", -6.0f, -8.6f, 35f);
                P(seg, "SM_F07_Rail_Bed_Side_Broken_Off", "Bed_Rail_Broken_2", -5.2f, -7.9f, 80f);
                P(seg, "SM_F07_Weeds_Clump_Pavement_Crack_A", "Weeds", -11.6f, -10.9f, 0f);
                P(seg, "SM_F07_Weeds_Clump_Pavement_Crack_A", "Weeds_2", -3.4f, -10.8f, 50f);
                P(seg, "SM_F07_Weeds_Clump_Pavement_Crack_A", "Weeds_3", -7.0f, -6.0f, 20f);
                P(seg, "SM_F07_Weeds_Clump_Pavement_Crack_A", "Weeds_4", -10.0f, -4.0f, 70f);
                P(seg, "SM_F07_Curtain_Cubicle_Ceiling_Track_2m4_Torn", "Cubicle_Curtain", -8.8f, -6.8f, 0f);
                P(seg, "SM_F07_Wheelchair_Steel_Navy_Sling_Broken", "Wheelchair", -4.0f, -5.4f, 230f);
                P(seg, "SM_F07_Table_Overbed", "Overbed_Table_Toppled", -6.4f, -4.6f, 0f, 0f, new Vector3(0f, 40f, 90f));
                P(seg, "SM_F07_Chair_Stacking_Grey_Steel_Toppled", "Chair_Toppled", -9.8f, -6.2f, 140f);
                P(seg, "SM_F07_Radiator_Cast_Iron_1m2", "Radiator", -6.2f, -11.2f, 0f);
                WW(seg, "SM_F07_Venetian_Blind_150_Broken", "Blind", -8.0f, 1.2f, -11.22f);
                WW(seg, "SM_F07_Clock_Wall_Ward_Stopped", "Clock", -11.2f, 2.3f, -11.28f);
                P(seg, "SM_F07_Decal_Mould_Patch", "Mould", -5.0f, -11.28f, 0f, 0.4f);
                P(seg, "SM_F07_Decal_Mould_Patch_B", "Mould_B", -10.0f, -11.28f, 0f, 1.0f);
                D(seg, "SM_F07_Decal_Stain_Floor", "Stain", -7.6f, -7.4f, 60f);
                P(seg, "SM_F07_Debris_Plaster_Paint_Wall_Foot", "Plaster", -3.3f, -7.6f, 90f);
                break;
        }
    }

    // ---------------- v2: textured ground + hospital backdrop instead of black void ----------------
    static Material floorSrc;
    static readonly Dictionary<int, Material> darkCache = new Dictionary<int, Material>();

    static Material FindMat(string n) => AssetDatabase.LoadAssetAtPath<Material>(H + "Materials/" + n + ".mat");

    static Material Dark(Material src, float k)
    {
        if (!src) return null;
        int key = src.name.GetHashCode() * 1000 + Mathf.RoundToInt(k * 100);
        if (darkCache.TryGetValue(key, out var m) && m) return m;
        string path = H + "Materials/" + src.name + "_Backdrop" + Mathf.RoundToInt(k * 100) + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        m.name = src.name + "_Backdrop" + Mathf.RoundToInt(k * 100);
        if (m.HasProperty("_BaseColor")) { var c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white; m.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a)); }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(m);
        darkCache[key] = m;
        return m;
    }

    static void DarkenGo(GameObject go, float k)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) if (ms[i]) ms[i] = Dark(ms[i], k);
            r.sharedMaterials = ms;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // Copies of the F07 architecture with only their floor triangles kept: real textured hospital floor tiles
    // used as the ground around the set and in the gaps between wards.
    static Mesh FloorMesh(string model)
    {
        string path = CutDir + "/" + model + "_flooronly_v2.asset";
        var have = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (have) return have;
        var src = Load(model);
        var tmp = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(tmp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        tmp.transform.position = Vector3.zero;
        Mesh outMesh = null;
        foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.gameObject.activeInHierarchy || !mf.sharedMesh || mf.name.StartsWith("UCX")) continue;
            var sm = mf.sharedMesh;
            var mr = mf.GetComponent<MeshRenderer>();
            var mats = mr ? mr.sharedMaterials : new Material[0];
            var verts = sm.vertices; var l2w = mf.transform.localToWorldMatrix;
            var keep = new List<int>();
            for (int s = 0; s < sm.subMeshCount; s++)
            {
                string mn = s < mats.Length && mats[s] ? mats[s].name.Replace(" (Instance)", "") : "";
                if (!mn.Contains("Floor")) continue;
                var tris = sm.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 c = (l2w.MultiplyPoint3x4(verts[tris[i]]) + l2w.MultiplyPoint3x4(verts[tris[i + 1]]) + l2w.MultiplyPoint3x4(verts[tris[i + 2]])) / 3f;
                    if (Mathf.Abs(c.y) > 0.03f) continue;
                    keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                }
            }
            var remap = new Dictionary<int, int>();
            var cv = new List<Vector3>(); var cuv = new List<Vector2>(); var ct = new List<int>();
            var suv = sm.uv;
            foreach (int vi in keep)
            {
                if (!remap.TryGetValue(vi, out int ni)) { ni = cv.Count; remap[vi] = ni; cv.Add(l2w.MultiplyPoint3x4(verts[vi])); cuv.Add(vi < suv.Length ? suv[vi] : Vector2.zero); }
                ct.Add(ni);
            }
            var nm = new Mesh { name = model + "_flooronly" };
            nm.vertices = cv.ToArray(); nm.uv = cuv.ToArray(); nm.triangles = ct.ToArray();
            nm.RecalculateNormals(); nm.RecalculateBounds();
            log.AppendLine($"flooronly {model}: {ct.Count / 3} tris bounds {nm.bounds}");
            outMesh = nm;
            break;
            // unreachable old path below
            var nmOld = new Mesh { name = model + "_flooronly" };
            var nv = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) nv[i] = l2w.MultiplyPoint3x4(verts[i]);
            nm.vertices = nv; nm.uv = sm.uv; nm.normals = sm.normals; nm.triangles = keep.ToArray();
            nm.RecalculateNormals(); nm.RecalculateBounds();
            outMesh = nm;
            log.AppendLine($"flooronly {model}: {keep.Count / 3} tris bounds {nm.bounds}");
            break;
        }
        Object.DestroyImmediate(tmp);
        if (outMesh) AssetDatabase.CreateAsset(outMesh, path);
        return outMesh;
    }

    static GameObject FloorTile(Transform parent, Mesh mesh, string name, float cx, float cz, float yaw, float topY, float dark)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = g.AddComponent<MeshRenderer>();
        mr.sharedMaterial = Dark(floorSrc, dark);
        mr.shadowCastingMode = ShadowCastingMode.Off;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = mr.bounds;
        g.transform.position += new Vector3(cx - b.center.x, topY - b.max.y, cz - b.center.z);
        return g;
    }

    // Places a cutaway copy of an F07 architecture piece (ceilings and camera-side walls removed) as backdrop.
    static void BackArch(Transform parent, string model, string name, Vector3 offset, float yaw, float dark)
    {
        var src = Load(model);
        if (!src) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        var baseRot = src.transform.localRotation;   // FBX root carries the Z-up -> Y-up rotation
        go.transform.localRotation = baseRot;
        ApplyMats(go); HideHelpers(go);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.gameObject.activeInHierarchy || !mf.sharedMesh) continue;
            var cut = AssetDatabase.LoadAssetAtPath<Mesh>(CutDir + "/" + model + "_cut_v2.asset");
            if (cut) mf.sharedMesh = cut;
            var mc = mf.GetComponent<MeshCollider>(); if (mc) Object.DestroyImmediate(mc);
        }
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * baseRot;
        go.transform.localPosition = offset;
        DarkenGo(go, dark);
    }

    static void BuildSurroundings()
    {
        var root = new GameObject("Surroundings_Backdrop").transform;
        floorSrc = FindMat("MI_F07_Arch_Floor_Vinyl_A");
        if (!floorSrc) floorSrc = FindMat("MI_F07_Arch_Floor_Vinyl_B");
        var wardFloor = FloorMesh("SM_F07_Arch_ward");
        var corrFloor = FloorMesh("SM_F07_Arch_corridor");
        float x0 = -15f, x1 = 15f * Segs.Length - 15f;

        // gaps between the ward wings (and past both ends): floor at ward level
        var gaps = new GameObject("Gap_Floors").transform; gaps.SetParent(root, false);
        for (int s = 0; s <= Segs.Length; s++)
        {
            float gx = 15f * s - 15f;  // gap centre between segment s-1 and s; s=0 -> left end, s=4 -> right end
            if (wardFloor) FloorTile(gaps, wardFloor, "Gap_Floor_" + s, gx, -7.4f, 0f, -0.004f, 0.8f);
        }

        // ground around the whole set: behind the back wall, in front of the corridor, and to both sides
        var ground = new GameObject("Backdrop_Ground").transform; ground.SetParent(root, false);
        int gi = 0;
        // ward floor tiles are 9.0 x 8.0 m; step well below that so tiles always overlap (v2 had gaps: corridor tiles are only 3.2 m deep)
        for (float x = x0 - 45f; x <= x1 + 45f; x += 6.0f)
            for (float z = -75f; z <= 50f; z += 5.5f)
            {
                bool insideSet = x > x0 - 1f && x < x1 + 1f && z > -11.0f && z < -0.3f;
                if (insideSet) continue;
                float dist = Mathf.Max(0f, Mathf.Max(x0 - 4f - x, x - x1 - 4f), Mathf.Max(-11.6f - z, z - 0.4f));
                float k = Mathf.Lerp(0.6f, 0.28f, Mathf.Clamp01(dist / 32f));
                if (wardFloor) FloorTile(ground, wardFloor, "Backdrop_Ground_" + gi, x, z, 90f * (gi % 4), -0.03f, k);
                gi++;
            }

        // further ward wings of the institute behind the back wall, seen through and above the windows
        var back = new GameObject("Backdrop_Wings").transform; back.SetParent(root, false);
        int bi = 0;
        for (int row = 0; row < 3; row++)
        {
            float dz = -8.6f - row * 8.6f;
            float dark = row == 0 ? 0.62f : (row == 1 ? 0.48f : 0.36f);
            float shift = (row % 2 == 0) ? 7.5f : 0f;
            for (float x = x0 - 30f + shift; x <= x1 + 30f; x += 15f)
            {
                // gap filler wing between the front wings, set back one row, plus rows behind
                BackArch(back, "SM_F07_Arch_ward", $"Backdrop_Ward_{row}_{bi}", new Vector3(x, -0.02f, dz), 0f, dark);
                bi++;
            }
        }
        // wings to the left and right ends, continuing the row
        for (int e = 0; e < 2; e++)
        {
            float x = e == 0 ? x0 - 15f : x1 + 15f;
            for (int j = 0; j < 2; j++)
                BackArch(back, "SM_F07_Arch_ward", $"Backdrop_EndWard_{e}_{j}", new Vector3(x + (e == 0 ? -15f * j : 15f * j), -0.02f, 0f), 0f, 0.55f - 0.1f * j);
        }
        // in front of the camera side: low corridor shells further out, fading into fog
        for (float x = x0 - 30f; x <= x1 + 30f; x += 15f)
        {
            BackArch(back, "SM_F07_Arch_corridor", $"Backdrop_FrontCorridor_A_{x}", new Vector3(x, -0.02f, 17f), 0f, 0.42f);
            BackArch(back, "SM_F07_Arch_corridor", $"Backdrop_FrontCorridor_B_{x}", new Vector3(x + 7f, -0.02f, 30f), 180f, 0.32f);
        }
        log.AppendLine("Surroundings built: gap floors, ground, backdrop wings");
    }

    // Invisible collision only.
    static void BuildBlockers()
    {
        var root = new GameObject("Collision_Invisible").transform;
        void B(string n, Vector3 c, Vector3 size)
        {
            var g = new GameObject(n); g.transform.SetParent(root, false);
            g.transform.position = c; var bc = g.AddComponent<BoxCollider>(); bc.size = size;
        }
        float x0 = -15f, x1 = 15f * Segs.Length - 15f;
        B("Floor", new Vector3((x0 + x1) / 2f, -0.25f, -5.5f), new Vector3(x1 - x0 + 1f, 0.5f, 13f));
        B("Wall_Back", new Vector3((x0 + x1) / 2f, 2f, -11.5f), new Vector3(x1 - x0 + 1f, 4f, 0.4f));
        B("Wall_Front", new Vector3((x0 + x1) / 2f, 2f, 0.15f), new Vector3(x1 - x0 + 1f, 4f, 0.4f));
        B("Wall_Left", new Vector3(x0 - 0.15f, 2f, -5.5f), new Vector3(0.4f, 4f, 13f));
        B("Wall_Right", new Vector3(x1 + 0.15f, 2f, -5.5f), new Vector3(0.4f, 4f, 13f));
    }

    static void BuildGameplay()
    {
        var archerPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Timmy_Archer.prefab");
        var tinkPf = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Kaya_Tinkerer.prefab");
        var archer = (GameObject)PrefabUtility.InstantiatePrefab(archerPf);
        archer.transform.position = new Vector3(-12.5f, 0.05f, -1.5f);
        archer.transform.rotation = Quaternion.Euler(0, 90f, 0);
        var tink = (GameObject)PrefabUtility.InstantiatePrefab(tinkPf);
        tink.transform.position = new Vector3(-13.8f, 0.05f, -2.0f);
        tink.transform.rotation = Quaternion.Euler(0, 90f, 0);
        var comp = tink.GetComponent<SNCompanionAI>();
        if (comp) comp.target = archer.transform;

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.085f, 0.078f);
        cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 220f;
        var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camGo.transform.position = archer.transform.position + new Vector3(-3f, 6.5f, 15f);
        camGo.transform.LookAt(archer.transform.position + new Vector3(2f, 1.0f, -3f));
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

    static void Lighting()
    {
        // Chapter 4 dominant colour: cold sickly green-grey. Fog everywhere, faint moon fill, a few dead-fluorescent practicals.
        var moon = new GameObject("MoonLight");
        var l = moon.AddComponent<Light>();
        l.type = LightType.Directional; l.intensity = 0.35f; l.color = new Color(0.55f, 0.72f, 0.66f);
        l.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(55f, 200f, 0);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.05f, 0.085f, 0.078f);
        RenderSettings.fogDensity = 0.02f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.2f, 0.19f);

        var lights = new GameObject("PracticalLights").transform;
        void Pt(string n, Vector3 p, Color c, float range, float inten)
        {
            var g = new GameObject(n); g.transform.SetParent(lights, false); g.transform.position = p;
            var pl = g.AddComponent<Light>(); pl.type = LightType.Point; pl.color = c; pl.range = range; pl.intensity = inten; pl.shadows = LightShadows.Soft;
        }
        foreach (int s in Segs)
        {
            float o = 15f * s;
            Pt("Corridor_Fluorescent_" + s, new Vector3(o - 7.5f, 2.7f, -1.6f), new Color(0.75f, 0.95f, 0.85f), 9f, 2.2f);
            Pt("Ward_Fluorescent_" + s, new Vector3(o - 7.5f, 2.7f, -7.5f), new Color(0.7f, 0.9f, 0.85f), 9f, 1.8f);
        }
    }
}
