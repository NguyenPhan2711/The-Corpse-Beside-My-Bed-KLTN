using UnityEditor;
using UnityEngine;

// Measures how long entering Play mode takes (from pressing Play to the first Play-mode frame) and logs it.
// The start time is kept in SessionState so it survives a domain reload.
[InitializeOnLoad]
public static class PlayModeTimer
{
    const string StartKey = "PlayModeTimer.Start";
    public static float LastSeconds => SessionState.GetFloat("PlayModeTimer.Last", -1);
    static PlayModeTimer() { EditorApplication.playModeStateChanged += OnChange; }
    static void OnChange(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingEditMode) SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup);
        else if (change == PlayModeStateChange.EnteredPlayMode)
        {
            float start = SessionState.GetFloat(StartKey, -1); if (start < 0) return;
            float seconds = (float)EditorApplication.timeSinceStartup - start;
            SessionState.SetFloat("PlayModeTimer.Last", seconds); SessionState.EraseFloat(StartKey);
            Debug.Log($"[PlayModeTimer] Entering Play mode took {seconds:F2} s (domain reload {(EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0 ? "off" : "on")})");
        }
    }
}
