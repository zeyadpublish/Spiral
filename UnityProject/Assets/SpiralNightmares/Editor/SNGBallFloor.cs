using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System;
public static class SNGBallFloor
{
    static string O = "/workspace/spiral-nightmares/_acts/";
    static void Shot(Camera cam, string name)
    {
        var rt = new RenderTexture(960, 540, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
        File.WriteAllBytes(O + name, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = old;
        UnityEngine.Object.DestroyImmediate(rt);
    }
    public static void Run()
    {
        var sb = new StringBuilder();
        bool save = File.Exists(O + "floorfix.save");
        foreach (char ac in "234")
        {
            var sc = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
            var cam = Camera.main; if (!cam) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            var cd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (cd) cd.renderPostProcessing = false;
            var waters = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).Where(r => r.name.StartsWith("Water_")).ToList();
            sb.AppendLine("A" + ac + " water=" + waters.Count + " active=" + waters.Count(w => w.gameObject.activeSelf));
            // room centers from markers
            var marks = UnityEngine.Object.FindObjectsByType<SpiralNightmares.SNRoomMarker>(FindObjectsInactive.Include).OrderBy(m => m.roomIndex).ToList();
            Action<string> shots = (tag) => {
                foreach (var m in marks)
                {
                    Vector3 c = m.transform.position;
                    Vector3 wp = new Vector3(c.x, 0f, c.z) + new Vector3(-3.2f, 4.0f, -9.0f); if (wp.z < -8.3f) wp.z = -8.3f;
                    cam.transform.position = wp; cam.transform.rotation = Quaternion.LookRotation(new Vector3(c.x, 0.8f, c.z) - wp);
                    Shot(cam, tag + ac + "_r" + m.roomIndex + ".png");
                }
            };
            shots("g");
            foreach (var w in waters) w.gameObject.SetActive(false);
            shots("h");
            if (save) { EditorSceneManager.MarkSceneDirty(sc); sb.AppendLine("saved=" + EditorSceneManager.SaveScene(sc)); }
        }
        File.WriteAllText(O + "floor2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
