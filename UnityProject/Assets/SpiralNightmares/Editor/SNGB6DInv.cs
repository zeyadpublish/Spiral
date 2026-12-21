using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB6DInv
{
    static StringBuilder sb = new StringBuilder();
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(700, 700, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(700, 700, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 700, 700), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb6d/" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        var inst = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).First(x => x.sharedMesh && x.sharedMesh.name == "Mausoleum" && x.name.Contains("Mausoleum_R3") || (x.sharedMesh && x.sharedMesh.name=="Mausoleum" && x.transform.parent && x.transform.parent.name.Contains("Mausoleum_R3")));
        sb.AppendLine("inst " + inst.name + " parent " + inst.transform.parent.name + " rot " + inst.transform.rotation.eulerAngles + " scale " + inst.transform.lossyScale + " pos " + inst.transform.position);
        var m = inst.sharedMesh; var v = m.vertices;
        var W = inst.transform;
        var cols = new[] { Color.white, Color.red, Color.green, Color.blue, Color.yellow, Color.cyan, Color.magenta, new Color(1,.5f,0), new Color(.5f,0,1), new Color(0,.5f,0), new Color(.5f,.25f,0), Color.gray, new Color(1,.7f,.7f), new Color(.7f,1,.7f), new Color(.7f,.7f,1), Color.black };
        var newMesh = new Mesh(); newMesh.indexFormat = m.indexFormat;
        newMesh.vertices = v; newMesh.normals = m.normals;
        var allTris = new List<int>(); var colors = new Color[v.Length];
        int ci = 0;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var idx = m.GetTriangles(s);
            var map = new Dictionary<Vector3Int, int>(); int[] wid = new int[v.Length];
            var wv = v.Select(p => W.TransformPoint(p)).ToArray();
            for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(wv[i] * 500f); if (!map.ContainsKey(k)) map[k] = map.Count; wid[i] = map[k]; }
            int n = map.Count; var par = Enumerable.Range(0, n).ToArray();
            System.Func<int, int> find = x => { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; };
            for (int i = 0; i < idx.Length; i += 3) { int a = find(wid[idx[i]]); par[find(wid[idx[i + 1]])] = a; par[find(wid[idx[i + 2]])] = a; }
            var ids = new Dictionary<int, int>();
            for (int i = 0; i < idx.Length; i += 3)
            {
                int c = find(wid[idx[i]]);
                if (!ids.ContainsKey(c)) { ids[c] = ci++; var bb = new Bounds(wv[idx[i]], Vector3.zero); for (int j = 0; j < idx.Length; j++) if (find(wid[idx[j]]) == c) bb.Encapsulate(wv[idx[j]]); sb.AppendLine($"comp {ids[c]} sub{s} color={cols[ids[c] % cols.Length]} min={bb.min.ToString("F2")} max={bb.max.ToString("F2")}"); }
                for (int k = 0; k < 3; k++) colors[idx[i + k]] = cols[ids[c] % cols.Length];
            }
            allTris.AddRange(idx);
        }
        newMesh.subMeshCount = 1; newMesh.SetTriangles(allTris, 0); newMesh.colors = colors;
        inst.sharedMesh = newMesh;
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        var mat = new Material(sh); mat.SetFloat("_Cull", 0);
        // vertex color unlit may not exist; use particles unlit
        var sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh2) { mat = new Material(sh2); mat.SetFloat("_Cull", 0); sb.AppendLine("particles unlit"); }
        inst.GetComponent<MeshRenderer>().sharedMaterials = new[] { mat };
        var camGo = new GameObject("c"); var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.2f,.2f,.2f);
        var b = inst.GetComponent<MeshRenderer>().bounds;
        cam.orthographic = true; cam.orthographicSize = b.extents.magnitude * 0.8f;
        var views = new (string, Vector3)[] { ("isoA", new Vector3(1, 0.7f, -1)), ("isoB", new Vector3(-1, 0.7f, -1)), ("isoC", new Vector3(1, 0.7f, 1)), ("isoD", new Vector3(-1, 0.7f, 1)), ("top", new Vector3(0.01f, 1, -0.3f)) };
        foreach (var vw in views) { cam.transform.position = b.center + vw.Item2.normalized * 20f; cam.transform.LookAt(b.center, Vector3.up); Shot(cam, "mc_" + vw.Item1); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb6d/mc.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
