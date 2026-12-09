using UnityEditor;
using UnityEngine;

// Tools > Bedroom Prototype > Export Room For Blender: plays Night 1 (RoomExportProbe) and writes the room, monster references,
// anchors and matching screenshots to Art/Environment/BedroomExport/ and Development/Export/. Files only, no scene changes.
public static class RoomExportForBlender
{
    [MenuItem("Tools/Bedroom Prototype/Export Room For Blender")]
    public static void Export()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Export Room For Blender: leave Play mode first; it runs its own Night 1 session."); return; }
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Thesis 1080p");
        Debug.Log("Export Room For Blender: " + PlayModeCheckRunner.RunAll("RoomExportProbe") + " (results in Development/Checks/RoomExportProbe.txt)");
    }
}
