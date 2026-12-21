using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB6FBow
{
    static StringBuilder sb = new StringBuilder();
    static int frames;
    static SNGB6FBow() { EditorApplication.update += Tick; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb6f/" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
    static void Tick()
    {
        if (!SessionState.GetBool("gb6fbow", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 90) return;
        try { Dump(); } catch (System.Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb6f/bow.txt", sb.ToString());
        SessionState.SetBool("gb6fbow", false);
        EditorApplication.Exit(0);
    }
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    static void Dump()
    {
        var a = GameObject.Find("Timmy_Archer");
        var k = GameObject.Find("Kaya_Tinkerer");
        sb.AppendLine("archer " + a.transform.position.ToString("F2") + " fwd " + a.transform.forward.ToString("F2"));
        sb.AppendLine("kaya " + k.transform.position.ToString("F2"));
        foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include))
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var vs = baked.vertices;
            var w = vs.Select(v => smr.transform.TransformPoint(v)).ToArray();
            Bounds b = w.Length>0 ? new Bounds(w[0], Vector3.zero) : new Bounds();
            foreach (var p in w) b.Encapsulate(p);
            sb.AppendLine($"SMR {P(smr.transform)} mesh={smr.sharedMesh?.name} root={(smr.rootBone?P(smr.rootBone):"null")} bones={smr.bones.Length} [{string.Join(",", smr.bones.Take(4).Select(x=>x?x.name:"null"))}] scale={smr.transform.lossyScale.ToString("F3")} wp={smr.transform.position.ToString("F2")} rot={smr.transform.rotation.eulerAngles.ToString("F0")} bakedWorld={b.center.ToString("F2")}+-{b.extents.ToString("F2")} rendBounds={smr.bounds.center.ToString("F2")}+-{smr.bounds.extents.ToString("F2")} meshBounds={smr.sharedMesh?.bounds.ToString()} mats={string.Join(",", smr.sharedMaterials.Select(m=>m?m.name+":"+m.shader.name:"null"))} blend={(smr.sharedMesh?smr.sharedMesh.blendShapeCount:0)} en={smr.enabled} act={smr.gameObject.activeInHierarchy}");
        }
        foreach (var t in a.GetComponentsInChildren<Transform>(true))
            if (P(t).Contains("Bow")) sb.AppendLine($"T {P(t)} lp={t.localPosition.ToString("F3")} lr={t.localRotation.eulerAngles.ToString("F1")} ls={t.localScale.ToString("F3")} comps={string.Join(",", t.GetComponents<Component>().Select(c=>c.GetType().Name))}");
        var cam = Camera.main;
        var c2 = new GameObject("c2").AddComponent<Camera>();
        c2.CopyFrom(cam);
        c2.transform.position = a.transform.position + new Vector3(0, 1.6f, -3.2f);
        c2.transform.LookAt(a.transform.position + Vector3.up * 0.9f);
        c2.fieldOfView = 45;
        Shot(c2, "front");
        c2.transform.position = a.transform.position + new Vector3(0, 1.6f, 3.2f);
        c2.transform.LookAt(a.transform.position + Vector3.up * 0.9f);
        Shot(c2, "back");
        c2.transform.position = a.transform.position + new Vector3(3.2f, 1.4f, 0f);
        c2.transform.LookAt(a.transform.position + Vector3.up * 0.9f);
        Shot(c2, "sideR");
        Shot(cam, "main");
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb6fbow", true);
        frames = 0;
        EditorApplication.EnterPlaymode();
    }
}
