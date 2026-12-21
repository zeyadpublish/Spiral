using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class SNGB6Probe
{
    static SNGB6Probe() { EditorApplication.update += Tick; }
    static int frames;
    static void Tick()
    {
        if (!SessionState.GetBool("gb6probe", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 30) return;
        var sb = new StringBuilder();
        var a = GameObject.Find("Timmy_Archer");
        sb.AppendLine("archer " + a.transform.position.ToString("F2") + " fwd " + a.transform.forward.ToString("F2"));
        foreach (var t in a.GetComponentsInChildren<Transform>(true))
            if (t.name == "Held_Bow" || t.name == "BowBackSocket")
            {
                sb.AppendLine(t.name + " parent=" + t.parent.name + " pos=" + t.position.ToString("F3") + " rot=" + t.rotation.eulerAngles.ToString("F1") + " lossy=" + t.lossyScale.ToString("F3"));
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    sb.AppendLine("  renderer " + r.name + " " + r.GetType().Name + " en=" + r.enabled + " bounds=" + r.bounds.ToString("F2"));
                    var smr = r as SkinnedMeshRenderer;
                    if (smr) { sb.AppendLine("   rootBone=" + (smr.rootBone ? smr.rootBone.name + "@" + smr.rootBone.position.ToString("F2") : "null") + " bones=" + string.Join(",", smr.bones.Select(b => b ? b.name + "@" + b.position.ToString("F2") + "<" + (b.parent ? b.parent.name : "") : "null"))); sb.AppendLine("   localBounds=" + smr.localBounds + " mesh=" + smr.sharedMesh.name + " meshBounds=" + smr.sharedMesh.bounds); }
                }
                foreach (var c2 in t.GetComponentsInChildren<Transform>(true)) sb.AppendLine("   node " + c2.name + " " + c2.position.ToString("F2"));
            }
        var chest = a.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Chest);
        sb.AppendLine("chest " + chest.position.ToString("F2"));
        foreach (var r in a.GetComponentsInChildren<Renderer>()) sb.AppendLine("archer renderer " + r.name + " " + r.bounds.ToString("F2"));
        var bowR = a.GetComponentsInChildren<Renderer>().First(x => x.name == "Held_Bow");
        sb.AppendLine("bow mat shader=" + bowR.sharedMaterial.shader.name + " color=" + (bowR.sharedMaterial.HasProperty("_BaseColor") ? bowR.sharedMaterial.GetColor("_BaseColor").ToString() : "") + " layer=" + bowR.gameObject.layer);
        var cam = Camera.main;
        var rt = new RenderTexture(960, 720, 24); cam.targetTexture = rt;
        Vector3 c = a.transform.position + Vector3.up * 0.9f;
        var views = new (string, Vector3)[] { ("back", -a.transform.forward), ("side", a.transform.right), ("cam", (cam.transform.position - c).normalized), ("front", a.transform.forward) };
        var savedPos = cam.transform.position; var savedRot = cam.transform.rotation;
        foreach (var v in views)
        {
            cam.transform.position = c + v.Item2 * 2.6f + Vector3.up * 0.6f;
            cam.transform.LookAt(c);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply();
            File.WriteAllBytes("/workspace/spiral-nightmares/_gb6/bowview_" + v.Item1 + ".png", tex.EncodeToPNG());
        }
        bowR.enabled = false;
        foreach (var v in views)
        {
            cam.transform.position = c + v.Item2 * 2.6f + Vector3.up * 0.6f;
            cam.transform.LookAt(c);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply();
            File.WriteAllBytes("/workspace/spiral-nightmares/_gb6/nobow_" + v.Item1 + ".png", tex.EncodeToPNG());
        }
        bowR.enabled = true;
        sb.AppendLine("cam pos " + savedPos.ToString("F2"));
        cam.targetTexture = null;
        File.WriteAllText("/workspace/spiral-nightmares/_gb6/probe_play.txt", sb.ToString());
        SessionState.SetBool("gb6probe", false);
        EditorApplication.Exit(0);
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb6probe", true);
        EditorApplication.EnterPlaymode();
    }
}
