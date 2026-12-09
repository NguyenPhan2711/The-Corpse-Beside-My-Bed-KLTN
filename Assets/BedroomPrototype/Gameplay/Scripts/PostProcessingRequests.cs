using System.Collections.Generic;

// Post-processing on the game camera is off unless something needs it (breath vignette, brightness, the Day 3 unease
// vignette). Each of them registers here; BreathFeedback switches the camera's post-processing from the total.
public static class PostProcessingRequests
{
    static readonly HashSet<object> owners = new HashSet<object>();
    public static bool Any => owners.Count > 0;
    public static void Set(object owner, bool needed) { if (needed) owners.Add(owner); else owners.Remove(owner); }
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { owners.Clear(); }
}
