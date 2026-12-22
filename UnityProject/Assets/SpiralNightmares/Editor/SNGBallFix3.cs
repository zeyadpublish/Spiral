using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
using SpiralNightmares;
public static class SNGBallFix3
{
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (char ac in "234")
        {
            var sc = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act" + ac + "_SunkenNecropolis.unity");
            int fg = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name == "Foreground_OutOfFocus"))
                if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); fg++; }
            var exit = Object.FindAnyObjectByType<SNActExit>();
            var mt = Object.FindAnyObjectByType<SNMirrorTransition>();
            string added = "exists";
            if (!mt && exit)
            {
                mt = exit.gameObject.AddComponent<SNMirrorTransition>();
                mt.exit = exit;
                var m = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "MagicMirror_Portal");
                mt.mirror = m;
                mt.glowTime = 0.8f; mt.drawTime = 2.6f; mt.fadeTime = 1.2f;
                added = "added mirror=" + (m ? m.name + "@" + m.position.ToString("F1") : "none") + " on " + exit.gameObject.name;
            }
            sb.AppendLine("A" + ac + " hidForeground=" + fg + " mirrorTransition=" + added + " exit=" + (exit ? exit.gameObject.name : "none"));
            EditorSceneManager.MarkSceneDirty(sc);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(sc));
        }
        File.WriteAllText("/workspace/spiral-nightmares/_acts/fix3.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
