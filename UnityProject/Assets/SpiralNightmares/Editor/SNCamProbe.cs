using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNCamProbe
{
    public static void Run()
    {
        File.WriteAllText(SNRecordCleanCh1.Dir + "/probe.flag", "1");
        string act = "1";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-snProbeAct") act = args[i + 1];
        File.WriteAllText(SNRecordCleanCh1.Dir + "/probe_act.txt", act);
        EditorSceneManager.OpenScene($"Assets/SpiralNightmares/Scenes/SN_Ch1_Act{act}_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
    }
}

[InitializeOnLoad]
public class SNCamProbeDriver : MonoBehaviour
{
    static SNCamProbeDriver() { EditorApplication.playModeStateChanged += OnPlay; }
    static void OnPlay(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode) return;
        if (!File.Exists(SNRecordCleanCh1.Dir + "/probe.flag")) return;
        var go = new GameObject("SNCamProbeDriver");
        DontDestroyOnLoad(go);
        go.AddComponent<SNCamProbeDriver>();
    }
    StringBuilder log = new StringBuilder();
    string act;
    string outDir;
    void L(string s) { log.AppendLine(s); File.WriteAllText(SNRecordCleanCh1.Dir + "/probe" + act + ".log", log.ToString()); }
    static string PathOf(Transform t) { string p = t.name; while (t.parent) { t = t.parent; p = t.name + "/" + p; } return p; }

    System.Collections.IEnumerator Start()
    {
        act = File.ReadAllText(SNRecordCleanCh1.Dir + "/probe_act.txt").Trim();
        outDir = SNRecordCleanCh1.Dir + "/probe" + act;
        Directory.CreateDirectory(outDir);
        yield return null; yield return null; yield return null;
        var cam = Camera.main;
        foreach (var mb in cam.GetComponents<MonoBehaviour>()) if (mb && mb.GetType().Name == "SNCameraRig") mb.enabled = false;
        var fg = cam.transform.Find("Foreground_OutOfFocus");
        if (fg) fg.gameObject.SetActive(false);
        var rt = new RenderTexture(640, 360, 24);
        var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
        var spots = File.ReadAllLines(SNRecordCleanCh1.Dir + "/probe_spots" + act + ".txt");
        float[] dxs = { 0, 3, 5, 7, 9 };
        float[] dys = { 0, 2f, 4f };
        float[] dzs = { 0 };
        foreach (var line in spots)
        {
            if (line.Trim().Length == 0) continue;
            var p = line.Split(' ');
            string nm = p[0];
            Vector3 V(int i) => new Vector3(float.Parse(p[i]), float.Parse(p[i + 1]), float.Parse(p[i + 2]));
            Vector3 cp = V(1), a = V(4), k = V(7);
            Vector3 c = (a + k) * 0.5f;
            var tiles = new List<string>();
            var desc = new List<string>();
            foreach (var dz in dzs) foreach (var dy in dys) foreach (var dx in dxs)
            {
                Vector3 pos = cp + new Vector3(dx, dy, dz);
                cam.transform.position = pos;
                cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * 0.8f - pos);
                Shot(cam, rt, tex, $"{outDir}/{nm}_dx{dx}_dy{dy}_dz{dz}.jpg");
                // blockers on rays to each child (chest)
                var bl = new HashSet<string>();
                foreach (var kid in new[] { a, k })
                {
                    Vector3 tgt = kid + Vector3.up * 0.9f;
                    Vector3 d = tgt - pos;
                    foreach (var h in Physics.RaycastAll(pos, d.normalized, d.magnitude - 0.4f, ~0, QueryTriggerInteraction.Ignore))
                        bl.Add(h.collider.transform.name);
                }
                int near = 0, tot = 0; var nn = new Dictionary<string,int>();
                for (int iy = 0; iy < 9; iy++) for (int ix = 0; ix < 16; ix++)
                {
                    tot++;
                    var ray = cam.ViewportPointToRay(new Vector3((ix + 0.5f) / 16f, (iy + 0.5f) / 9f, 0));
                    float best = 999f; string bn = null;
                    foreach (var h in Physics.RaycastAll(ray, 7.0f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        string n2 = h.collider.transform.name;
                        if (n2.StartsWith("Floor") || n2.StartsWith("Water") || n2.StartsWith("Diorama") || h.collider.transform.root.name.StartsWith("Timmy") || h.collider.transform.root.name.StartsWith("Kaya")) continue;
                        if (h.distance < best) { best = h.distance; bn = n2; }
                    }
                    if (bn != null) { near++; nn[bn] = nn.ContainsKey(bn) ? nn[bn] + 1 : 1; }
                }
                var ov = Physics.OverlapSphere(pos, 0.35f, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.root.name.StartsWith("Timmy") && !c.transform.root.name.StartsWith("Kaya")).Select(c => c.transform.name);
                desc.Add($"{nm} dx{dx} dy{dy} dz{dz} inside=[{string.Join(",", ov)}] near={near}/{tot} [{string.Join(",", nn.Select(kv => kv.Key + ":" + kv.Value))}]");
            }
            foreach (var s in desc) L(s);
        }
        L("probe done");
        File.Delete(SNRecordCleanCh1.Dir + "/probe.flag");
        EditorApplication.Exit(0);
    }
    void Shot(Camera cam, RenderTexture rt, Texture2D tex, string path)
    {
        var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); tex.Apply();
        cam.targetTexture = prev; RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToJPG(85));
    }
}
