using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB9FixUV
{
    static StringBuilder sb = new StringBuilder();
    static RenderTexture grt; static Texture2D gtex;
    static Texture2D Grab(Camera cam)
    {
        if (!grt) grt = new RenderTexture(1280, 720, 24);
        if (!gtex) gtex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = grt; cam.Render(); RenderTexture.active = grt;
        gtex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); gtex.Apply();
        cam.targetTexture = null; RenderTexture.active = null;
        return gtex;
    }
    static void Save(Camera cam, string n){ var t = Grab(cam); File.WriteAllBytes("/workspace/spiral-nightmares/_gb8/uv_" + n + ".png", t.EncodeToPNG()); int k=0; foreach (var c in t.GetPixels()) if (c.r+c.g+c.b < 0.012f) k++; sb.AppendLine(n + " black=" + k); }

    public static void Run()
    {
        try { Go(); } catch (System.Exception e) { sb.AppendLine("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb8/uv.txt", sb.ToString());
        EditorApplication.Exit(0);
    }

    static Mesh Fix(Mesh src)
    {
        var verts = new List<Vector3>(); src.GetVertices(verts);
        var norms = new List<Vector3>(); src.GetNormals(norms);
        var tans = new List<Vector4>(); src.GetTangents(tans);
        var uvs = new List<Vector2>(); src.GetUVs(0, uvs);
        var subs = new List<int[]>();
        for (int s = 0; s < src.subMeshCount; s++) subs.Add(src.GetIndices(s));
        int fixedTris = 0;
        for (int s = 0; s < subs.Count; s++)
        {
            var idx = subs[s];
            var outIdx = new List<int>();
            for (int t = 0; t < idx.Length; t += 3)
            {
                int a = idx[t], b = idx[t+1], c = idx[t+2];
                bool degen = uvs[a] == Vector2.zero && uvs[b] == Vector2.zero && uvs[c] == Vector2.zero;
                if (!degen) { outIdx.Add(a); outIdx.Add(b); outIdx.Add(c); continue; }
                Vector3 n = norms.Count > a ? norms[a] : Vector3.up;
                // planar projection onto the plane of the face
                Vector3 an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                foreach (int v in new[] { a, b, c })
                {
                    Vector3 p = verts[v];
                    Vector2 uv;
                    if (an.y >= an.x && an.y >= an.z) uv = new Vector2(p.x, p.z);
                    else if (an.x >= an.z) uv = new Vector2(p.z, p.y);
                    else uv = new Vector2(p.x, p.y);
                    uv = uv * 0.45f + new Vector2(0.5f, 0.5f);
                    verts.Add(p); norms.Add(norms.Count > v ? norms[v] : n); if (tans.Count > v) tans.Add(tans[v]);
                    uvs.Add(uv);
                    outIdx.Add(verts.Count - 1);
                }
                fixedTris++;
            }
            subs[s] = outIdx.ToArray();
        }
        var m = new Mesh();
        m.name = src.name + "_uvfixed";
        m.indexFormat = src.indexFormat;
        m.SetVertices(verts);
        if (norms.Count == verts.Count) m.SetNormals(norms);
        if (tans.Count == verts.Count) m.SetTangents(tans);
        m.SetUVs(0, uvs);
        m.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) m.SetIndices(subs[s], MeshTopology.Triangles, s);
        m.RecalculateTangents();
        m.RecalculateBounds();
        sb.AppendLine("fixed triangles " + fixedTris + " verts " + src.vertexCount + " -> " + verts.Count);
        return m;
    }

    static void Go()
    {
        var src = AssetDatabase.LoadAllAssetsAtPath("Assets/SpiralNightmares/Models/Chapter1/LG_crypt.fbx").OfType<Mesh>().First();
        string path = "Assets/SpiralNightmares/Models/Generated/LG_crypt_uvfixed.asset";
        var fixedMesh = Fix(src);
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing) { EditorUtility.CopySerialized(fixedMesh, existing); fixedMesh = existing; EditorUtility.SetDirty(existing); }
        else AssetDatabase.CreateAsset(fixedMesh, path);
        AssetDatabase.SaveAssets();

        foreach (var scenePath in new[] { "Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity", "Assets/SpiralNightmares/Scenes/SN_Ch1_Act4_SunkenNecropolis.unity" })
        {
            var scene = EditorSceneManager.OpenScene(scenePath);
            int n = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
                if (mf.sharedMesh == src) { mf.sharedMesh = fixedMesh; EditorUtility.SetDirty(mf); n++; }
            sb.AppendLine(scenePath + " swapped " + n);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // verify render
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        var cam = Camera.main;
        var fg = cam.transform.Find("Foreground_OutOfFocus"); if (fg) fg.gameObject.SetActive(false);
        var views = new (string, Vector3, Vector3)[] {
            ("f450", new Vector3(6.7f, 4.2f, -1.4f), new Vector3(10.0f, 0.8f, 8.0f)),
            ("f780", new Vector3(22.2f, 5.1f, -4.6f), new Vector3(26.5f, 0.8f, 4.1f)),
            ("f1620", new Vector3(55.0f, 6.9f, -8.3f), new Vector3(59.0f, 0.8f, -0.5f)),
            ("f2340", new Vector3(91.5f, 4.2f, -8.3f), new Vector3(96.0f, 0.8f, 0.0f)),
        };
        foreach (var v in views)
        {
            cam.transform.position = v.Item2;
            cam.transform.rotation = Quaternion.LookRotation(v.Item3 - v.Item2);
            cam.fieldOfView = 45;
            Grab(cam); Grab(cam);
            Save(cam, v.Item1);
        }
    }
}
