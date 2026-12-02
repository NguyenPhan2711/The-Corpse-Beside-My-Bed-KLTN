using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen night results in the laptop's PS1/PS2 style.
// Game over: hard cut to black (the corpse arrives already faded), silence, then the title, the cause in red and
// Try again / Main menu. Night survived: black, a big 5:59 that flips to 6:00 with a chime, the title and
// "NIGHT N SURVIVED" fade in, then Continue (never after the last night: that hands over to the ending).
public sealed class NightScreens : MonoBehaviour
{
    public BedroomPhaseController phases;
    public RetroUiStyle style = new RetroUiStyle();
    [Tooltip("Played when the clock flips to 6:00. Optional.")] public AudioClip sixAmChime;
    [Min(0)] public float lossBlackHoldSeconds = 1, clockFlipSeconds = 1, titleDelaySeconds = .5f, titleFadeSeconds = .8f, buttonFadeSeconds = .35f;
    [Tooltip("Main menu scene as listed in Build Settings.")] public string mainMenuScene = "MainMenu";
    public bool IsShowing => root && root.gameObject.activeSelf;
    public bool InBlackHold { get; private set; }
    public LoseCause ShownCause { get; private set; }
    public string ClockText => clock ? clock.text : "";
    public Transform ButtonRoot => buttonRow ? buttonRow : transform;

    Canvas canvas; RectTransform root, buttonRow; TMP_Text clock; CanvasGroup buttonGroup; AudioSource chimeSource; Coroutine running;
    readonly List<(TMP_Text text, Func<string> value)> localized = new List<(TMP_Text, Func<string>)>();
    float mutedVolume = -1;

    void Awake() { canvas = RetroUiStyle.CreateCanvas(transform, "Night screens canvas", 200); }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += Relocalize; }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= Relocalize; RestoreAudio(); }
    void Relocalize(Locale _) { foreach (var (text, value) in localized) if (text) text.text = value(); }

    public void ShowGameOver(LoseCause cause)
    {
        Begin(); ShownCause = cause;
        string causeKey = cause == LoseCause.Door ? "gameover.door" : cause == LoseCause.Window ? "gameover.window" : cause == LoseCause.UnderBed ? "gameover.underbed" : cause == LoseCause.Corpse ? "gameover.corpse" : "gameover.generic";
        var content = Group(root, "Game over", out var group);
        var window = style.CenteredBevel(content, "Window", 700, 330, style.panel, true);
        style.Box(window, "Title bar", 4, 4, 692, 30, style.titleBar);
        for (int i = 0; i < 3; i++) style.Bevel(window, "Title bar button " + i, 692 - 30 - i * 28, 8, 22, 22, style.panel, true);
        var paper = style.Bevel(window, "Paper", 12, 44, 676, 196, style.paper, false);
        Localized(style.Text(paper, "Title", 24, 26, 628, 80, "", style.textBoldFont, 34, style.ink, TextAlignmentOptions.Center, true), () => GameText.UI("gameover.title"));
        Localized(style.Text(paper, "Cause", 24, 114, 628, 60, "", style.textFont, 26, style.alert, TextAlignmentOptions.Center, true), () => GameText.UI(causeKey));
        buttonRow = style.Box(window, "Buttons", 0, 254, 700, 60);
        buttonGroup = Hidden(buttonRow);
        var retry = style.Button(buttonRow, "Try again", 116, 6, 220, 46, "", () => phases.RetryNight());
        var menu = style.Button(buttonRow, "Main menu", 364, 6, 220, 46, "", GoToMainMenu);
        Localized(retry.GetComponentInChildren<TMP_Text>(), () => GameText.UI("result.retry"));
        Localized(menu.GetComponentInChildren<TMP_Text>(), () => GameText.UI("result.mainMenu"));
        group.alpha = 0;
        running = StartCoroutine(GameOverRoutine(group, retry));
    }
    IEnumerator GameOverRoutine(CanvasGroup content, Button first)
    {
        // Hard cut: the black backdrop is already fully opaque this frame. Hold it in silence.
        InBlackHold = true; MuteAudio();
        yield return GamePause.WaitRealtime(lossBlackHoldSeconds);
        RestoreAudio(); InBlackHold = false;
        content.alpha = 1; Reveal(buttonGroup, first); phases.ReleaseCursor();
        running = null;
    }

    public void ShowNightSurvived(int night, bool lastNight)
    {
        Begin(); ShownCause = LoseCause.Other;
        clock = style.Text(root, "Clock", 0, 150, 1280, 190, "5:59", style.labelFont, 210, style.paper, TextAlignmentOptions.Center);
        var titles = Group(root, "Titles", out var titleGroup);
        Localized(style.Text(titles, "Title", 0, 360, 1280, 60, "", style.textBoldFont, 44, style.cream, TextAlignmentOptions.Center), () => GameText.UI("result.wonTitle"));
        Localized(style.Text(titles, "Subtitle", 0, 424, 1280, 40, "", style.textFont, 26, style.panel, TextAlignmentOptions.Center), () => GameText.Format(GameText.GameUI, "result.wonSub", night));
        titleGroup.alpha = 0;
        buttonRow = style.Box(root, "Buttons", 0, 510, 1280, 60);
        Button next = null;
        if (!lastNight)
        {
            buttonGroup = Hidden(buttonRow);
            next = style.Button(buttonRow, "Continue", 530, 6, 220, 46, "", () => phases.NextMorning());
            Localized(next.GetComponentInChildren<TMP_Text>(), () => GameText.UI("result.nextMorning"));
        }
        running = StartCoroutine(SurvivedRoutine(titleGroup, next, lastNight));
    }
    IEnumerator SurvivedRoutine(CanvasGroup titles, Button next, bool lastNight)
    {
        yield return GamePause.WaitRealtime(clockFlipSeconds);
        clock.text = "6:00";
        if (sixAmChime) { if (!chimeSource) { chimeSource = gameObject.AddComponent<AudioSource>(); chimeSource.playOnAwake = false; chimeSource.spatialBlend = 0; } chimeSource.PlayOneShot(sixAmChime); }
        yield return GamePause.WaitRealtime(titleDelaySeconds);
        for (float t = 0; t < titleFadeSeconds; t += GamePause.UnscaledDeltaTime) { titles.alpha = t / titleFadeSeconds; yield return null; }
        titles.alpha = 1;
        if (lastNight) { running = null; phases.StartEnding(); yield break; }
        for (float t = 0; t < buttonFadeSeconds; t += GamePause.UnscaledDeltaTime) { buttonGroup.alpha = t / buttonFadeSeconds; yield return null; }
        Reveal(buttonGroup, next); phases.ReleaseCursor();
        running = null;
    }

    public void Hide()
    {
        if (running != null) { StopCoroutine(running); running = null; }
        RestoreAudio(); InBlackHold = false;
        if (root) { Destroy(root.gameObject); root = null; }
        buttonRow = null; clock = null; buttonGroup = null; localized.Clear();
    }
    void Begin()
    {
        Hide();
        root = style.Stretch(canvas.transform, "Screen", Color.black); // opaque at once: the hard cut
    }
    void GoToMainMenu()
    {
        Hide(); GamePause.Resume(); Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
    }
    void MuteAudio() { if (mutedVolume < 0) { mutedVolume = AudioListener.volume; AudioListener.volume = 0; } }
    void RestoreAudio() { if (mutedVolume >= 0) { AudioListener.volume = mutedVolume; mutedVolume = -1; } }
    void Localized(TMP_Text text, Func<string> value) { text.text = value(); localized.Add((text, value)); }
    RectTransform Group(Transform parent, string name, out CanvasGroup group) { var rt = style.Stretch(parent, name); group = rt.gameObject.AddComponent<CanvasGroup>(); return rt; }
    // Buttons exist from the start but cannot be seen, clicked or selected until revealed.
    static CanvasGroup Hidden(RectTransform row) { var g = row.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; g.interactable = false; g.blocksRaycasts = false; return g; }
    static void Reveal(CanvasGroup group, Selectable first)
    {
        group.alpha = 1; group.interactable = true; group.blocksRaycasts = true;
        if (first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }
}
