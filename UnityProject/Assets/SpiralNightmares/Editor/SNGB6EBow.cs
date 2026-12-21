using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB6EBow
{
    static StringBuilder sb = new StringBuilder();
    static int frames;
    static SNGB6EBow() { EditorApplication.update += Tick; }
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes("/workspace/spiral-nightmares/_gb6e/" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
    static void Tick()
    {
        if (!SessionState.GetBool("gb6ebow", false)) return;
        if (!EditorApplication.isPlaying) return;
        frames++;
        if (frames < 60) return;
        try { Dump(); } catch (System.Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb6e/bow.txt", sb.ToString());
        SessionState.SetBool("gb6ebow", false);
        EditorApplication.Exit(0);
    }
    static void Dump()
    {
        var a = GameObject.Find("Timmy_Archer");
        sb.AppendLine("archer pos " + a.transform.position.ToString("F2") + " fwd " + a.transform.forward.ToString("F2") + " scale " + a.transform.lossyScale);
        Transform bow = null;
        foreach (var t in a.GetComponentsInChildren<Transform>(true))
        {
            string p = ""; var q = t; while (q && q != a.transform) { p = q.name + "/" + p; q = q.parent; }
            if (p.Contains("Held_Bow") || p.Contains("BowBack"))
            {
                if (t.name == "Held_Bow") bow = t;
                var rs = t.GetComponents<Renderer>();
                sb.AppendLine($"{p} lp={t.localPosition.ToString("F3")} lr={t.localRotation.eulerAngles.ToString("F1")} ls={t.localScale.ToString("F3")} wp={t.position.ToString("F2")} active={t.gameObject.activeInHierarchy} rend={(rs.Length > 0 ? rs[0].GetType().Name + " en=" + rs[0].enabled + " b=" + rs[0].bounds.ToString() : "-")}");
                foreach (var smr in t.GetComponents<SkinnedMeshRenderer>()) sb.AppendLine("   smr rootBone=" + (smr.rootBone ? smr.rootBone.name : "null") + " bones=" + string.Join(",", smr.bones.Select(b => b ? b.name : "null")));
            }
        }
        var anim = a.GetComponentInChildren<Animator>();
        var chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest);
        sb.AppendLine("chest " + chest.position.ToString("F2") + " hips " + anim.GetBoneTransform(HumanBodyBones.Hips).position.ToString("F2") + " head " + anim.GetBoneTransform(HumanBodyBones.Head).position.ToString("F2"));
        var cam = Camera.main;
        Shot(cam, "bow_main");
        // close camera behind the archer
        var c2 = new GameObject("c2").AddComponent<Camera>();
        c2.CopyFrom(cam);
        var f = a.transform.forward;
        c2.transform.position = chest.position - f * 2.2f + Vector3.up * 0.6f - a.transform.right * 0.8f;
        c2.transform.LookAt(chest.position);
        c2.fieldOfView = 40;
        Shot(c2, "bow_back_on");
        var br = bow.GetComponentsInChildren<Renderer>();
        foreach (var r in br) r.enabled = false;
        Shot(c2, "bow_back_off");
        Shot(cam, "bow_main_off");
        foreach (var r in br) r.enabled = true;
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        SessionState.SetBool("gb6ebow", true);
        frames = 0;
        EditorApplication.EnterPlaymode();
    }
}
