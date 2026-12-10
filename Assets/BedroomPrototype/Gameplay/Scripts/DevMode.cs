using System;
using UnityEngine;

// Developer mode: the one switch for everything a player must never see (debug overlays, state texts, blocked-action
// reasons, the day counter, the intro skip and the debug shortcuts). It can only be on in the Unity Editor or a
// Development Build; in a release build Enabled is always false and the F1 key does nothing.
public static class DevMode
{
    public static bool Allowed => Application.isEditor || Debug.isDebugBuild;
    static bool enabled;
    public static bool Enabled
    {
        get => Allowed && enabled;
        set { bool next = Allowed && value; if (next == enabled) return; enabled = next; Changed?.Invoke(next); }
    }
    public static event Action<bool> Changed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { enabled = false; Changed = null; }
}
