using System.IO;
using UnityEditor;
using UnityEngine;

// Editor-only: Tools/Bedroom/Run checks from queue file. Reads a comma-separated list of check suites from
// Development/Checks/queue.txt and runs them one after another (PlayModeCheckRunner.RunAll). Each suite writes
// Development/Checks/<Suite>.txt; RUN_ALL_DONE.txt appears when the queue is finished.
public static class CheckQueueMenu
{
    const string QueueFile = "Development/Checks/queue.txt";
    [MenuItem("Tools/Bedroom/Run checks from queue file")]
    static void Run()
    {
        if (!File.Exists(QueueFile)) { Debug.LogWarning("[Checks] No " + QueueFile); return; }
        var suites = File.ReadAllText(QueueFile).Replace("\r", "").Replace("\n", ",").Trim(',', ' ');
        Debug.Log("[Checks] " + PlayModeCheckRunner.RunAll(suites));
    }
    // Between suites the runner waits for an editor tick to enter Play mode again; in the background that tick can
    // take a long time. This enters Play mode at once when suites are still queued.
    [MenuItem("Tools/Bedroom/Continue check queue")]
    static void Continue()
    {
        var queue = SessionState.GetString("PlayModeCheckRunner.Queue", "");
        if (queue.Length == 0) { Debug.Log("[Checks] queue empty"); return; }
        Debug.Log("[Checks] continuing: " + queue);
        if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
    }
}
