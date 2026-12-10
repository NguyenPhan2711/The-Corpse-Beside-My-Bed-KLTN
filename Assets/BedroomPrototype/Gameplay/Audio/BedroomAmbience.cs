using System;
using System.Linq;
using UnityEngine;

// Room sound for mornings and nights: looping layers that crossfade when the phase changes, plus random one-shots
// (thunder on Night 3, house creaks from the hallway). When any monster's warning starts, the ambience ducks for a moment.
// House creaks never play while a threat is running, within `quietAroundThreats` seconds after one, or when a threat
// could start within that time, so they are never mistaken for the Ears monster in the hallway.
public sealed class BedroomAmbience : MonoBehaviour
{
    [Serializable] public sealed class Layer
    {
        public string name; public AudioSource source; public AudioClip clip; [Range(0, 1)] public float volume = .3f;
        public bool morning, night1, night2, night3;
        public bool PlaysIn(int night) => night == 0 ? morning : night == 1 ? night1 : night == 2 ? night2 : night3;
    }
    [Serializable] public sealed class RandomSound
    {
        public string name; public AudioSource source; public AudioClip[] clips = new AudioClip[0]; [Range(0, 1)] public float volume = .3f;
        [Tooltip("Seconds between plays (random in this range).")] public Vector2 interval = new Vector2(45, 120);
        public bool night1, night2, night3;
        [Tooltip("House creaks: keep clear of every monster cue (see Quiet Around Threats).")] public bool avoidThreats;
        public bool PlaysIn(int night) => night == 1 ? night1 : night == 2 ? night2 : night == 3 && night3;
        [NonSerialized] public float nextAt = -1; [NonSerialized] public int played;
    }

    public BedroomPhaseController phases;
    public Layer[] layers = new Layer[0];
    public RandomSound[] randoms = new RandomSound[0];
    [Min(.01f)] public float crossfadeSeconds = 2;
    [Header("Duck when a monster cue starts")]
    public float duckDecibels = -6; [Min(0)] public float duckSeconds = 3; [Min(.01f)] public float duckFadeSeconds = .25f;
    [Header("House creaks")]
    [Min(0)] public float quietAroundThreats = 20; [Min(.5f)] public float retrySeconds = 3;

    public float Duck { get; private set; } = 1;
    public bool ThreatCueActive { get; private set; }
    public float LastThreatCueTime { get; private set; } = -999;
    public int ThreatCueStarts { get; private set; }
    // 0 = morning (or menus/ending), 1..3 = that night.
    public int Night { get; private set; }
    public int Played(string name) => randoms.Where(r => r.name == name).Sum(r => r.played);
    public float Volume(string name) { var l = layers.FirstOrDefault(x => x.name == name); return l != null && l.source && l.source.isPlaying ? l.source.volume : 0; }

    float duckUntil = -1; int lastNight = -1; bool[] wasActive = new bool[4];

    void Start()
    {
        foreach (var l in layers) if (l.source) { l.source.playOnAwake = false; l.source.loop = true; l.source.clip = l.clip; l.source.volume = 0; GameAudio.Route(l.source, GameAudio.Channel.Ambience); }
        foreach (var r in randoms) if (r.source) { r.source.playOnAwake = false; r.source.loop = false; GameAudio.Route(r.source, GameAudio.Channel.Ambience); }
    }

    void Update()
    {
        if (!phases) return;
        Night = CurrentNight();
        if (Night != lastNight) { foreach (var r in randoms) r.nextAt = Time.time + UnityEngine.Random.Range(r.interval.x, r.interval.y); lastNight = Night; }
        WatchThreats();
        Duck = Mathf.MoveTowards(Duck, Time.time < duckUntil ? Mathf.Pow(10, duckDecibels / 20) : 1, Time.deltaTime / duckFadeSeconds);
        foreach (var l in layers) Fade(l);
        foreach (var r in randoms) Tick(r);
    }

    int CurrentNight()
    {
        var s = phases.State; bool night = s == BedroomPhase.NightIntroduction || s == BedroomPhase.NightGameplay || s == BedroomPhase.NightWon || s == BedroomPhase.NightLost;
        return night && !phases.EndingActive ? Mathf.Clamp(phases.tasks.CurrentDay, 1, 3) : 0;
    }

    void Fade(Layer l)
    {
        if (!l.source || !l.clip) return;
        float target = l.PlaysIn(Night) ? l.volume * Duck : 0, step = Mathf.Max(l.volume, .01f) * Time.deltaTime / crossfadeSeconds;
        if (target > 0 && !l.source.isPlaying) { l.source.clip = l.clip; l.source.volume = 0; l.source.time = UnityEngine.Random.Range(0, l.clip.length * .9f); l.source.Play(); }
        if (!l.source.isPlaying) return;
        // The duck follows at once; the phase crossfade takes crossfadeSeconds.
        l.source.volume = target < l.source.volume && Time.time < duckUntil && target > 0 ? target : Mathf.MoveTowards(l.source.volume, target, step);
        if (target <= 0 && l.source.volume <= 0) l.source.Stop();
    }

    // A monster leaving Dormant is the start of its warning cue.
    void WatchThreats()
    {
        var d = phases.corpse ? phases.corpse.director : null; if (!d) return;
        bool[] now = { d.door && d.door.State != DoorMonsterState.Dormant, d.window && d.window.State != WindowMonsterState.Dormant, d.underBed && d.underBed.State != UnderBedState.Dormant, phases.corpse.State != CorpseEncounterState.Dormant };
        bool any = false;
        for (int i = 0; i < now.Length; i++) { if (now[i] && !wasActive[i] && Night > 0) { duckUntil = Time.time + duckSeconds; ThreatCueStarts++; } any |= now[i]; wasActive[i] = now[i]; }
        ThreatCueActive = any; if (any) LastThreatCueTime = Time.time;
    }

    void Tick(RandomSound r)
    {
        if (!r.source || r.clips.Length == 0 || !r.PlaysIn(Night) || phases.State != BedroomPhase.NightGameplay || Time.time < r.nextAt) return;
        var clip = r.clips[UnityEngine.Random.Range(0, r.clips.Length)]; if (!clip) return;
        if (r.avoidThreats && !QuietEnough(clip.length)) { r.nextAt = Time.time + retrySeconds; return; }
        r.source.PlayOneShot(clip, r.volume); r.played++;
        r.nextAt = Time.time + clip.length + UnityEngine.Random.Range(r.interval.x, r.interval.y);
    }

    // No cue now, none in the last quietAroundThreats seconds, and none can start before then either.
    public bool QuietEnough(float length = 0)
    {
        var d = phases.corpse ? phases.corpse.director : null;
        if (ThreatCueActive || Time.time - LastThreatCueTime < quietAroundThreats) return false;
        if (d && d.door && d.door.State != DoorMonsterState.Dormant) return false;
        return !d || d.NextThreatIn() >= quietAroundThreats + length;
    }
}
