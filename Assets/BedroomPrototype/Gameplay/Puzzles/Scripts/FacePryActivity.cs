using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Day 3 morning: after The Truth's talks the player takes the metal ruler from the desk, sits on the bed and pries the
// twelve glass pieces off the corpse's face. Hold LMB on a piece and move the mouse back and forth to loosen it. Moving too
// fast fills Unease (heartbeat, vignette, a shaking view); when it is full nothing loosens until the player breathes
// (hold R). There is no fail state. The last piece leaves the bare face, the thoughts, and The Truth's last line.
// Text comes from the Morning and GameUI tables; objectives and prompts follow the Hints setting.
public sealed class FacePryActivity : MonoBehaviour
{
    public enum Step { Waiting, Intro, FindTool, HaveTool, Prying, Reveal, Done }
    public BedroomPhaseController phases;
    public CorpseGlassReveal glass;
    [Tooltip("The ruler lying on the desk.")] public GameObject rulerOnDesk;
    [Tooltip("The ruler held during the close-up.")] public Transform rulerInHand;
    [Tooltip("Camera pose of the close-up over the corpse's face.")] public Transform closeUp;
    [Tooltip("Tiny5 pixel font (PixelFontBuilder).")] public TMP_FontAsset font;
    public int day = 3; public string objectiveId = "pry";
    [Header("Prying")]
    [Tooltip("Seconds of steady back-and-forth a piece needs, from the first to the last piece (each piece picks one in between).")] public Vector2 secondsPerPiece = new Vector2(2, 4);
    [Tooltip("Mouse speed in screen heights per second. Slower than the first loosens nothing, faster than the second fills Unease.")] public Vector2 steadySpeed = new Vector2(.12f, 1.4f);
    [Min(0)] public float uneasePerExtraSpeed = .45f, uneaseCalmPerSecond = .08f, breathePerSecond = .55f;
    [Tooltip("Thoughts after these pieces (1-based), Morning table.")] public int[] thoughtAfter = { 1, 4, 8 }; public string[] thoughtKeys = { "d3.pry.first", "d3.pry.quiet", "d3.pry.jaw" };
    [Min(0)] public float holdOnBareFace = 1.5f;
    [Header("Feedback (empty clips are skipped)")]
    public AudioClip heartbeatLoop, glassPopClip; [Range(0, 1)] public float heartbeatVolume = .6f, popVolume = .8f;
    [Tooltip("Looped (with fades) while a piece is being worked loose.")] public AudioClip strainLoop; [Tooltip("When a piece is half loose.")] public AudioClip crackClip; [Tooltip("When the face is bare.")] public AudioClip revealSting;
    [Range(0, 1)] public float strainVolume = .35f, crackVolume = .7f, revealVolume = .8f; [Min(.01f)] public float strainFadeSeconds = .15f;
    [Range(0, 1)] public float maxVignette = .5f; [Min(0)] public float shake = .004f, fullShake = .014f;
    public InputAction breathe = new InputAction("Calm down", InputActionType.Button, "<Keyboard>/r");

    public Step CurrentStep { get; private set; }
    public float Unease { get; private set; }
    public bool Shaking { get; private set; }
    public int Removed => 12 - (glass ? glass.PiecesLeft : 12);
    public int Hovered { get; private set; } = -1;
    public int Active { get; private set; } = -1;
    public float Progress(int i) => progress.TryGetValue(i, out var v) ? v : 0;
    public bool Today => phases.tasks.CurrentDay == day && !phases.EndingActive;
    // Shown by MorningOpeningController in the usual objective line.
    public string ObjectiveText => !Today || phases.ui.DialogueActive ? null : CurrentStep == Step.FindTool ? GameText.UI("objective.findTool") : CurrentStep == Step.HaveTool || CurrentStep == Step.Prying ? GameText.Format(GameText.GameUI, "objective.removeGlass", Removed) : null;

    readonly Dictionary<int, float> progress = new Dictionary<int, float>();
    Collider[] pieceColliders; Canvas canvas; TMP_Text help; Image meterFill; CanvasGroup meter; AudioSource heart, sfx, strain; bool straining; Volume volume; VolumeProfile profile; Vignette vignette;
    MaterialPropertyBlock block; int highlighted = -1; bool calmShown, popping; Vector3 camRest; Quaternion camRestRot; float rulerJiggle;
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        pieceColliders = glass.fragments.Select(f => f.GetComponent<Collider>()).ToArray(); block = new MaterialPropertyBlock();
        profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.hideFlags = HideFlags.DontSave; vignette = profile.Add<Vignette>(true); vignette.color.Override(Color.black); vignette.intensity.Override(maxVignette); vignette.smoothness.Override(.5f);
        var go = new GameObject("Unease volume"); go.transform.SetParent(transform, false); volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 90; volume.sharedProfile = profile; volume.weight = 0;
        heart = GameAudio.NewSource(gameObject, GameAudio.Channel.Sfx, true); sfx = GameAudio.NewSource(gameObject); strain = GameAudio.NewSource(gameObject, GameAudio.Channel.Sfx, true);
        BuildHud(); if (rulerInHand) rulerInHand.gameObject.SetActive(false);
    }
    void OnEnable() { breathe.Enable(); phases.tasks.Changed += OnTasksChanged; }
    void OnDisable() { breathe.Disable(); if (phases) phases.tasks.Changed -= OnTasksChanged; PostProcessingRequests.Set(this, false); }
    void OnDestroy() { breathe.Dispose(); if (profile) Destroy(profile); }
    void Start() { OnTasksChanged(); }

    // A new Day 3 (or a restarted one) starts over; a finished one stays finished.
    void OnTasksChanged()
    {
        if (!Today) { if (CurrentStep != Step.Waiting && CurrentStep != Step.Done) Reset(); return; }
        if (phases.tasks.IsComplete(objectiveId)) { if (CurrentStep != Step.Done && CurrentStep != Step.Reveal) { CurrentStep = Step.Done; ShowRuler(false, false); } return; }
        if (CurrentStep == Step.Done) Reset();
    }
    void Reset() { StopAllCoroutines(); CurrentStep = Step.Waiting; progress.Clear(); Unease = 0; Shaking = calmShown = popping = false; Active = Hovered = -1; SetHighlight(-1); ShowRuler(true, false); }
    void ShowRuler(bool onDesk, bool inHand) { if (rulerOnDesk) rulerOnDesk.SetActive(onDesk && Today); if (rulerInHand) rulerInHand.gameObject.SetActive(inHand); }

    void Update()
    {
        if (GamePause.IsPaused) return;
        if (rulerOnDesk) { bool desk = Today && CurrentStep <= Step.FindTool && !phases.IsNightPhase; if (rulerOnDesk.activeSelf != desk) rulerOnDesk.SetActive(desk); }
        // The Truth's talks are over: the thoughts that lead to the activity.
        if (Today && CurrentStep == Step.Waiting && phases.tasks.IsComplete(phases.tasks.Definition.truthObjectiveId) && !phases.tasks.IsComplete(objectiveId) && !phases.ui.ModalOpen && !phases.IsTransitioning && (phases.State == BedroomPhase.MorningExploration || phases.State == BedroomPhase.MorningDesk))
        { CurrentStep = Step.Intro; StartCoroutine(Say(new[] { "d3.pry.intro0", "d3.pry.intro1" }, () => CurrentStep = Step.FindTool)); }
        bool prying = CurrentStep == Step.Prying && phases.State == BedroomPhase.MorningPry && !phases.IsTransitioning;
        if (prying && !phases.ui.DialogueActive && !popping) Pry(); else { Active = -1; if (!prying) SetHighlight(-1); }
        UpdateFeedback(prying);
    }

    // ---------------- the ruler, the bed ----------------
    public bool CanTakeRuler => Today && CurrentStep == Step.FindTool && !phases.ui.ModalOpen && !phases.IsTransitioning;
    public void TakeRuler() { if (!CanTakeRuler) return; ShowRuler(false, false); CurrentStep = Step.HaveTool; StartCoroutine(Say(new[] { "d3.pry.ruler" }, null)); }
    public bool CanSit => Today && CurrentStep == Step.HaveTool && phases.State == BedroomPhase.MorningExploration && !phases.ui.ModalOpen && !phases.IsTransitioning;
    public void Sit() { if (CanSit && phases.BeginPry(closeUp)) { CurrentStep = Step.Prying; ShowRuler(false, true); } }

    // ---------------- prying ----------------
    void Pry()
    {
        var mouse = Mouse.current; if (mouse == null) return;
        if (Shaking) { Active = -1; SetHighlight(-1); if (breathe.IsPressed()) { Unease = Mathf.Max(0, Unease - breathePerSecond * Time.unscaledDeltaTime); if (Unease <= 0) { Shaking = false; calmShown = false; } } return; }
        int under = PieceUnder(mouse.position.ReadValue());
        if (mouse.leftButton.wasPressedThisFrame) Active = under;
        if (!mouse.leftButton.isPressed) Active = -1;
        Hovered = Active >= 0 ? Active : under; SetHighlight(Hovered);
        float dt = Mathf.Max(1e-4f, Time.unscaledDeltaTime), speed = mouse.delta.ReadValue().magnitude / Mathf.Max(1, Screen.height) / dt;
        if (Active >= 0)
        {
            if (speed > steadySpeed.y) Unease = Mathf.Min(1, Unease + (speed - steadySpeed.y) * uneasePerExtraSpeed * dt);
            else if (speed >= steadySpeed.x) { float before = Progress(Active); progress[Active] = before + dt / Seconds(Active); rulerJiggle += speed * dt * 40; straining = true; if (before < .5f && Progress(Active) >= .5f && crackClip) sfx.PlayOneShot(crackClip, crackVolume); }
            if (Progress(Active) >= 1) StartCoroutine(Pop(Active));
        }
        if (speed <= steadySpeed.y) Unease = Mathf.Max(0, Unease - uneaseCalmPerSecond * dt);
        if (Unease >= 1 && !Shaking) { Shaking = true; Active = -1; if (!calmShown) { calmShown = true; StartCoroutine(Say(new[] { "d3.pry.calm" }, null)); } }
    }
    float Seconds(int i) => Mathf.Lerp(secondsPerPiece.x, secondsPerPiece.y, (i * 7 % 12) / 11f);
    int PieceUnder(Vector2 screen)
    {
        var ray = phases.view.ScreenPointToRay(screen); float best = float.MaxValue; int found = -1;
        for (int i = 0; i < pieceColliders.Length; i++) if (pieceColliders[i] && pieceColliders[i].enabled && glass.fragments[i].enabled && pieceColliders[i].Raycast(ray, out var hit, 3) && hit.distance < best) { best = hit.distance; found = i; }
        return found;
    }
    IEnumerator Pop(int i)
    {
        popping = true; Active = -1; SetHighlight(-1); if (pieceColliders[i]) pieceColliders[i].enabled = false; progress.Remove(i);
        if (glassPopClip) sfx.PlayOneShot(glassPopClip, popVolume);
        yield return glass.PopPiece(i); popping = false; phases.tasks.SetStoryValue("d3.pieces", Removed.ToString()); // refreshes the objective line
        int k = System.Array.IndexOf(thoughtAfter, Removed); if (k >= 0 && k < thoughtKeys.Length) yield return Say(new[] { thoughtKeys[k] }, null);
        if (Removed >= 12) yield return Finish();
    }
    IEnumerator Finish()
    {
        CurrentStep = Step.Reveal; Unease = 0; if (revealSting) sfx.PlayOneShot(revealSting, revealVolume); yield return GamePause.WaitRealtime(holdOnBareFace);
        yield return Say(new[] { "d3.reveal.line0", "d3.reveal.line1", "d3.reveal.line2" }, null, 3.5f);
        ShowRuler(false, false); phases.EndPry(); while (phases.IsTransitioning) yield return null;
        phases.tasks.CompleteObjective(objectiveId); glass.ApplyCompleted(); CurrentStep = Step.Done;
        yield return Say(new[] { "d3.truth.after" }, null, 3.5f, "TheTruth");
    }

    // ---------------- feedback ----------------
    void SetHighlight(int i)
    {
        if (highlighted == i) return;
        if (highlighted >= 0 && glass.fragments[highlighted]) glass.fragments[highlighted].SetPropertyBlock(null);
        highlighted = i; if (i < 0) return;
        var r = glass.fragments[i]; var m = r.sharedMaterial; var glow = m.HasProperty(EmissionId) ? m.GetColor(EmissionId) : Color.black;
        block.Clear(); block.SetColor(EmissionId, glow * 2.2f + new Color(.18f, .18f, .2f)); r.SetPropertyBlock(block); // its edge catches the light
    }
    // The strain loop fades in while a piece is being worked and out as soon as the ruler stops.
    void UpdateStrain()
    {
        if (!strain) return; bool on = straining && strainLoop; straining = false;
        if (on && !strain.isPlaying) { strain.clip = strainLoop; strain.volume = 0; strain.Play(); }
        if (!strain.isPlaying) return;
        strain.volume = Mathf.MoveTowards(strain.volume, on ? strainVolume : 0, strainVolume * Time.unscaledDeltaTime / strainFadeSeconds);
        if (!on && strain.volume <= 0) strain.Stop();
    }
    void UpdateFeedback(bool prying)
    {
        UpdateStrain();
        float u = prying ? Unease : 0, dt = Time.unscaledDeltaTime;
        volume.weight = Mathf.MoveTowards(volume.weight, u, dt * 2); PostProcessingRequests.Set(this, volume.weight > .001f);
        if (heartbeatLoop) { heart.clip = heartbeatLoop; heart.volume = heartbeatVolume * u; heart.pitch = Mathf.Lerp(1, 1.5f, u); if (u > .02f && !heart.isPlaying) heart.Play(); else if (u <= .02f && heart.isPlaying) heart.Stop(); }
        bool showHelp = prying && GameSettings.HintsOn && !phases.ui.DialogueActive; help.gameObject.SetActive(showHelp); if (showHelp) help.text = GameText.UI(Shaking ? "prompt.calm" : "prompt.pry");
        meter.alpha = Mathf.MoveTowards(meter.alpha, prying && (Unease > .01f || Shaking) ? 1 : 0, dt * 3);
        meterFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(118 * Unease), 4); meterFill.color = Shaking ? PixelUi.Alert : PixelUi.TextColor;
    }
    void LateUpdate()
    {
        if (phases.State != BedroomPhase.MorningPry || phases.IsTransitioning || !closeUp) return;
        // The view shakes a little with Unease, more when it is full (the hands shake).
        float amount = Shaking ? fullShake : shake * Unease; var cam = phases.view.transform;
        cam.SetPositionAndRotation(closeUp.position + Random.insideUnitSphere * amount, closeUp.rotation * Quaternion.Euler(Random.Range(-1f, 1f) * amount * 40, Random.Range(-1f, 1f) * amount * 40, 0));
        if (rulerInHand && rulerInHand.gameObject.activeSelf)
        {
            // The ruler's tip goes to the piece under the mouse; it rests low on the right otherwise.
            int target = Active >= 0 ? Active : Hovered; Vector3 tip = target >= 0 ? glass.fragments[target].bounds.center : cam.position + cam.forward * .35f + cam.right * .12f - cam.up * .12f;
            var from = cam.position + cam.right * .16f - cam.up * .14f + cam.forward * .12f; var dir = (tip - from).normalized; var wobble = Active >= 0 ? Mathf.Sin(rulerJiggle) * .006f : 0;
            var at = tip - dir * .13f + cam.right * wobble + (Shaking ? Random.insideUnitSphere * .006f : Vector3.zero);
            rulerInHand.SetPositionAndRotation(Vector3.Lerp(rulerInHand.position, at, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime)), Quaternion.Slerp(rulerInHand.rotation, Quaternion.LookRotation(dir, cam.up), 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime)));
        }
    }
    void BuildHud()
    {
        canvas = PixelUi.CreateCanvas(transform, "Face glass canvas", 90); // the HUD and its thoughts (100) stay on top
        help = PixelUi.Text(PixelUi.Place(canvas.transform, "Help", new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(560, PixelUi.BodyLineHeight)), font, PixelUi.Body, PixelUi.Dim, TextAlignmentOptions.Center);
        var frame = PixelUi.Place(canvas.transform, "Unease", new Vector2(.5f, 0), new Vector2(0, 34), new Vector2(120, 6), Color.black); meter = frame.gameObject.AddComponent<CanvasGroup>(); meter.alpha = 0;
        meterFill = PixelUi.Place(frame, "Fill", new Vector2(0, .5f), new Vector2(1, 0), new Vector2(0, 4), PixelUi.TextColor).GetComponent<Image>();
    }

    IEnumerator Say(string[] keys, System.Action then, float seconds = 2.8f, string speaker = "Thought")
    {
        var lines = keys.Where(k => GameText.Get(GameText.Morning, k, "").Length > 0).Select(k => { var l = new DialogueLine { speaker = speaker, text = "" }; l.localizedText.SetReference(GameText.Morning, k); return l; }).ToArray();
        if (lines.Length > 0)
        {
            while (phases.ui.DialogueActive) yield return null;
            var s = ScriptableObject.CreateInstance<DialogueSequence>(); s.hideFlags = HideFlags.DontSave; s.name = s.sequenceId = "face-glass"; s.blockMovement = true; s.allowLook = phases.State != BedroomPhase.MorningPry; s.advanceWithInteract = true; s.autoAdvanceSeconds = seconds; s.lines = lines;
            bool done = false; if (phases.ui.TryShowDialogue(s, () => done = true)) while (!done && phases.ui.DialogueActive) yield return null; else Destroy(s);
            if (phases.State == BedroomPhase.MorningPry) phases.ReleaseCursor();
        }
        then?.Invoke();
    }

    // ---------------- developer mode ----------------
    public void DebugRemoveAllGlass()
    {
        if (!DevMode.Allowed) return;
        if (!Today || phases.IsNightPhase) phases.DebugBeginMorning(day);
        StopAllCoroutines(); popping = false; if (phases.ui.DialogueActive) phases.ui.CancelDialogue(); if (phases.State == BedroomPhase.MorningPry) phases.EndPry();
        phases.tasks.CompleteObjective(objectiveId); glass.ApplyCompleted(); CurrentStep = Step.Done; ShowRuler(false, false); Unease = 0; Shaking = false;
    }
}
