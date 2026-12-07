using TMPro;
using UnityEngine;

// The phone on the floor (Props_Clutter/Phone_Floor). It is scenery until the ending makes it ring: short bursts of
// vibration (shake and buzz), a lit screen with the caller, and [E] Answer the phone.
public sealed class EndingPhone : MonoBehaviour, IInteractable
{
    public EndingController ending;
    [Tooltip("The phone model that shakes.")] public Transform phone;
    [Tooltip("Trigger the player aims at. On only while it rings.")] public Collider trigger;
    [Tooltip("Lit screen, shown only while it rings.")] public GameObject screen;
    public TMP_Text screenText; public Light glow; [Min(0)] public float glowIntensity = .5f;
    [Header("Vibration")]
    [Min(.05f)] public float buzzSeconds = 1.1f; [Min(0)] public float pauseSeconds = .8f;
    [Tooltip("Metres and degrees.")] public float shakeDistance = .006f, shakeDegrees = 5; [Min(1)] public float shakesPerSecond = 24;
    [Tooltip("Looping buzz, heard during each burst. Optional.")] public AudioClip buzzLoop; [Range(0, 1)] public float buzzVolume = .7f;

    public bool IsRinging { get; private set; }
    public bool Vibrating { get; private set; }
    Vector3 restPosition; Quaternion restRotation; float clock, nextShake; AudioSource buzzSource;

    void Awake() { restPosition = phone.localPosition; restRotation = phone.localRotation; Show(false); }
    void OnDisable() { StopRinging(); }

    public void StartRinging()
    {
        if (IsRinging) return;
        IsRinging = true; clock = nextShake = 0; Show(true);
        if (!buzzLoop) return;
        if (!buzzSource) { buzzSource = gameObject.AddComponent<AudioSource>(); buzzSource.playOnAwake = false; buzzSource.spatialBlend = 1; buzzSource.minDistance = .8f; buzzSource.maxDistance = 8; }
        buzzSource.clip = buzzLoop; buzzSource.loop = true; buzzSource.volume = 0; buzzSource.Play();
    }
    public void StopRinging()
    {
        if (!IsRinging) return;
        IsRinging = Vibrating = false; Show(false); if (buzzSource) buzzSource.Stop();
        phone.localPosition = restPosition; phone.localRotation = restRotation;
    }
    void Show(bool on) { if (trigger) trigger.enabled = on; if (screen) screen.SetActive(on); if (glow) { glow.enabled = on; glow.intensity = glowIntensity; } }

    void Update()
    {
        if (!IsRinging || GamePause.IsPaused) return;
        clock += Time.deltaTime; Vibrating = Mathf.Repeat(clock, buzzSeconds + pauseSeconds) < buzzSeconds;
        if (screenText) screenText.text = GameText.UI("phone.calling");
        if (glow) glow.intensity = glowIntensity * (Vibrating ? 1 : .5f);
        if (buzzSource) buzzSource.volume = Vibrating ? buzzVolume : 0;
        if (!Vibrating) { phone.localPosition = restPosition; phone.localRotation = restRotation; return; }
        if (clock < nextShake) return;
        nextShake = clock + 1 / shakesPerSecond;
        var slide = Random.insideUnitCircle * shakeDistance;
        phone.localPosition = restPosition + new Vector3(slide.x, 0, slide.y); phone.localRotation = restRotation * Quaternion.Euler(0, Random.Range(-shakeDegrees, shakeDegrees), 0);
    }

    public string GetPrompt(PlayerInteractor actor) => IsRinging ? GameText.UI("prompt.answerPhone") : "";
    public bool CanInteract(PlayerInteractor actor) => IsRinging && !ending.phases.IsTransitioning && !ending.phases.ui.ModalOpen;
    public void Interact(PlayerInteractor actor) { if (CanInteract(actor)) ending.AnswerPhone(); }
}
