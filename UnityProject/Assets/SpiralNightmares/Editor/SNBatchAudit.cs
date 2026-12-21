using UnityEditor;
public static class SNBatchAudit
{
    public static void Run()
    {
        EditorApplication.ExecuteMenuItem("Spiral Nightmares/Phase1/Run PlaytimeAuditor");
        EditorApplication.Exit(0);
    }
}
