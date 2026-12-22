using System.IO; using System.Linq; using System.Text; using System.Collections;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
using SpiralNightmares;

public static class SNGBallPlay
{
    public const string Flag = "/workspace/spiral-nightmares/_acts/play.flag";
    public static void Run()
    {
        File.WriteAllText(Flag, "1");
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act2_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
    }
}
[InitializeOnLoad]
public static class SNGBallPlayHook
{
    static SNGBallPlayHook() { EditorApplication.playModeStateChanged += s => {
        if (s != PlayModeStateChange.EnteredPlayMode || !File.Exists(SNGBallPlay.Flag)) return;
        File.Delete(SNGBallPlay.Flag);
        new GameObject("SNGBallPlayRunner").AddComponent<SNGBallPlayRunner>();
    }; }
}
public class SNGBallPlayRunner : MonoBehaviour
{
    StringBuilder sb = new StringBuilder();
    string O = "/workspace/spiral-nightmares/_acts/";
    public void Shot(string name)
    {
        var cam = Camera.main; if (!cam) cam = FindAnyObjectByType<Camera>();
        var rt = new RenderTexture(960, 540, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        DestroyImmediate(rt);
        var a = GameObject.Find("Timmy_Archer");
        sb.AppendLine(name + " cam=" + cam.transform.position.ToString("F2") + " rot=" + cam.transform.eulerAngles.ToString("F1") + " archer=" + (a ? a.transform.position.ToString("F2") : "-"));
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        { var cm = Camera.main; var cd = cm ? cm.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null; if (cd) cd.renderPostProcessing = false; }
        SNActFlow.autoAdvance = false;
        for (int act = 2; act <= 4; act++)
        {
            if (act > 2) { SceneManager.LoadScene("SN_Ch1_Act" + act + "_SunkenNecropolis"); yield return null; yield return null; }
            SNActFlow.autoAdvance = false;
            { var cm = Camera.main; var cd = cm ? cm.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null; if (cd) cd.renderPostProcessing = false; }
            yield return new WaitForSeconds(2.0f);
            {
                var cS = Camera.main;
                var rg = cS.GetComponent<SNCameraRig>(); if (rg) rg.enabled = false;
                var aa = GameObject.Find("Timmy_Archer"); var kk = GameObject.Find("Kaya_Tinkerer");
                Vector3 cc = (aa.transform.position + kk.transform.position) * 0.5f;
                Vector3 want = cc + new Vector3(-3.2f, 4.0f, -9.0f); if (want.z < -8.3f) want.z = -8.3f;
                cS.transform.position = want;
                cS.transform.rotation = Quaternion.LookRotation(cc + Vector3.up * 0.8f - want);
                yield return null;
            }
            Shot("y" + act + "_start.png");
            var camS = Camera.main;
            for (float vx = 0.7f; vx <= 0.97f; vx += 0.09f) for (float vy = 0.2f; vy <= 0.9f; vy += 0.2f)
            {
                var ray = camS.ViewportPointToRay(new Vector3(vx, vy, 0));
                var hits = Physics.RaycastAll(ray, 200f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance);
                sb.AppendLine("  RAY " + vx.ToString("F2") + "," + vy.ToString("F2") + ": " + string.Join(" | ", hits.Take(3).Select(h => h.collider.name + "@" + h.distance.ToString("F1")).ToArray()));
            }
            foreach (var rr in FindObjectsByType<Renderer>())
            {
                var vp = camS.WorldToViewportPoint(rr.bounds.center);
                if (vp.z > 0 && vp.x > 0.65f && vp.x < 1.1f && rr.bounds.extents.magnitude > 0.5f)
                {
                    string path = rr.name; var pp = rr.transform.parent; while (pp) { path = pp.name + "/" + path; pp = pp.parent; }
                    sb.AppendLine("  RIGHT " + path + " vp=" + vp.ToString("F2") + " b=" + rr.bounds + " mats=" + string.Join(",", rr.sharedMaterials.Select(m => m ? m.name + "[" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "NOTEX") + " " + m.shader.name + "]" : "null").ToArray()));
                }
            }
            foreach (var rr in FindObjectsByType<Renderer>())
            {
                float d = Vector3.Distance(rr.bounds.ClosestPoint(camS.transform.position), camS.transform.position);
                if (d < 14f)
                {
                    string path = rr.name; var pp = rr.transform.parent; while (pp) { path = pp.name + "/" + path; pp = pp.parent; }
                    sb.AppendLine("  NEARCAM " + path + " d=" + d.ToString("F1") + " b=" + rr.bounds + " en=" + rr.enabled + " mats=" + string.Join(",", rr.sharedMaterials.Select(m => m ? m.name + "[" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "NOTEX") + " " + m.shader.name + "]" : "null").ToArray()));
                }
            }
            // also canvases
            foreach (var cv in FindObjectsByType<Canvas>()) sb.AppendLine("  CANVAS " + cv.name + " mode=" + cv.renderMode + " active=" + cv.gameObject.activeInHierarchy);
            var archer = GameObject.Find("Timmy_Archer");
            // check lights
            var lights = FindObjectsByType<Light>();
            sb.AppendLine("act " + act + " lights=" + lights.Length + " enabled=" + lights.Count(l => l.enabled && l.gameObject.activeInHierarchy) + " ambient=" + RenderSettings.ambientLight);
            // displacement: props whose bottom is well above floor or sunk
            int n = 0;
            foreach (var r in FindObjectsByType<Renderer>())
            {
                if (!r.enabled) continue;
                string path = r.transform.name; var p = r.transform.parent; while (p) { path = p.name + "/" + path; p = p.parent; }
                if (path.Contains("VoidBackdrop") || path.Contains("Timmy") || path.Contains("Kaya") || path.Contains("Terrain") || path.Contains("Wall") || path.Contains("Floor") || path.Contains("Water")) continue;
                var b = r.bounds;
                if (b.size.y < 0.05f) continue;
                float bottom = b.min.y;
                if (bottom > 0.35f && bottom < 6f && !path.Contains("Hang") && !path.Contains("Lantern") && !path.Contains("Upper") && !path.Contains("Lever")) { sb.AppendLine("  FLOAT? " + path + " bottom=" + bottom.ToString("F2") + " c=" + b.center.ToString("F1")); n++; }
                if (bottom < -0.35f && b.max.y > -0.2f) { sb.AppendLine("  SUNK? " + path + " bottom=" + bottom.ToString("F2") + " top=" + b.max.y.ToString("F2") + " c=" + b.center.ToString("F1")); n++; }
            }
            sb.AppendLine("act " + act + " suspects=" + n);
            // walk snapshots: move camera target along by teleporting? no, just capture rooms via markers
            var rooms = SNRoomMarker.All.OrderBy(r => r.roomIndex).ToList();
            var cam2 = Camera.main; if (!cam2) cam2 = FindAnyObjectByType<Camera>();
            var rig0 = cam2.GetComponent<SNCameraRig>(); if (rig0) rig0.enabled = false;
            foreach (var rm in rooms)
            {
                if (rm.roomIndex == 1) continue;
                var rb = rm.GetComponent<Collider>();
                Vector3 c = rm.transform.position;
                var rs = rm.GetComponentsInChildren<Renderer>();
                // place children? just move camera
                var cd2 = cam2.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (cd2) cd2.renderPostProcessing = false;
                Vector3 off = new Vector3(-3.2f, 4.0f, -9.0f);
                Vector3 wp = new Vector3(c.x, 0f, c.z) + off; if (wp.z < -8.3f) wp.z = -8.3f;
                cam2.transform.position = wp;
                cam2.transform.rotation = Quaternion.LookRotation(new Vector3(c.x, 0.8f, c.z) - wp);
                yield return null;
                Shot("y" + act + "_room" + rm.roomIndex + "_" + rm.name + ".png");
            }
        }
        File.WriteAllText(O + "play.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
