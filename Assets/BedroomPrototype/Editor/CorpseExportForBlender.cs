using UnityEditor;
using UnityEngine;

// Tools > Bedroom Prototype > Export Corpse Rig For Blender: plays Night 1 and Night 3 (CorpseExportProbe) and writes
// Bedroom_Corpse.json and Bedroom_Corpse_Pose.obj/.mtl to Art/Environment/BedroomExport/. Files only, no scene changes.
public static class CorpseExportForBlender
{
    [MenuItem("Tools/Bedroom Prototype/Export Corpse Rig For Blender")]
    public static void Export()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Export Corpse Rig For Blender: leave Play mode first; it runs its own night sessions."); return; }
        Debug.Log("Export Corpse Rig For Blender: " + PlayModeCheckRunner.RunAll("CorpseExportProbe") + " (results in Development/Checks/CorpseExportProbe.txt)");
    }
}
