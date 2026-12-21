// Phase 0 bootstrap: configure MCP for Unity to use the local HTTP server on 127.0.0.1:8080
// and auto-start the editor bridge on load. Batch entry point: McpBridgeBootstrap.Configure
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class McpBridgeBootstrap
{
    static McpBridgeBootstrap()
    {
        Apply();
    }

    public static void Configure()
    {
        Apply();
        Debug.Log("[McpBridgeBootstrap] Configured MCP for Unity HTTP bridge prefs.");
    }

    static void Apply()
    {
        EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
        EditorPrefs.SetString("MCPForUnity.HttpTransportScope", "local");
        EditorPrefs.SetString("MCPForUnity.HttpUrl", "http://127.0.0.1:8080");
        EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
        EditorPrefs.SetBool("MCPForUnity.SetupCompleted", true);
    }
}
