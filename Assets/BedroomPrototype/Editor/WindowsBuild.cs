using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only: makes a release Windows (x64) build of the scenes enabled in Build Settings.
// Menu: Tools/Bedroom/Build Windows. Output: Builds/Windows/<productName>.exe (Builds/ is git-ignored).
// Builds the Addressables content first (Localization tables live there), then the player,
// and writes a short report to Development/Build/LastBuild.txt.
public static class WindowsBuild
{
    const string OutputDir = "Builds/Windows";
    const string ReportPath = "Development/Build/LastBuild.txt";

    [MenuItem("Tools/Bedroom/Build Windows")]
    static void BuildFromMenu() => Build();

    [MenuItem("Tools/Bedroom/Run Windows Build")]
    static void RunBuild()
    {
        var exe = Path.GetFullPath(Path.Combine(OutputDir, PlayerSettings.productName + ".exe"));
        if (!File.Exists(exe)) { Debug.LogWarning("[WindowsBuild] No build at " + exe); return; }
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true });
    }

    public static void Build()
    {
        var log = new StringBuilder();
        log.AppendLine("Started: " + DateTime.Now.ToString("s"));
        try
        {
            var dirty = Enumerable.Range(0, EditorSceneManager.sceneCount)
                .Select(EditorSceneManager.GetSceneAt).Where(s => s.isDirty).Select(s => s.path).ToArray();
            if (dirty.Length > 0) log.AppendLine("Note: unsaved changes in open scenes were NOT included: " + string.Join(", ", dirty));

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            log.AppendLine("Scenes: " + string.Join(", ", scenes));

            // Addressables content (called by reflection so this file compiles even without the package).
            var settingsType = Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettings, Unity.Addressables.Editor");
            var buildContent = settingsType?.GetMethod("BuildPlayerContent", Type.EmptyTypes);
            if (buildContent != null) { buildContent.Invoke(null, null); log.AppendLine("Addressables content: built"); }
            else log.AppendLine("Addressables content: package not found, skipped");

            Directory.CreateDirectory(OutputDir);
            var exe = Path.Combine(OutputDir, PlayerSettings.productName + ".exe");
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            log.AppendLine("Result: " + s.result);
            log.AppendLine("Output: " + Path.GetFullPath(exe));
            log.AppendLine("Build time: " + s.totalTime);
            log.AppendLine("Errors: " + s.totalErrors + ", warnings: " + s.totalWarnings);
            if (s.result == BuildResult.Succeeded && Directory.Exists(OutputDir))
            {
                long bytes = new DirectoryInfo(OutputDir).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
                log.AppendLine($"Folder size: {bytes / 1048576.0:F1} MB ({bytes} bytes)");
            }
            foreach (var step in report.steps)
                foreach (var m in step.messages.Where(m => m.type == LogType.Error || m.type == LogType.Exception))
                    log.AppendLine("ERROR [" + step.name + "]: " + m.content);
        }
        catch (Exception e) { log.AppendLine("EXCEPTION: " + e); }
        log.AppendLine("Finished: " + DateTime.Now.ToString("s"));
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, log.ToString());
        Debug.Log("[WindowsBuild]\n" + log);
    }
}
