using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

// Full-screen night results in the PS1/PS2 pixel style (PixelUi).
// Game over: hard cut to black (the corpse arrives already faded), silence, then only the title in red and
// "> Try again" / "Main menu". Night survived: black, a 5:59 clock that flips to 6:00 with a chime, "NIGHT N SURVIVED"
// fades in under it, then "> Continue" (never after the last night: that hands over to the ending).
public sealed class NightScreens : MonoBehaviour
{
    public BedroomPhaseController phases;
    [Tooltip("Tiny5 pixel font (PixelFontBuilder).")] public TMP_FontAsset font;
    [Tooltip("Played when the clock flips to 6:00. Optional.")] public AudioClip sixAmChime;
    [Min(0)] public float lossBlackHoldSeconds = 1, clockFlipSeconds = 1, titleDelaySeconds = .5f, titleFadeSeconds = .8f, buttonFadeSeconds = .35f;
    [Tooltip("Main menu scene as listed in Build Settings.")] public string mainMenuScene = "MainMenu";
    public bool IsShowing => root && root.gameObject.activeSelf;
    public bool InBlackHold { get; private set; }
    public LoseCause ShownCause { get; private set; }
    public string ClockText => clock ? clock.text : "";
    public Transform ButtonRoot => menu ? menu.transform : transform;

    Canvas canvas; RectTransform root; TMP_Text clock; PixelMenu menu; CanvasGroup menuGroup; AudioSource chimeSource; Coroutine running;
    readonly List<(TMP_Text text, Func<string> value)> localized = new List<(TMP_Text, Func<string>)>();
    float mutedVolume = -1;

    void Awake() { canvas = PixelUi.CreateCanvas(transform, "Night screens canvas", 200); }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += Relocalize; }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= Relocalize; RestoreAudio(); }
    void Relocalize(Locale _) { foreach (var (text, value) in localized) if (text) text.text = value(); if (menu) menu.Refresh(); }

    public void ShowGameOver(LoseCause cause)
    {
        Begin(); ShownCause = cause; // the cause only picks the jumpscare sound; the screen never names it
        var content = Group(root, "Game over", out var group);
        var title = PixelUi.Text(PixelUi.Place(content, "Title", new Vector2(.5f, .5f), new Vector2(0, 28), new Vector2(440, 64)), font, PixelUi.Title, PixelUi.Alert, TextAlignmentOptions.Bottom, true);
        Localized(title, () => GameText.UI("gameover.title"));
        CreateMenu(content, -24);
        menu.Add("Try again", () => GameText.UI("result.retry"), () => phases.RetryNight());
        menu.Add("Main menu", () => GameText.UI("result.mainMenu"), GoToMainMenu);
        menu.rowHeight = PixelUi.BodyLine + 4; menu.Refresh();
        group.alpha = 0;
        running = StartCoroutine(GameOverRoutine(group));
    }
    IEnumerator GameOverRoutine(CanvasGroup content)
    {
        // Hard cut: the black backdrop is already fully opaque this frame. Hold it in silence.
        InBlackHold = true; MuteAudio();
        yield return GamePause.WaitRealtime(lossBlackHoldSeconds);
        RestoreAudio(); InBlackHold = false;
        content.alpha = 1; Reveal(); phases.ReleaseCursor();
        running = null;
    }

    public void ShowNightSurvived(int night, bool lastNight)
    {
        Begin(); ShownCause = LoseCause.Other;
        clock = PixelUi.Text(PixelUi.Place(root, "Clock", new Vector2(.5f, .5f), new Vector2(0, 40), new Vector2(240, 40)), font, PixelUi.Huge, PixelUi.TextColor, TextAlignmentOptions.Bottom);
        clock.text = "5:59";
        var titles = Group(root, "Titles", out var titleGroup);
        var subtitle = PixelUi.Text(PixelUi.Place(titles, "Subtitle", new Vector2(.5f, .5f), new Vector2(0, -12), new Vector2(440, PixelUi.BodyLineHeight)), font, PixelUi.Body, PixelUi.Dim, TextAlignmentOptions.Top);
        Localized(subtitle, () => GameText.Format(GameText.GameUI, "result.wonSub", night));
        titleGroup.alpha = 0;
        if (!lastNight)
        {
            CreateMenu(root, -64);
            menu.Add("Continue", () => GameText.UI("result.nextMorning"), () => phases.NextMorning());
        }
        running = StartCoroutine(SurvivedRoutine(titleGroup, lastNight));
    }
    IEnumerator SurvivedRoutine(CanvasGroup titles, bool lastNight)
    {
        yield return GamePause.WaitRealtime(clockFlipSeconds);
        clock.text = "6:00";
        if (sixAmChime) { if (!chimeSource) { chimeSource = gameObject.AddComponent<AudioSource>(); chimeSource.playOnAwake = false; chimeSource.spatialBlend = 0; } chimeSource.PlayOneShot(sixAmChime); }
        yield return GamePause.WaitRealtime(titleDelaySeconds);
        for (float t = 0; t < titleFadeSeconds; t += GamePause.UnscaledDeltaTime) { titles.alpha = t / titleFadeSeconds; yield return null; }
        titles.alpha = 1;
        if (lastNight) { running = null; phases.StartEnding(); yield break; }
        for (float t = 0; t < buttonFadeSeconds; t += GamePause.UnscaledDeltaTime) { menuGroup.alpha = t / buttonFadeSeconds; yield return null; }
        Reveal(); phases.ReleaseCursor();
        running = null;
    }

    public void Hide()
    {
        if (running != null) { StopCoroutine(running); running = null; }
        RestoreAudio(); InBlackHold = false;
        if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); root = null; }
        menu = null; clock = null; menuGroup = null; localized.Clear();
    }
    void Begin()
    {
        Hide();
        root = PixelUi.Stretch(canvas.transform, "Screen", Color.black); // opaque at once: the hard cut
    }
    // Options sit under the title as a block centred on screen. They exist from the start but cannot be seen,
    // clicked or chosen until revealed.
    void CreateMenu(Transform parent, float y)
    {
        var rt = PixelUi.Place(parent, "Options", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(160, 0));
        rt.pivot = new Vector2(.5f, 1); rt.anchoredPosition = new Vector2(0, y);
        menu = PixelMenu.Create(rt, font, PixelUi.BodyLine + 4, fitWidth: true);
        menuGroup = rt.gameObject.AddComponent<CanvasGroup>(); menuGroup.alpha = 0; menuGroup.interactable = false; menuGroup.blocksRaycasts = false;
    }
    void Reveal() { menuGroup.alpha = 1; menuGroup.interactable = true; menuGroup.blocksRaycasts = true; menu.Select(0); }
    void GoToMainMenu()
    {
        Hide(); GamePause.Resume(); Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
    }
    void MuteAudio() { if (mutedVolume < 0) { mutedVolume = AudioListener.volume; AudioListener.volume = 0; } }
    void RestoreAudio() { if (mutedVolume >= 0) { AudioListener.volume = mutedVolume; mutedVolume = -1; } }
    void Localized(TMP_Text text, Func<string> value) { text.text = value(); localized.Add((text, value)); }
    RectTransform Group(Transform parent, string name, out CanvasGroup group) { var rt = PixelUi.Stretch(parent, name); group = rt.gameObject.AddComponent<CanvasGroup>(); return rt; }
}
