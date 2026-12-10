using UnityEngine;
using UnityEngine.Serialization;

// Keeps the night room dark but lets each threat read from the bed.
// - Moonlight: one cold spot outside the window, on for the whole night (intro, gameplay, won, lost) and off in the mornings,
//   crossfading with the ambience. It falls through the window as a patch on the floor beside the bed, where the under-bed
//   monster (Mouth) stands up, and backlights the window monster (Eyes). It never follows a monster.
// The others come on with their monster and fade out when it leaves:
// - Door (Ears): a warm hallway light behind the open door (a clear silhouette in the gap) and a faint warm rim on the head.
// - Corpse (Night 3): a soft fill on its face while it reaches for the player.
// The window monster's eyes and the under-bed monster's teeth glow on their own (emissive materials).
public sealed class NightThreatLights : MonoBehaviour
{
    [System.Serializable] public sealed class Glow
    {
        public Light light; [Min(0)] public float intensity = 1;
        [HideInInspector] public float amount;
        public void Fade(float target, float fadeIn, float fadeOut, float dt)
        {
            if (!light) return;
            amount = Mathf.MoveTowards(amount, target, dt / Mathf.Max(.01f, target > amount ? fadeIn : fadeOut));
            light.intensity = intensity * Mathf.SmoothStep(0, 1, amount); bool on = light.intensity > .001f; if (light.enabled != on) light.enabled = on;
        }
    }
    public BedroomEncounterDirector director;
    public Glow doorHallway = new Glow { intensity = 2.4f }, doorRim = new Glow { intensity = .8f };
    [FormerlySerializedAs("windowMoon")] public Glow moonlight = new Glow { intensity = 90 };
    [Tooltip("Moonlight fade in and out between morning and night (same as the ambience crossfade).")] [Min(.01f)] public float moonFadeSeconds = 2;
    public Glow corpseFace = new Glow { intensity = .6f };
    [Tooltip("The corpse's fill stays just in front of its face, which turns toward the player as it reaches.")] [Min(0)] public float corpseLightDistance = .3f;
    [Min(.01f)] public float fadeInSeconds = .6f, fadeOutSeconds = 1.5f;

    void Awake() { foreach (var g in All) if (g.light) { g.light.intensity = 0; g.light.enabled = false; } }
    Glow[] All => new[] { doorHallway, doorRim, moonlight, corpseFace };
    public float MoonAmount => moonlight.amount;

    void Update()
    {
        if (GamePause.IsPaused || !director) return;
        var p = director.phases; bool night = p.IsNightPhase || p.State == BedroomPhase.NightLost; float dt = Time.unscaledDeltaTime;
        bool moonNight = (night || p.State == BedroomPhase.NightWon) && !p.EndingActive; moonlight.Fade(moonNight ? 1 : 0, moonFadeSeconds, moonFadeSeconds, dt);
        var door = director.door.State; float doorOpen = night && (door == DoorMonsterState.DoorOpening || door == DoorMonsterState.Listening || door == DoorMonsterState.Attack || (door == DoorMonsterState.Retreat && director.door.StateElapsed < director.door.Config.retreatDuration * .5f)) ? 1 : 0;
        doorHallway.Fade(doorOpen, fadeInSeconds, fadeOutSeconds, dt); doorRim.Fade(doorOpen, fadeInSeconds, fadeOutSeconds, dt);
        var c = director.corpse.State; corpseFace.Fade(night && c != CorpseEncounterState.Dormant && c != CorpseEncounterState.Retreat ? 1 : 0, fadeInSeconds, fadeOutSeconds, dt);
        if (corpseFace.light && corpseFace.light.enabled) { var head = director.corpse.head.position; corpseFace.light.transform.position = head + (director.phases.view.transform.position - head).normalized * corpseLightDistance + Vector3.up * .08f; }
    }
}
