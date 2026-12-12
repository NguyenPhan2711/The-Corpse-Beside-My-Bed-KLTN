using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

// Pause menu in the PS1/PS2 pixel style (PixelUi): no window, the whole screen darkened, the title on the left and the
// options under it with the "> " selection. Escape or P opens it, but only when nothing else uses Escape:
// the desk view, the laptop, a dialogue or any modal keep their existing Escape behaviour. Not available during a
// jumpscare, the night result screens or the end card. Pausing stops scaled time, all audio and every gameplay update.
public sealed class PauseMenu : MonoBehaviour
{
    enum Page { Main, Settings, Controls, Confirm }
    public BedroomPhaseController phases;
    [Tooltip("Tiny5 pixel font (PixelFontBuilder).")] public TMP_FontAsset font;
    [Tooltip("Main menu scene as listed in Build Settings.")] public string mainMenuScene = "MainMenu";
    public InputAction toggleAction = CreateToggle();
    public bool IsOpen { get; private set; }
    public Transform ButtonRoot => menu ? menu.transform : transform;
    public string CurrentPage => page.ToString();

    const float Left = 48, TitleTop = 112, OptionsTop = 48, RowHeight = PixelUi.BodyLine + 4;
    Canvas canvas; RectTransform root, pageRoot; PixelMenu menu; Page page; Action confirmed; string confirmKey;
    CursorLockMode previousLock; bool previousVisible;
    readonly List<(TMP_Text text, Func<string> value)> localized = new List<(TMP_Text, Func<string>)>();

    static InputAction CreateToggle() { var action = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape"); action.AddBinding("<Keyboard>/p"); return action; }
    void Awake() { canvas = PixelUi.CreateCanvas(transform, "Pause canvas", 300); }
    void OnEnable() { toggleAction.Enable(); GamePause.MenuHandlesEscape = true; LocalizationSettings.SelectedLocaleChanged += Relocalize; }
    void OnDisable() { toggleAction.Disable(); GamePause.MenuHandlesEscape = false; LocalizationSettings.SelectedLocaleChanged -= Relocalize; if (IsOpen) Resume(); }
    void OnDestroy() { toggleAction.Dispose(); }

    // Pause is offered only where Escape has no other job.
    public bool CanOpen => !IsOpen && phases && phases.State != BedroomPhase.MorningDesk && phases.State != BedroomPhase.NightWon && phases.State != BedroomPhase.NightLost
        && !phases.ui.ModalOpen && !phases.JumpscareActive && !(phases.EndingActive && (!phases.ending || phases.ending.BlocksPause));

    void Update()
    {
        if (!toggleAction.WasPressedThisFrame()) return;
        if (!IsOpen) { if (CanOpen) Open(); return; }
        if (page != Page.Main) { GameAudio.Ui(GameAudio.UiCue.Back); ShowMain(); } else { GameAudio.Ui(GameAudio.UiCue.PauseClose); Resume(); }
    }

    public bool Open()
    {
        if (!CanOpen) return false;
        previousLock = Cursor.lockState; previousVisible = Cursor.visible;
        IsOpen = true; GamePause.Pause(); phases.ReleaseCursor();
        root = PixelUi.Stretch(canvas.transform, "Pause", PixelUi.PauseDim); // the scene behind at ~35% brightness
        root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
        ShowMain(); GameAudio.Ui(GameAudio.UiCue.PauseOpen); return true;
    }
    public void Resume()
    {
        if (!IsOpen) return;
        IsOpen = false; ClearPage(); if (root) { Destroy(root.gameObject); root = null; }
        GamePause.Resume(); Cursor.lockState = previousLock; Cursor.visible = previousVisible;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }

    void ShowMain()
    {
        BuildPage(Page.Main, "pause.title", OptionsTop);
        menu.Add("pause.resume", () => GameText.UI("pause.resume"), Resume);
        menu.Add("pause.settings", () => GameText.UI("pause.settings"), ShowSettings);
        menu.Add("pause.controls", () => GameText.UI("pause.controls"), ShowControls);
        menu.Add("pause.mainMenu", () => GameText.UI("pause.mainMenu"), () => ShowConfirm(GoToMainMenu));
        menu.Add("pause.quit", () => GameText.UI("pause.quit"), () => ShowConfirm(QuitGame));
    }
    // Nine rows plus the Language label: the page sits higher than the others so Back stays on screen (360 reference units).
    const float SettingsTitleTop = 158, SettingsTop = 114;
    void ShowSettings()
    {
        BuildPage(Page.Settings, "pause.settings", SettingsTop - PixelUi.BodyLine - 4, SettingsTitleTop);
        Localized(Label("Language label", SettingsTop, 360, PixelUi.BodyLineHeight, PixelUi.Dim, false), () => GameText.Get(GameText.Settings, "language"));
        // The main menu's LanguageSelector does the switching (GameSettings.SetLanguage, applied at once and saved).
        var selectorObject = new GameObject("Language selector"); selectorObject.SetActive(false); selectorObject.transform.SetParent(pageRoot, false);
        var selector = selectorObject.AddComponent<LanguageSelector>();
        var english = menu.Add("lang.en", () => LanguageLabel("en", "lang.en"), null);
        var vietnamese = menu.Add("lang.vi", () => LanguageLabel("vi", "lang.vi"), null);
        selector.options = new[] { new LanguageSelector.Option { code = "en", button = english }, new LanguageSelector.Option { code = "vi", button = vietnamese } };
        selectorObject.SetActive(true);
        // One toggle: pressing it flips Hints (saved at once, like the language).
        var hints = menu.Add("settings.hints", HintsLabel, null);
        hints.onClick.AddListener(() => { GameSettings.SetHints(!GameSettings.HintsOn); menu.Refresh(); });
        var story = menu.Add("settings.storyScenes", GameSettings.StoryScenesLabel, null);
        story.onClick.AddListener(() => { GameSettings.SetSkipStoryScenes(!GameSettings.SkipStoryScenes); menu.Refresh(); });
        var retro = menu.Add("settings.retro", RetroLabel, null);
        retro.onClick.AddListener(() => { GameSettings.SetRetro(!GameSettings.RetroOn); menu.Refresh(); });
        menu.AddStepper("settings.brightness", () => GameSettings.BrightnessLabel(), GameSettings.StepBrightness);
        menu.AddStepper("settings.lightIntensity", () => GameSettings.LightIntensityLabel(), GameSettings.StepLightIntensity);
        menu.AddStepper("settings.nightLength", () => GameSettings.NightLengthLabel(), GameSettings.StepNightLength); // mid-night: keeps the hour (PrototypeNightManager)
        menu.Add("pause.back", () => GameText.UI("pause.back"), ShowMain);
    }
    static string RetroLabel() => GameText.UI("settings.retro") + ": " + GameText.UI(GameSettings.RetroOn ? "settings.on" : "settings.off");
    static string HintsLabel() => GameText.UI("settings.hints") + ": " + GameText.UI(GameSettings.HintsOn ? "settings.on" : "settings.off");
    // The keys, for a player who turned Hints off. Plain lines, then Back.
    const float ControlsTop = 64;
    static readonly string[] ControlKeys = { "controls.move", "controls.look", "controls.interact", "controls.breath", "controls.flashlight", "controls.blanket", "controls.resist", "controls.pause" };
    void ShowControls()
    {
        BuildPage(Page.Controls, "pause.controls", ControlsTop - ControlKeys.Length * PixelUi.BodyLine - 8); // lines hang from ControlsTop (above centre), Back under them
        for (int i = 0; i < ControlKeys.Length; i++) { string key = ControlKeys[i]; Localized(Label("Control " + i, ControlsTop - i * PixelUi.BodyLine, 440, PixelUi.BodyLineHeight, PixelUi.TextColor, false), () => GameText.UI(key)); }
        menu.Add("pause.back", () => GameText.UI("pause.back"), ShowMain);
    }
    static string LanguageLabel(string code, string key) => (GameSettings.CurrentLanguage == code ? "[x] " : "[ ] ") + GameText.Get(GameText.Settings, key);
    void ShowConfirm(Action onYes)
    {
        confirmed = onYes;
        bool night = phases.IsNightPhase || phases.State == BedroomPhase.NightLost || phases.State == BedroomPhase.NightWon;
        confirmKey = night ? "pause.confirmNight" : "pause.confirm";
        BuildPage(Page.Confirm, "pause.title", OptionsTop - 2 * PixelUi.BodyLine - 12);
        Localized(Label("Message", OptionsTop, 400, 2 * PixelUi.BodyLine, PixelUi.Alert, true), () => GameText.UI(confirmKey));
        menu.Add("pause.no", () => GameText.UI("pause.no"), ShowMain); // "No" first, so Enter never quits by accident
        menu.Add("pause.yes", () => GameText.UI("pause.yes"), () => confirmed?.Invoke());
    }

    // A page: the title at size 16 on the left, then one column of options at size 8, all on the darkened screen.
    void BuildPage(Page target, string titleKey, float optionsTop, float titleTop = TitleTop)
    {
        ClearPage(); page = target;
        pageRoot = PixelUi.Stretch(root, "Page " + target);
        var title = PixelUi.Text(Rect("Title", titleTop, 440, 40), font, PixelUi.Huge, PixelUi.TextColor, TextAlignmentOptions.TopLeft);
        Localized(title, () => GameText.UI(titleKey));
        menu = PixelMenu.Create(Rect("Options", optionsTop, 360, 0), font, RowHeight);
        menu.worksWhilePaused = true;
    }
    // Rects hang from the left edge, measured from the vertical centre so the menu stays centred at any aspect.
    RectTransform Rect(string name, float top, float width, float height)
    {
        var rt = PixelUi.Place(pageRoot, name, new Vector2(0, .5f), new Vector2(Left, top), new Vector2(width, height));
        rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(Left, top); return rt;
    }
    TMP_Text Label(string name, float top, float width, float height, Color color, bool wrap)
        => PixelUi.Text(Rect(name, top, width, height), font, PixelUi.Body, color, TextAlignmentOptions.TopLeft, wrap);
    void ClearPage() { if (pageRoot) { pageRoot.gameObject.SetActive(false); Destroy(pageRoot.gameObject); } pageRoot = null; menu = null; localized.Clear(); }
    void Localized(TMP_Text text, Func<string> value) { text.text = value(); localized.Add((text, value)); }
    void Relocalize(Locale _) { foreach (var (text, value) in localized) if (text) text.text = value(); if (menu) menu.Refresh(); }

    void GoToMainMenu()
    {
        IsOpen = false; GamePause.Resume(); Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
    }
    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
