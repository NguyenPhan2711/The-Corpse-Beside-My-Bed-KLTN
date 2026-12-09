using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The fixed ending, started by BedroomPhaseController.StartEnding() after the Night 3 "6:00" screen:
// black -> the same morning without the corpse (glass shards on the sheet, coloured spots on the ceiling) -> the wake
// thoughts in bed -> [E] Get up -> The Truth on the desk -> the phone on the floor rings -> the call over black ->
// white -> end card -> main menu.
// BedroomPhaseController owns the body, camera and get-up, as in the opening; this owns the order of events and the room.
// All text comes from the localization tables. A dialogue line whose key is gone or empty is skipped.
[DefaultExecutionOrder(110)]
public sealed class EndingController : MonoBehaviour, IInteractable
{
    public enum Step { Inactive, Black, FadingIn, WakeThoughts, ReadyToGetUp, GettingUp, FindTruth, TruthTalk, PhoneRinging, Call, FadingToWhite, EndCard, Leaving }

    public BedroomPhaseController phases;
    [Header("Dialogue")] public DialogueSequence wake; public DialogueSequence truth, call;
    [Header("Room")]
    [Tooltip("Glass shards on the sheet where the corpse lay. Shown only during the ending.")] public GameObject shards;
    [Tooltip("Spot light with the opening's stained-glass cookie, aimed at the ceiling.")] public Light ceilingSpots;
    [Min(0)] public float ceilingSpotsIntensity = 3;
    [Tooltip("Point the camera looks at when the eyes open: the empty half of the bed.")] public Transform emptyBedFocus;
    [Tooltip("How far up the player can look from the pillow (the opening allows less), to see the spots on the ceiling.")] [Range(0, 80)] public float lookUp = 50;
    public EndingPhone phone;
    [Header("The Truth")]
    public Transform truthFocus;
    [Tooltip("The talk starts by itself within this distance when the player looks at The Truth ([E] works too).")] [Min(0)] public float truthLookDistance = 1.3f; [Range(1, 90)] public float truthLookAngle = 25;
    [Tooltip("...and within this distance whichever way the player looks.")] [Min(0)] public float truthNearDistance = .9f;
    [Header("Timing (seconds)")]
    [Min(0)] public float holdSixAm = 2; [Min(0)] public float blackBeforeMorning = 2, fadeInSeconds = 4, pauseBeforeThoughts = .8f, pauseBeforeTruth = .6f, pauseBeforePhone = 1.2f, pauseBeforeCall = 1, blackAfterCall = 2, fadeToWhiteSeconds = 2.5f, cardFadeSeconds = 1.2f, continueAfter = 4;
    [Header("Audio (empty clips are skipped)")]
    [Tooltip("Long, shaky exhale over the black screen.")] public AudioClip exhaleClip; [Tooltip("Looped phone line noise during the call.")] public AudioClip phoneLineClip; [Range(0, 1)] public float exhaleVolume = .8f, phoneLineVolume = .4f;
    [Tooltip("Low drone under the talk with The Truth; fades out when the phone is answered.")] public AudioClip droneClip; [Range(0, 1)] public float droneVolume = .15f; [Min(0)] public float droneFadeInSeconds = 3, droneFadeOutSeconds = 1.5f;
    [Header("End card")]
    [Tooltip("Tiny5 pixel font (PixelFontBuilder).")] public TMP_FontAsset font;
    [Tooltip("Main menu scene as listed in Build Settings.")] public string mainMenuScene = "MainMenu";

    public Step CurrentStep { get; private set; }
    public bool IsRunning => CurrentStep != Step.Inactive;
    public bool LookEnabled => CurrentStep >= Step.FadingIn && CurrentStep <= Step.ReadyToGetUp;
    // Nothing of the HUD belongs on the black, white and end card screens (the dialogue box does).
    public bool HidesHud => CurrentStep == Step.Black || CurrentStep >= Step.Call;
    // The end card takes any key, Escape included.
    public bool BlocksPause => CurrentStep >= Step.FadingToWhite;
    public bool WaitingForTruth => CurrentStep == Step.FindTruth;
    public bool ContinueShown { get; private set; }
    // Shown by MorningOpeningController in the usual objective line (so it follows the Hints setting).
    public string ObjectiveKey => CurrentStep == Step.PhoneRinging && phone && phone.IsRinging ? "objective.answerPhone" : null;

    static readonly Color White = PixelUi.Hex(0xF2EEE4), Ink = PixelUi.Hex(0x1C1A18), InkDim = PixelUi.Hex(0x6B655A);
    const int BehindDialogue = 90, AboveHud = 250; // the HUD canvas is 100, the pause menu 300
    Canvas canvas; Image cover; RectTransform card; GameObject caption; TMP_Text captionText; AudioSource voice, line, drone; Coroutine droneFade;

    void Awake()
    {
        if (shards) shards.SetActive(false);
        if (ceilingSpots) { ceilingSpots.intensity = 0; ceilingSpots.enabled = false; }
    }

    // fromNight: the "6:00" screen is up and stays for a moment before the ending takes over the black screen.
    public void Begin(bool fromNight)
    {
        if (IsRunning) return;
        CurrentStep = Step.Black; StartCoroutine(WakeRoutine(fromNight));
    }

    // Puts the room back (only the debug shortcuts leave an ending this way).
    public void Cancel()
    {
        if (!IsRunning) return;
        StopAllCoroutines(); CurrentStep = Step.Inactive; ContinueShown = false;
        if (phases.ui.DialogueActive) phases.ui.CancelDialogue();
        if (phone) phone.StopRinging(); if (voice) voice.Stop(); if (line) line.Stop(); if (drone) drone.Stop();
        if (shards) shards.SetActive(false); if (ceilingSpots) { ceilingSpots.intensity = 0; ceilingSpots.enabled = false; }
        if (phases.corpse) phases.corpse.gameObject.SetActive(true);
        phases.timeOfDayLighting.ReleaseMorning();
        if (canvas) { Destroy(canvas.gameObject); canvas = null; cover = null; card = null; caption = null; captionText = null; }
    }

    IEnumerator WakeRoutine(bool fromNight)
    {
        if (fromNight) yield return GamePause.WaitRealtime(holdSixAm);
        phases.ui.SetFade(1); phases.ui.DismissResult();
        PrepareRoom();
        phases.BeginOpening(); if (emptyBedFocus) phases.AimOpeningCamera(emptyBedFocus.position);
        Play(ref voice, exhaleClip, exhaleVolume, false);
        yield return GamePause.WaitRealtime(blackBeforeMorning);
        CurrentStep = Step.FadingIn;
        for (float t = 0; t < fadeInSeconds; t += GamePause.UnscaledDeltaTime) { phases.ui.SetFade(1 - Mathf.SmoothStep(0, 1, t / fadeInSeconds)); yield return null; }
        phases.ui.SetFade(0);
        yield return GamePause.WaitRealtime(pauseBeforeThoughts);
        CurrentStep = Step.WakeThoughts; yield return Say(wake);
        CurrentStep = Step.ReadyToGetUp;
    }
    // The last morning: morning light that no longer follows the finished tasks, lamp off, no corpse, glass on the sheet.
    void PrepareRoom()
    {
        if (phases.opening) phases.opening.PrepareEnding();
        phases.timeOfDayLighting.HoldMorning();
        // The whole corpse object goes, its scripts included, so nothing (CorpseGlassReveal, flies) can bring a part back.
        if (phases.corpse) phases.corpse.gameObject.SetActive(false);
        if (shards) shards.SetActive(true);
        if (ceilingSpots) { ceilingSpots.enabled = true; ceilingSpots.intensity = ceilingSpotsIntensity; }
    }

    // [E] Get up, offered through PlayerInteractor while the player lies in bed.
    public string GetPrompt(PlayerInteractor actor) => CurrentStep == Step.ReadyToGetUp ? GameText.UI("prompt.getUp") : "";
    public bool CanInteract(PlayerInteractor actor) => CurrentStep == Step.ReadyToGetUp && phases.State == BedroomPhase.MorningOpening && !phases.IsTransitioning && !phases.ui.ModalOpen;
    public void Interact(PlayerInteractor actor)
    {
        if (!CanInteract(actor) || !phases.FinishOpeningGetUp(phases.opening.standPoint)) return;
        CurrentStep = Step.GettingUp; StartCoroutine(GetUpRoutine());
    }
    IEnumerator GetUpRoutine()
    {
        while (phases.IsTransitioning) yield return null;
        yield return GamePause.WaitRealtime(pauseBeforeTruth);
        CurrentStep = Step.FindTruth;
    }

    void Update()
    {
        if (DevMode.Enabled && !GamePause.IsPaused && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame) { phases.DebugJumpToEnding(); return; }
        if (GamePause.IsPaused) return;
        if (CurrentStep == Step.FindTruth && !phases.IsTransitioning && !phases.ui.ModalOpen && NoticesTruth()) TalkToTruth();
        if (CurrentStep == Step.EndCard && ContinueShown && AnyKeyPressed()) GoToMainMenu();
    }
    bool NoticesTruth()
    {
        if (!truthFocus) return true;
        var to = truthFocus.position - phases.view.transform.position; float distance = new Vector2(to.x, to.z).magnitude;
        return distance <= truthNearDistance || (distance <= truthLookDistance && Vector3.Angle(phases.view.transform.forward, to) <= truthLookAngle);
    }
    public void TalkToTruth()
    {
        if (CurrentStep != Step.FindTruth) return;
        CurrentStep = Step.TruthTalk; StartCoroutine(TruthRoutine());
    }
    IEnumerator TruthRoutine()
    {
        if (droneClip) { Play(ref drone, droneClip, 0, true); FadeDrone(droneVolume, droneFadeInSeconds); }
        yield return Say(truth);
        yield return GamePause.WaitRealtime(pauseBeforePhone);
        CurrentStep = Step.PhoneRinging; phone.StartRinging();
    }

    public void AnswerPhone()
    {
        if (CurrentStep != Step.PhoneRinging) return;
        CurrentStep = Step.Call; phone.StopRinging(); phases.movement.enabled = false; phases.CaptureCursor(); // no mouse pointer on the black, white and end card screens
        Cover(Color.black, BehindDialogue); // a hard cut
        FadeDrone(0, droneFadeOutSeconds);
        StartCoroutine(CallRoutine());
    }
    IEnumerator CallRoutine()
    {
        Play(ref line, phoneLineClip, phoneLineVolume, true);
        yield return GamePause.WaitRealtime(pauseBeforeCall);
        yield return Say(call);
        if (line) line.Stop();
        yield return GamePause.WaitRealtime(blackAfterCall);
        CurrentStep = Step.FadingToWhite; Cover(Color.black, AboveHud);
        for (float t = 0; t < fadeToWhiteSeconds; t += GamePause.UnscaledDeltaTime) { cover.color = Color.Lerp(Color.black, White, Mathf.SmoothStep(0, 1, t / fadeToWhiteSeconds)); yield return null; }
        cover.color = White;
        CurrentStep = Step.EndCard;
        var continueText = BuildCard(out var group);
        for (float t = 0; t < cardFadeSeconds; t += GamePause.UnscaledDeltaTime) { group.alpha = t / cardFadeSeconds; yield return null; }
        group.alpha = 1;
        yield return GamePause.WaitRealtime(continueAfter);
        continueText.gameObject.SetActive(true); ContinueShown = true;
    }

    // Plays a sequence without the lines that were cut from the table.
    IEnumerator Say(DialogueSequence source)
    {
        if (!source) yield break;
        var lines = source.lines.Where(l => !string.IsNullOrEmpty(l.Text)).ToArray();
        if (lines.Length < source.lines.Length) Debug.Log("[Ending] " + source.name + ": " + (source.lines.Length - lines.Length) + " line(s) have no text in the Dialogue table and are skipped.");
        if (lines.Length == 0) yield break;
        while (phases.ui.ModalOpen) yield return null;
        var copy = Instantiate(source); copy.name = source.name; copy.hideFlags = HideFlags.DontSave; copy.lines = lines; // the dialogue UI destroys DontSave sequences when they end
        bool done = false;
        if (!phases.ui.TryShowDialogue(copy, () => done = true)) { Destroy(copy); yield break; }
        while (!done && phases.ui.DialogueActive) yield return null;
    }

    void FadeDrone(float to, float seconds)
    {
        if (!drone) return; if (droneFade != null) StopCoroutine(droneFade); droneFade = StartCoroutine(Fade(drone, to, seconds));
    }
    static IEnumerator Fade(AudioSource source, float to, float seconds)
    {
        float from = source.volume;
        for (float t = 0; t < seconds; t += GamePause.UnscaledDeltaTime) { source.volume = Mathf.Lerp(from, to, t / seconds); yield return null; }
        source.volume = to; if (to <= 0) source.Stop();
    }
    void Play(ref AudioSource source, AudioClip clip, float volume, bool loop)
    {
        if (!clip) return;
        if (!source) source = GameAudio.NewSource(gameObject);
        source.clip = clip; source.volume = volume; source.loop = loop; source.Play();
    }

    void EnsureCanvas() { if (!canvas) canvas = PixelUi.CreateCanvas(transform, "Ending canvas", BehindDialogue); }
    void Cover(Color color, int order)
    {
        EnsureCanvas(); canvas.sortingOrder = order;
        if (!cover) cover = PixelUi.Stretch(canvas.transform, "Cover", color).GetComponent<Image>();
        cover.color = color;
    }

    // The phone's screen is a handful of pixels in the retro picture, so what it says is repeated, readable, just above
    // it while the player looks at it. It is what the screen shows, not an instruction: it does not depend on Hints.
    void LateUpdate()
    {
        bool show = false; Vector3 screen = default;
        if (CurrentStep == Step.PhoneRinging && phone.IsRinging && !phases.ui.ModalOpen)
        {
            var eye = phases.view.transform; var to = phone.transform.position - eye.position;
            screen = phases.view.WorldToScreenPoint(phone.transform.position);
            show = screen.z > 0 && to.magnitude < 3.5f && Vector3.Angle(eye.forward, to) < 30;
        }
        if (show && !caption)
        {
            EnsureCanvas();
            var rt = PixelUi.Place(canvas.transform, "Phone screen", Vector2.zero, Vector2.zero, new Vector2(120, 28), PixelUi.BoxFill); rt.pivot = new Vector2(.5f, 0); caption = rt.gameObject;
            captionText = PixelUi.Text(PixelUi.Stretch(rt, "Text"), font, PixelUi.Body, PixelUi.MomName, TextAlignmentOptions.Center);
        }
        if (!caption) return;
        if (caption.activeSelf != show) caption.SetActive(show);
        if (!show) return;
        captionText.text = GameText.UI("phone.calling");
        var box = (RectTransform)caption.transform; float scale = canvas.scaleFactor;
        box.sizeDelta = new Vector2(Mathf.Ceil(captionText.preferredWidth / 2) * 2 + 20, 28);
        box.anchoredPosition = new Vector2(Mathf.Round(screen.x / scale), Mathf.Round(screen.y / scale) + 26);
    }

    // Title, message, support line, credits and thanks, stacked and centred; "Press any key" waits at the bottom.
    TMP_Text BuildCard(out CanvasGroup group)
    {
        card = PixelUi.Stretch(canvas.transform, "End card"); group = card.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
        var rows = new List<(TMP_Text text, float gap)>();
        void Row(string key, float size, Color color, float gapAbove)
        {
            string value = GameText.Get(GameText.GameUI, key, ""); if (value.Length == 0) return;
            var text = CardText(key, value, size, color); rows.Add((text, rows.Count == 0 ? 0 : gapAbove));
        }
        Row("endcard.title", PixelUi.Huge, Ink, 0);
        Row("endcard.line", PixelUi.Title, Ink, 14);
        Row("endcard.support", PixelUi.Body, InkDim, 10);
        Row("endcard.credit1", PixelUi.Body, Ink, 22); Row("endcard.credit2", PixelUi.Body, Ink, 2); Row("endcard.credit3", PixelUi.Body, Ink, 2);
        Row("endcard.thanks", PixelUi.Body, Ink, 14);
        float total = 0; foreach (var (text, gap) in rows) total += gap + text.rectTransform.sizeDelta.y;
        float y = Mathf.Round(total / 2) + 12;
        foreach (var (text, gap) in rows) { y -= gap; text.rectTransform.anchoredPosition = new Vector2(0, y); y -= text.rectTransform.sizeDelta.y; }
        var more = CardText("endcard.continue", GameText.Get(GameText.GameUI, "endcard.continue", ""), PixelUi.Body, InkDim);
        var bottom = more.rectTransform; bottom.anchorMin = bottom.anchorMax = bottom.pivot = new Vector2(.5f, 0); bottom.anchoredPosition = new Vector2(0, 8);
        more.gameObject.SetActive(false);
        return more;
    }
    const float CardWidth = 576;
    TMP_Text CardText(string name, string value, float size, Color color)
    {
        var rt = PixelUi.Place(card, name, new Vector2(.5f, .5f), Vector2.zero, new Vector2(CardWidth, 0)); rt.pivot = new Vector2(.5f, 1);
        var text = PixelUi.Text(rt, font, size, color, TextAlignmentOptions.Top, true);
        var shadow = text.GetComponent<PixelShadow>(); shadow.enabled = false; Destroy(shadow); // dark text on white needs no black outline
        text.text = value; rt.sizeDelta = new Vector2(CardWidth, Mathf.Ceil(text.GetPreferredValues(value, CardWidth, 0).y));
        return text;
    }

    static bool AnyKeyPressed()
        => (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
        || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));
    void GoToMainMenu()
    {
        CurrentStep = Step.Leaving; Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
    }
}
