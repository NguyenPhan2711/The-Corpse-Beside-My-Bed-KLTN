using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// What holding your breath (R) feels like. Always on: it is feedback, not a hint, so it ignores the Hints setting.
// It only reads HoldBreathController, so it follows R wherever it is used (door listening phase included) and never
// changes the breath rules.
// - A dark vignette closes in slowly and the image loses some colour (post-processing on the view camera, switched on
//   only while the effect shows so the room looks exactly as before otherwise).
// - The room sound is muffled (low-pass on the listed ambient/music sources; the monsters stay clear to listen for).
// - A heartbeat that gets louder and faster as the air runs out; inhale on press, soft exhale on release, a gasp and a
//   short white flash when the air runs out. Clips are optional.
// - A small air bar under the crosshair: appears on R, drains while holding (white, red in the last 30%), refills while
//   recovering, then fades out.
public sealed class BreathFeedback : MonoBehaviour
{
    public HoldBreathController breath;
    [Tooltip("Camera that gets the vignette and desaturation.")] public Camera view;
    [Tooltip("The pixel HUD canvas (PixelCanvas); the air bar and the flash are built in it.")] public RectTransform hud;
    [Tooltip("Ambient / music sources to muffle while holding.")] public AudioSource[] roomSounds = new AudioSource[0];
    [Header("Audio (optional)")] public AudioClip heartbeat; public AudioClip inhale, exhale, gasp;
    [Tooltip("Heartbeat once the air is low (below Fast Below). Empty: the calm one, pitched up.")] public AudioClip heartbeatFast; [Range(0, 1)] public float fastBelow = .3f;
    [Range(0, 1)] public float inhaleVolume = .45f, exhaleVolume = .3f, gaspVolume = .9f;
    [Tooltip("Inhale and exhale share one source: starting one fades the other out over this long first.")] [Min(0)] public float breathFadeSeconds = .04f;
    [Tooltip("R pressed again this soon after the last breath sound plays nothing (no stutter when spamming R).")] [Min(0)] public float breathRepeatGuard = .15f;
    [Header("Look")]
    [Range(0, 1)] public float maxVignette = .55f;
    [Range(-100, 0)] public float maxSaturation = -45;
    [Tooltip("Seconds for the effect to close in completely while holding.")] [Min(.1f)] public float closeInSeconds = 3.5f;
    [Min(.05f)] public float releaseSeconds = .8f, flashSeconds = .35f, barFadeSeconds = .5f;
    [Range(0, 1)] public float flashAlpha = .55f;
    [Header("Sound")]
    [Min(10)] public float muffledCutoff = 900;
    [Range(0, 1)] public float heartbeatQuiet = .2f, heartbeatLoud = 1;
    [Min(.1f)] public float heartbeatSlowPitch = .9f, heartbeatFastPitch = 1.7f;
    [Range(0, 1)] public float redShare = .3f;
    [Tooltip("Air bar size in reference pixels and its distance below the crosshair.")] public Vector2 barSize = new Vector2(48, 6); public float barOffset = 16;

    public float Amount { get; private set; }
    public float BarAlpha => barGroup ? barGroup.alpha : 0;
    public float BarFill => barFill ? barFill.rectTransform.sizeDelta.x / Mathf.Max(1, barSize.x - 2) : 0;
    public bool BarRed => barFill && barFill.color == PixelUi.Alert;
    public float FlashAlpha => flash ? flash.color.a : 0;
    public float Cutoff => filters.Count > 0 && filters[0] ? filters[0].cutoffFrequency : 22000;
    public bool PostProcessingOn => cameraData && cameraData.renderPostProcessing;
    public int Inhales { get; private set; }
    public int Exhales { get; private set; }
    public int Gasps { get; private set; }
    // Breath sounds actually started (inhale or exhale) and the most at once on the breath source (always 1).
    public int BreathSoundsPlayed { get; private set; }
    public AudioSource BreathSource => breathSource;

    Volume volume; VolumeProfile profile; UniversalAdditionalCameraData cameraData; bool postBefore;
    AudioSource oneShots, heart, breathSource; AudioClip pendingClip; float pendingVolume, fadeLeft, lastBreathSound = -10, breathVolume; readonly List<AudioLowPassFilter> filters = new List<AudioLowPassFilter>();
    CanvasGroup barGroup; Image barFill, flash; bool wasHolding; float flashTime = -1;

    void Awake()
    {
        if (!view && breath && breath.phases) view = breath.phases.view;
        if (view) { cameraData = view.GetComponent<UniversalAdditionalCameraData>(); if (cameraData) postBefore = cameraData.renderPostProcessing; }

        profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.hideFlags = HideFlags.DontSave;
        var vignette = profile.Add<Vignette>(true); vignette.color.Override(Color.black); vignette.intensity.Override(maxVignette); vignette.smoothness.Override(.45f);
        profile.Add<ColorAdjustments>(true).saturation.Override(maxSaturation);
        var go = new GameObject("Breath feedback volume"); go.transform.SetParent(transform, false);
        volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 100; volume.sharedProfile = profile; volume.weight = 0;

        oneShots = GameAudio.NewSource(gameObject);
        heart = GameAudio.NewSource(gameObject, GameAudio.Channel.Sfx, true);
        breathSource = GameAudio.NewSource(gameObject);
        foreach (var source in roomSounds) if (source) { var f = source.GetComponent<AudioLowPassFilter>(); if (!f) f = source.gameObject.AddComponent<AudioLowPassFilter>(); f.cutoffFrequency = 22000; filters.Add(f); }
        BuildHud();
    }
    void OnEnable() { if (breath) breath.Gasped += OnGasp; }
    void OnDisable() { if (breath) breath.Gasped -= OnGasp; Apply(0); }
    void OnDestroy() { if (profile) Destroy(profile); }

    void BuildHud()
    {
        if (!hud) return;
        // Air bar: black frame (it doubles as the outline) and a fill inside it.
        var frame = PixelUi.Place(hud, "Air bar", new Vector2(.5f, .5f), new Vector2(0, -barOffset), barSize, Color.black);
        barGroup = frame.gameObject.AddComponent<CanvasGroup>(); barGroup.alpha = 0; barGroup.blocksRaycasts = false; barGroup.interactable = false;
        var fill = PixelUi.Place(frame, "Air", new Vector2(0, .5f), new Vector2(1, 0), new Vector2(barSize.x - 2, barSize.y - 2), PixelUi.TextColor);
        barFill = fill.GetComponent<Image>();
        var flashRect = PixelUi.Stretch(hud, "Gasp flash", new Color(1, 1, 1, 0)); flash = flashRect.GetComponent<Image>();
    }

    void OnGasp()
    {
        Gasps++; flashTime = 0; pendingClip = null; if (breathSource.isPlaying) fadeLeft = breathFadeSeconds; // the gasp cuts the breath short
        if (gasp) oneShots.PlayOneShot(gasp, gaspVolume);
    }

    void Update()
    {
        if (GamePause.IsPaused || !breath) return;
        float dt = Time.deltaTime, capacity = Mathf.Clamp01(breath.Capacity), spent = 1 - capacity;
        bool holding = breath.IsHolding;
        if (holding && !wasHolding) { Inhales++; Breathe(inhale, inhaleVolume); }
        if (!holding && wasHolding && !breath.IsGasping) { Exhales++; Breathe(exhale, exhaleVolume); }
        wasHolding = holding;
        UpdateBreathSource(dt);

        // Closes in slowly while holding (deeper as the air runs out), lets go quickly.
        float target = holding ? Mathf.Lerp(.35f, 1, spent) : 0;
        Amount = Mathf.MoveTowards(Amount, target, dt / (target > Amount ? closeInSeconds : releaseSeconds));
        Apply(Amount);

        // Heartbeat: louder and faster as the air runs out; fades with the effect.
        if (heartbeat)
        {
            float loud = Amount * Mathf.Lerp(heartbeatQuiet, heartbeatLoud, spent);
            var clip = heartbeatFast && capacity < fastBelow ? heartbeatFast : heartbeat; // calm, then fast when the air runs low
            if (heart.clip != clip) { heart.clip = clip; if (loud > .01f) heart.Play(); }
            heart.volume = loud; heart.pitch = Mathf.Lerp(heartbeatSlowPitch, heartbeatFastPitch, spent);
            if (loud > .01f && !heart.isPlaying) heart.Play(); else if (loud <= .01f && heart.isPlaying) heart.Stop();
        }

        // Air bar: visible while holding or refilling, fades out once full.
        if (barGroup)
        {
            bool show = holding || capacity < .999f;
            barGroup.alpha = Mathf.MoveTowards(barGroup.alpha, show ? 1 : 0, show ? 1 : dt / barFadeSeconds);
            float width = Mathf.Round((barSize.x - 2) * capacity);
            barFill.rectTransform.sizeDelta = new Vector2(width, barSize.y - 2);
            barFill.color = capacity <= redShare ? PixelUi.Alert : PixelUi.TextColor;
        }
        if (flash)
        {
            if (flashTime >= 0) { flashTime += dt; float a = flashAlpha * Mathf.Clamp01(1 - flashTime / flashSeconds); flash.color = new Color(1, 1, 1, a); if (flashTime >= flashSeconds) flashTime = -1; }
            else if (flash.color.a != 0) flash.color = new Color(1, 1, 1, 0);
        }
    }

    // One breath sound at a time: a new one fades the playing one out (breathFadeSeconds) and then starts.
    // Within breathRepeatGuard of the last breath sound nothing plays, so spamming R never stutters.
    void Breathe(AudioClip clip, float volume)
    {
        if (!clip || Time.unscaledTime - lastBreathSound < breathRepeatGuard) return;
        lastBreathSound = Time.unscaledTime; BreathSoundsPlayed++;
        if (breathSource.isPlaying && breathFadeSeconds > 0) { pendingClip = clip; pendingVolume = volume; fadeLeft = breathFadeSeconds; }
        else StartBreath(clip, volume);
    }
    void StartBreath(AudioClip clip, float volume) { breathSource.Stop(); breathSource.clip = clip; breathSource.volume = breathVolume = volume; breathSource.Play(); }
    void UpdateBreathSource(float dt)
    {
        if (fadeLeft <= 0) return;
        fadeLeft -= dt; breathSource.volume = breathVolume * Mathf.Clamp01(fadeLeft / Mathf.Max(.001f, breathFadeSeconds));
        if (fadeLeft > 0) return;
        breathSource.Stop(); if (pendingClip) StartBreath(pendingClip, pendingVolume); pendingClip = null;
    }

    void Apply(float amount)
    {
        if (volume) volume.weight = amount;
        if (cameraData) cameraData.renderPostProcessing = postBefore || amount > .001f || PostProcessingRequests.Any;
        float cutoff = Mathf.Lerp(22000, muffledCutoff, amount);
        foreach (var f in filters) if (f) f.cutoffFrequency = cutoff;
    }
}
