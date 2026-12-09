using UnityEngine;

// Keeps the night room dark but lets each threat read from the bed while it is there. Every light here comes on with
// its monster and fades out when it leaves:
// - Door (Ears): a warm hallway light behind the open door (a clear silhouette in the gap) and a faint warm rim on the head.
// - Window (Eyes): cold moonlight behind the window that backlights it (its eyes glow on their own, see the eye objects).
// - Under the bed (Mouth): a low cold light at the bed edge that grows as it crawls out.
// - Corpse (Night 3): a soft fill on its face while it reaches for the player.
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
    public Glow windowMoon = new Glow { intensity = 2.5f };
    public Glow bedEdge = new Glow { intensity = 1.1f };
    public Glow corpseFace = new Glow { intensity = .6f };
    [Tooltip("The bed-edge light stays low, between the under-bed monster's head and the player.")] public Transform bedHead; [Min(0)] public float bedLightHeight = .45f, bedLightTowardPlayer = .5f;
    [Tooltip("The corpse's fill stays just in front of its face, which turns toward the player as it reaches.")] [Min(0)] public float corpseLightDistance = .3f;
    [Min(.01f)] public float fadeInSeconds = .6f, fadeOutSeconds = 1.5f;

    void Awake() { foreach (var g in All) if (g.light) { g.light.intensity = 0; g.light.enabled = false; } }
    Glow[] All => new[] { doorHallway, doorRim, windowMoon, bedEdge, corpseFace };

    void Update()
    {
        if (GamePause.IsPaused || !director) return;
        bool night = director.phases.IsNightPhase || director.phases.State == BedroomPhase.NightLost; float dt = Time.unscaledDeltaTime;
        var door = director.door.State; float doorOpen = night && (door == DoorMonsterState.DoorOpening || door == DoorMonsterState.Listening || door == DoorMonsterState.Attack || (door == DoorMonsterState.Retreat && director.door.StateElapsed < director.door.Config.retreatDuration * .5f)) ? 1 : 0;
        doorHallway.Fade(doorOpen, fadeInSeconds, fadeOutSeconds, dt); doorRim.Fade(doorOpen, fadeInSeconds, fadeOutSeconds, dt);
        var w = director.window; windowMoon.Fade(night && w.visual.gameObject.activeSelf && w.State != WindowMonsterState.Dormant ? 1 : 0, fadeInSeconds, fadeOutSeconds, dt);
        var u = director.underBed; float crawl = !night ? 0 : u.State == UnderBedState.Emerging ? Mathf.Clamp01(u.StateElapsed / Mathf.Max(.1f, u.CurrentConfig.emergingDuration)) : u.State == UnderBedState.FullyExposed || u.State == UnderBedState.PlayerHiding || u.State == UnderBedState.Attack ? 1 : u.State == UnderBedState.Retreat ? .5f : 0;
        bedEdge.amount = Mathf.Min(bedEdge.amount, Mathf.Max(crawl, bedEdge.amount - dt / fadeOutSeconds)); bedEdge.Fade(crawl, .05f, fadeOutSeconds, dt); // follows the crawl, then fades
        if (bedHead && bedEdge.light && bedEdge.light.enabled) { var toPlayer = Vector3.ProjectOnPlane(director.phases.view.transform.position - bedHead.position, Vector3.up).normalized; var at = bedHead.position + toPlayer * bedLightTowardPlayer; bedEdge.light.transform.position = new Vector3(at.x, bedLightHeight, at.z); }
        var c = director.corpse.State; corpseFace.Fade(night && c != CorpseEncounterState.Dormant && c != CorpseEncounterState.Retreat ? 1 : 0, fadeInSeconds, fadeOutSeconds, dt);
        if (corpseFace.light && corpseFace.light.enabled) { var head = director.corpse.head.position; corpseFace.light.transform.position = head + (director.phases.view.transform.position - head).normalized * corpseLightDistance + Vector3.up * .08f; }
    }
}
