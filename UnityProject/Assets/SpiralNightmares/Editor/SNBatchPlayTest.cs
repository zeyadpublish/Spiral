using System.IO;
using UnityEditor;
using UnityEngine;

public static class SNBatchPlayTest
{
    const string Report = "/workspace/spiral-nightmares/Logs/PlayModeTest_Phase1.txt";
    static double start;
    public static void Run()
    {
        if (File.Exists(Report)) File.Delete(Report);
        start = EditorApplication.timeSinceStartup;
        SpiralNightmares.SNPlayModeTest.Start();
        EditorApplication.update += Tick;
    }
    static void Tick()
    {
        if (File.Exists(Report) && !EditorApplication.isPlaying)
        {
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        if (EditorApplication.timeSinceStartup - start > 400) { File.AppendAllText(Report, "TIMEOUT\n"); EditorApplication.Exit(2); }
    }
}
