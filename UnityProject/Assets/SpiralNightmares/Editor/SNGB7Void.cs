using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB7Void
{
    static StringBuilder sb = new StringBuilder();
    static int frames, stage, wait;
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb7/" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
    [InitializeOnLoadMethod] static void Init() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!SessionState.GetBool("gb7void", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        try {
            var mt = Object.FindAnyObjectByType<SpiralNightmares.SNMirrorTransition>();
            if (stage == 0) { if (mt && mt.Started) { stage = 1; wait = 0; } if (frames > 6000) Finish(); return; }
            wait++;
            if (wait == 80)
            {
                var cam = Camera.main;
                sb.AppendLine("cam " + cam.transform.position.ToString("F2") + " rot " + cam.transform.rotation.eulerAngles.ToString("F1") + " clear " + cam.clearFlags + " bg " + cam.backgroundColor);
                Shot(cam, "void_base");
                foreach (var px in new[]{ new Vector2(1150, 650), new Vector2(1000, 600), new Vector2(1200, 450), new Vector2(1240, 300), new Vector2(900, 680), new Vector2(1100, 200)})
                {
                    var ray = cam.ScreenPointToRay(new Vector3(px.x, px.y, 0));
                    var hits = Physics.RaycastAll(ray, 300f).OrderBy(h => h.distance).ToArray();
                    sb.AppendLine($"px {px} hits: " + string.Join(" ; ", hits.Take(4).Select(h => P(h.transform) + "@" + h.distance.ToString("F1") + " " + h.point.ToString("F1"))));
                }
                // list renderers east of x=119 with their layer and enabled
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                    if (r.bounds.min.x > 119f && r.bounds.max.z > -9f && r.bounds.min.z < 12f)
                        sb.AppendLine($"east {P(r.transform)} en={r.enabled} act={r.gameObject.activeInHierarchy} layer={r.gameObject.layer} b={r.bounds.min.ToString("F1")}..{r.bounds.max.ToString("F1")} shadow={r.shadowCastingMode}");
                sb.AppendLine("cullmask " + cam.cullingMask);
                var bd = GameObject.Find("VoidBackdrop_OutsideSet");
                var rends = bd.GetComponentsInChildren<Renderer>();
                foreach (var r in rends) r.enabled = false;
                Shot(cam, "void_nobackdrop");
                foreach (var r in rends) r.enabled = true;
                foreach (var r in rends) foreach (var m in r.materials) { if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); if (m.HasProperty("_BaseColor")) { var c=m.GetColor("_BaseColor"); m.SetColor("_BaseColor", new Color(Mathf.Min(1,c.r*2.2f),Mathf.Min(1,c.g*2.2f),Mathf.Min(1,c.b*2.2f),c.a)); } }
                Shot(cam, "void_bright2sided");
                Finish();
            }
        } catch (System.Exception e) { sb.AppendLine("ERR " + e); Finish(); }
    }
    static void Finish()
    {
        File.WriteAllText("/workspace/spiral-nightmares/_gb7/void.txt", sb.ToString());
        SessionState.SetBool("gb7void", false);
        EditorApplication.Exit(0);
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb7void", true);
        SessionState.SetString("SNCleanTag", "gb7voidprobe");
        Directory.CreateDirectory("/workspace/spiral-nightmares/_rec_ch1/frames_gb7voidprobe");
        frames = 0; stage = 0;
        EditorApplication.EnterPlaymode();
    }
}
