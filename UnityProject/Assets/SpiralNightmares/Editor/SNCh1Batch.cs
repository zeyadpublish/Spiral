using UnityEditor;
public static class SNCh1Batch
{
    public static void Import() { SNCh1Import.Run(); EditorApplication.Exit(0); }
    public static void Build() { SNCh1Act1Builder.Build(); EditorApplication.Exit(0); }
    static double testStart;
    public static void Test()
    {
        testStart = EditorApplication.timeSinceStartup;
        EditorApplication.update += Watchdog;
        SNCh1BatchPlayTest.Run();
    }
    static void Watchdog()
    {
        if (EditorApplication.timeSinceStartup - testStart > 420)
        {
            System.IO.File.AppendAllText("/workspace/spiral-nightmares/Logs/PlayModeTest_Ch1_Act1.txt", "TIMEOUT watchdog");
            EditorApplication.Exit(2);
        }
    }
    public static void Shots() { SNCh1Shots.Run(); }
    public static void Probe() { SNCh1Probe.Run(); }
    public static void Phase1Test() { SNBatchPlayTest.Run(); }
}
