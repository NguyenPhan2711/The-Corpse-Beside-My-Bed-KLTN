using UnityEngine;

// Main menu > Chapters (demo): the chosen chapter, handed from the main menu to the bedroom scene. The bedroom's
// BedroomPhaseController takes it one frame after the scene starts and jumps there (StartChapter). Day 1 is the normal
// start, so it sets nothing.
public static class ChapterSelect
{
    public struct Chapter { public int day; public bool night; public override string ToString() => (night ? "Night " : "Day ") + day; }
    static Chapter? pending;
    public static bool HasPending => pending.HasValue;
    public static void Request(int day, bool night)
    {
        day = Mathf.Clamp(day, 1, 3);
        pending = day == 1 && !night ? (Chapter?)null : new Chapter { day = day, night = night };
    }
    public static bool TryTake(out Chapter chapter)
    {
        chapter = pending ?? default; bool had = pending.HasValue; pending = null; return had;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { pending = null; }
}
