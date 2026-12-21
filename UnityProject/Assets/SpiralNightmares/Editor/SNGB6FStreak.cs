using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB6FStreak
{
    static StringBuilder sb = new StringBuilder();
    static int frames, stage, wait;
    static SNGB6FStreak() { EditorApplication.update += Tick; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb6f/" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    static void Tick()
    {
        if (!SessionState.GetBool("gb6fstreak", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        try {
        var a = GameObject.Find("Timmy_Archer");
        var k = GameObject.Find("Kaya_Tinkerer");
        if (stage == 0)
        {
            if (frames == 90)
            {
                foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include))
                    if (smr.sharedMesh && smr.sharedMesh.blendShapeCount > 0)
                        for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++) sb.AppendLine($"blend {P(smr.transform)} {smr.sharedMesh.GetBlendShapeName(i)} w={smr.GetBlendShapeWeight(i)}");
            }
            if (k && k.transform.position.x > 53.4f && a.transform.position.x > 55.3f) { stage = 1; wait = 0; }
            if (frames > 3000) { sb.AppendLine("timeout"); Finish(); }
            return;
        }
        wait++;
        if (wait == 75)
        {
            var cam = Camera.main;
            sb.AppendLine($"frame {frames} archer={a.transform.position.ToString("F2")} fwd={a.transform.forward.ToString("F2")} kaya={k.transform.position.ToString("F2")} kf={k.transform.forward.ToString("F2")} cam={cam.transform.position.ToString("F2")} camrot={cam.transform.rotation.eulerAngles.ToString("F0")}");
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include))
            {
                var baked = new Mesh(); smr.BakeMesh(baked, true);
                var w = baked.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
                Bounds b = w.Length > 0 ? new Bounds(w[0], Vector3.zero) : new Bounds();
                foreach (var p in w) b.Encapsulate(p);
                sb.AppendLine($"SMR {P(smr.transform)} baked={b.center.ToString("F2")}+-{b.extents.ToString("F2")} en={smr.enabled}");
            }
            // renderers near kaya
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if ((r.bounds.center - k.transform.position - Vector3.up).magnitude < 2.5f)
                    sb.AppendLine($"near {P(r.transform)} {r.GetType().Name} c={r.bounds.center.ToString("F2")} e={r.bounds.extents.ToString("F2")} en={r.enabled} act={r.gameObject.activeInHierarchy} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}");
            }
            foreach (var ps in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include)) sb.AppendLine("PS " + P(ps.transform));
            foreach (var lr in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Include)) sb.AppendLine("LR " + P(lr.transform));
            Shot(cam, "st_base");
            var bow = a.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name == "Held_Bow");
            if (bow) { bow.enabled = false; Shot(cam, "st_nobow"); bow.enabled = true; }
            var kb = k.GetComponentsInChildren<Renderer>(true);
            foreach (var r in kb) r.enabled = false; Shot(cam, "st_nokaya"); foreach (var r in kb) r.enabled = true;
            var tb = a.GetComponentsInChildren<Renderer>(true);
            foreach (var r in tb) r.enabled = false; Shot(cam, "st_notimmy"); foreach (var r in tb) r.enabled = true;
            // side view
            var c2 = new GameObject("c2").AddComponent<Camera>(); c2.CopyFrom(cam);
            c2.transform.position = a.transform.position + new Vector3(-3f, 1.5f, -0.5f); c2.transform.LookAt(a.transform.position + Vector3.up); c2.fieldOfView = 45;
            Shot(c2, "st_side");
            Finish();
        }
        } catch (System.Exception e) { sb.AppendLine("ERR " + e); Finish(); }
    }
    static void Finish()
    {
        File.WriteAllText("/workspace/spiral-nightmares/_gb6f/streak.txt", sb.ToString());
        SessionState.SetBool("gb6fstreak", false);
        EditorApplication.Exit(0);
    }
    public static void Run()
    {
        File.WriteAllText(SNRecordCleanCh1.Flag, "gb6fprobe");
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb6fstreak", true);
        frames = 0; stage = 0;
        EditorApplication.EnterPlaymode();
    }
}
