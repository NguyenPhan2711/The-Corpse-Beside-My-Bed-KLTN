using System.Collections;
using UnityEngine;

// Pause state for the bedroom scene. Pausing stops scaled time and all audio. Systems that deliberately run on
// unscaled time (camera moves, fades, dialogue typing, intro waits) use UnscaledDeltaTime / UnscaledTime /
// WaitRealtime from here instead, so they stop while paused too.
public static class GamePause
{
    public static bool IsPaused { get; private set; }
    // True while a pause menu is active in the scene; it then owns Escape wherever no other system uses it.
    public static bool MenuHandlesEscape { get; set; }
    static float pausedAt, pausedTotal, savedTimeScale = 1;

    // Unscaled clock that does not advance while paused.
    public static float UnscaledTime => Time.unscaledTime - pausedTotal - (IsPaused ? Time.unscaledTime - pausedAt : 0);
    public static float UnscaledDeltaTime => IsPaused ? 0 : Time.unscaledDeltaTime;

    public static void Pause()
    {
        if (IsPaused) return;
        IsPaused = true; pausedAt = Time.unscaledTime; savedTimeScale = Time.timeScale > 0 ? Time.timeScale : 1;
        Time.timeScale = 0; AudioListener.pause = true;
    }
    public static void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false; pausedTotal += Time.unscaledTime - pausedAt;
        Time.timeScale = savedTimeScale; AudioListener.pause = false;
    }
    // Real-time wait that stands still while the game is paused.
    public static IEnumerator WaitRealtime(float seconds) { float t = 0; while (t < seconds) { t += UnscaledDeltaTime; yield return null; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { IsPaused = false; MenuHandlesEscape = false; pausedTotal = 0; pausedAt = 0; savedTimeScale = 1; }
}
