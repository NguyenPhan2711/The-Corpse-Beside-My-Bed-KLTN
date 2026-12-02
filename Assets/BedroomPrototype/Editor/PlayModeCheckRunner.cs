using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Editor-only helper: starts one Play-mode check suite and writes its report to Development/Checks/<Suite>.txt.
// Call from a one-line editor command while in Play mode, e.g. PlayModeCheckRunner.Run("DoorPlayModeChecks"),
// or queue several with RunAll("A,B,C"): each runs in its own fresh Play session (enter, run, exit, next).
// It never touches the suites' settings (for example the night-introduction skip flag); it only reads them.
[InitializeOnLoad]
public static class PlayModeCheckRunner
{
    const string QueueKey = "PlayModeCheckRunner.Queue";
    static PlayModeCheckRunner() { EditorApplication.playModeStateChanged += OnPlayModeChanged; }
    public static string RunAll(string commaSeparatedSuites)
    {
        SessionState.SetString(QueueKey, commaSeparatedSuites);
        System.IO.Directory.CreateDirectory(OutputFolder); System.IO.File.Delete(OutputFolder + "RUN_ALL_DONE.txt");
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; else EditorApplication.isPlaying = true;
        return "queued " + commaSeparatedSuites;
    }
    static string[] Queue => SessionState.GetString(QueueKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        var queue = Queue; if (queue.Length == 0) return;
        if (change == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => { var result = Run(queue[0].Trim()); if (!result.StartsWith("started")) { Debug.LogWarning("[PlayModeCheckRunner] " + result); Advance(); } };
        else if (change == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }
    static void Advance()
    {
        var rest = Queue.Skip(1).ToArray(); SessionState.SetString(QueueKey, string.Join(",", rest));
        if (rest.Length == 0) { SessionState.EraseString(QueueKey); System.IO.File.WriteAllText(OutputFolder + "RUN_ALL_DONE.txt", DateTime.Now.ToString("s")); }
        EditorApplication.isPlaying = false;
    }
    const string OutputFolder = "Development/Checks/";
    const double TimeoutSeconds = 900;
    static Component suite;
    static string suiteName;
    static double started;

    public static string Run(string suiteTypeName)
    {
        if (!EditorApplication.isPlaying) return "not playing";
        var type = Type.GetType(suiteTypeName + ", Assembly-CSharp");
        if (type == null || !typeof(MonoBehaviour).IsAssignableFrom(type)) return "unknown suite " + suiteTypeName;
        var intro = UnityEngine.Object.FindAnyObjectByType<NightIntroductionController>();
        if (intro && intro.debugAutoSkipAllIntroductions) return "intro skip already on before the suite started";
        System.IO.Directory.CreateDirectory(OutputFolder);
        System.IO.File.Delete(OutputFolder + suiteTypeName + ".txt");
        Application.runInBackground = true;
        suiteName = suiteTypeName;
        suite = new GameObject("Check runner - " + suiteTypeName).AddComponent(type);
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
        return "started " + suiteTypeName;
    }

    static void Poll()
    {
        if (!EditorApplication.isPlaying) { Finish("play mode ended"); return; }
        if (!suite) { Finish("suite destroyed"); return; }
        if (new SerializedObject(suite).FindProperty("report.finished").boolValue) { Finish("done"); return; }
        if (EditorApplication.timeSinceStartup - started > TimeoutSeconds) Finish("TIMEOUT");
    }

    static void Finish(string status)
    {
        EditorApplication.update -= Poll;
        var sb = new StringBuilder();
        sb.AppendLine("status=" + status + " seconds=" + (EditorApplication.timeSinceStartup - started).ToString("F0"));
        var phases = UnityEngine.Object.FindAnyObjectByType<BedroomPhaseController>();
        var intro = UnityEngine.Object.FindAnyObjectByType<NightIntroductionController>();
        if (phases) sb.AppendLine("phase at end: state=" + phases.State + " day=" + phases.tasks.CurrentDay + " | intro auto-skip after suite=" + (intro && intro.debugAutoSkipAllIntroductions));
        if (suite)
        {
            var report = new SerializedObject(suite).FindProperty("report");
            sb.AppendLine("finished=" + report.FindPropertyRelative("finished").boolValue + " passed=" + report.FindPropertyRelative("passed").boolValue);
            var error = report.FindPropertyRelative("error");
            if (error != null && !string.IsNullOrEmpty(error.stringValue)) sb.AppendLine("error: " + error.stringValue.Split('\n')[0]);
            var it = report.Copy(); var end = report.GetEndProperty(); it.NextVisible(true);
            while (!SerializedProperty.EqualContents(it, end))
            {
                if (it.isArray && it.propertyType == SerializedPropertyType.Generic && it.arrayElementType == "string" && it.name != "diagnostics")
                {
                    sb.AppendLine(it.name + " (" + it.arraySize + "):");
                    for (int i = 0; i < it.arraySize; i++) sb.AppendLine("  " + it.GetArrayElementAtIndex(i).stringValue);
                }
                if (!it.NextVisible(false)) break;
            }
        }
        System.IO.File.WriteAllText(OutputFolder + suiteName + ".txt", sb.ToString(), new UTF8Encoding(false));
        var queue = Queue; if (queue.Length > 0 && queue[0].Trim() == suiteName) Advance();
    }

    static void Tick() { if (EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate(); }
}
