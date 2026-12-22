using System.IO; using System.Linq; using System.Text; using System.Collections;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
using SpiralNightmares;

public static class SNGBallMirror
{
    public const string Flag = "/workspace/spiral-nightmares/_acts/mirror.flag";
    public static void Run()
    {
        File.WriteAllText(Flag, "1");
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act2_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
    }
}
[InitializeOnLoad]
public static class SNGBallMirrorHook
{
    static SNGBallMirrorHook() { EditorApplication.playModeStateChanged += s => {
        if (s != PlayModeStateChange.EnteredPlayMode || !File.Exists(SNGBallMirror.Flag)) return;
        File.Delete(SNGBallMirror.Flag);
        new GameObject("SNGBallMirrorRunner").AddComponent<SNGBallMirrorRunner>();
    }; }
}
public class SNGBallMirrorRunner : MonoBehaviour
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
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        SNActFlow.autoAdvance = false;
        for (int act = 2; act <= 4; act++)
        {
            if (act > 2) { SceneManager.LoadScene("SN_Ch1_Act" + act + "_SunkenNecropolis"); yield return null; yield return null; }
            SNActFlow.autoAdvance = false;
            yield return new WaitForSeconds(1.5f);
            var exit = FindAnyObjectByType<SNActExit>();
            var mt = FindAnyObjectByType<SNMirrorTransition>();
            var mir = FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "MagicMirror_Portal");
            var cam = Camera.main;
            var rig = cam.GetComponent<SNCameraRig>(); if (rig) rig.enabled = false;
            var cd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (cd) cd.renderPostProcessing = false;
            sb.AppendLine("act " + act + " exit=" + (exit ? "y" : "n") + " mt=" + (mt ? "y en=" + mt.enabled : "n") + " mirror=" + (mir ? mir.position.ToString("F1") : "-"));
            if (!exit || !mir) continue;
            var kids = FindObjectsByType<SNPlayerMotor>();
            Vector3 mp = mir.position;
            int i = 0;
            foreach (var k in kids)
            {
                var cc = k.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                k.transform.position = new Vector3(mp.x - 2.5f, k.transform.position.y, mp.z + (i == 0 ? -0.6f : 0.6f));
                i++;
            }
            // view the mirror from the front
            Vector3 want = mp + new Vector3(-4.5f, 2.6f, -5.5f);
            cam.transform.position = want; cam.transform.rotation = Quaternion.LookRotation(mp + Vector3.up * 1.6f - want);
            yield return new WaitForSeconds(0.5f);
            Shot("mb" + act + "_0_idle.png");
            exit.arrived.Add("Timmy_Archer"); exit.arrived.Add("Kaya_Tinkerer");
            float t0 = Time.time;
            for (int s = 1; s <= 6; s++)
            {
                yield return new WaitForSeconds(0.8f);
                cam.transform.position = want; cam.transform.rotation = Quaternion.LookRotation(mp + Vector3.up * 1.6f - want);
                yield return null;
                Shot("mb" + act + "_" + s + ".png");
                sb.AppendLine("  t=" + (Time.time - t0).ToString("F1") + " started=" + (mt ? mt.Started.ToString() : "-") + " kids=" + string.Join(",", FindObjectsByType<SNPlayerMotor>().Select(k => k.name + k.transform.position.ToString("F1") + " sc=" + k.transform.localScale.x.ToString("F2"))));
            }
        }
        File.WriteAllText(O + "mirror.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
