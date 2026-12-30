using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Transport.Transports;
using UnityEditor;
using UnityEngine;

// Keep this project on local stdio without changing other Unity projects.
internal static class GrandFightMcp
{
    [InitializeOnLoadMethod]
    static void Initialize()
    {
        if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;
        EditorConfigurationCache.Instance.PinStdioForSession();
        EditorApplication.delayCall += Connect;
    }

    [MenuItem("Astral Surge/MCP/Connect local bridge")]
    static void Connect()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Connect;
            return;
        }
        if (!StdioBridgeHost.IsRunning && EditorConfigurationCache.Instance.UseHttpTransport == false)
            StdioBridgeHost.StartAutoConnect();
    }
}
