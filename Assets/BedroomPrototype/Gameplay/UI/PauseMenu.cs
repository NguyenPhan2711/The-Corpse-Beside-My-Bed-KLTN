using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pause menu in the laptop's PS1/PS2 style. Escape or P opens it, but only when nothing else uses Escape:
// the desk view, the laptop, a dialogue or any modal keep their existing Escape behaviour. Not available during a
// jumpscare, the night result screens or the ending. Pausing stops scaled time, all audio and every gameplay update.
public sealed class PauseMenu : MonoBehaviour
{
    enum Page { Main, Settings, Confirm }
    public BedroomPhaseController phases;
    public RetroUiStyle style = new RetroUiStyle();
    [Tooltip("Main menu scene as listed in Build Settings.")] public string mainMenuScene = "MainMenu";
    public InputAction toggleAction = CreateToggle();
    public bool IsOpen { get; private set; }
    public Transform ButtonRoot => buttons ? buttons : transform;
    public string CurrentPage => page.ToString();

    Canvas canvas; RectTransform root, window, buttons; Page page; Action confirmed; string confirmKey;
    CursorLockMode previousLock; bool previousVisible;
    readonly List<(TMP_Text text, Func<string> value)> localized = new List<(TMP_Text, Func<string>)>();

    static InputAction CreateToggle() { var action = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape"); action.AddBinding("<Keyboard>/p"); return action; }
    void Awake() { canvas = RetroUiStyle.CreateCanvas(transform, "Pause canvas", 300); }
    void OnEnable() { toggleAction.Enable(); GamePause.MenuHandlesEscape = true; LocalizationSettings.SelectedLocaleChanged += Relocalize; }
    void OnDisable() { toggleAction.Disable(); GamePause.MenuHandlesEscape = false; LocalizationSettings.SelectedLocaleChanged -= Relocalize; if (IsOpen) Resume(); }
    void OnDestroy() { toggleAction.Dispose(); }

    // Pause is offered only where Escape has no other job.
    public bool CanOpen => !IsOpen && phases && phases.State != BedroomPhase.MorningDesk && phases.State != BedroomPhase.NightWon && phases.State != BedroomPhase.NightLost
        && !phases.ui.ModalOpen && !phases.JumpscareActive && !phases.EndingActive;

    void Update()
    {
        if (!toggleAction.WasPressedThisFrame()) return;
        if (!IsOpen) { if (CanOpen) Open(); return; }
        if (page != Page.Main) ShowMain(); else Resume();
    }

    public bool Open()
    {
        if (!CanOpen) return false;
        previousLock = Cursor.lockState; previousVisible = Cursor.visible;
        IsOpen = true; GamePause.Pause(); phases.ReleaseCursor();
        root = style.Stretch(canvas.transform, "Pause", new Color(0, 0, 0, .6f));
        ShowMain(); return true;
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
        var first = BuildPage(Page.Main, "pause.title", 4, out float y);
        AddButton(ref first, y, 0, "pause.resume", Resume);
        AddButton(ref first, y, 1, "pause.settings", ShowSettings);
        AddButton(ref first, y, 2, "pause.mainMenu", () => ShowConfirm(GoToMainMenu));
        AddButton(ref first, y, 3, "pause.quit", () => ShowConfirm(QuitGame));
        Select(first);
    }
    void ShowSettings()
    {
        var first = BuildPage(Page.Settings, "pause.settings", 4, out float y);
        Localized(style.Text(buttons, "Language label", 30, y, 320, 40, "", style.textBoldFont, 22, style.ink, TextAlignmentOptions.MidlineLeft), () => GameText.Get(GameText.Settings, "language"));
        // The main menu's LanguageSelector does the switching (GameSettings.SetLanguage, applied at once and saved).
        var selectorObject = new GameObject("Language selector"); selectorObject.SetActive(false); selectorObject.transform.SetParent(buttons, false);
        var selector = selectorObject.AddComponent<LanguageSelector>();
        var english = LanguageButton(ref first, y, 1, "en", "lang.en"); var vietnamese = LanguageButton(ref first, y, 2, "vi", "lang.vi");
        selector.options = new[] { new LanguageSelector.Option { code = "en", button = english }, new LanguageSelector.Option { code = "vi", button = vietnamese } };
        selectorObject.SetActive(true);
        AddButton(ref first, y, 3, "pause.back", ShowMain);
        Select(english);
    }
    Button LanguageButton(ref Button first, float y, int row, string code, string key)
    {
        var b = AddButton(ref first, y, row, null, null);
        var label = b.GetComponentInChildren<TMP_Text>();
        Localized(label, () => (GameSettings.CurrentLanguage == code ? "[x] " : "[ ] ") + GameText.Get(GameText.Settings, key));
        return b;
    }
    void ShowConfirm(Action onYes)
    {
        confirmed = onYes;
        bool night = phases.IsNightPhase || phases.State == BedroomPhase.NightLost || phases.State == BedroomPhase.NightWon;
        confirmKey = night ? "pause.confirmNight" : "pause.confirm";
        var first = BuildPage(Page.Confirm, "pause.title", 4, out float y);
        Localized(style.Text(buttons, "Message", 30, y, 320, 96, "", style.textFont, 21, style.alert, TextAlignmentOptions.Center, true), () => GameText.UI(confirmKey));
        AddButton(ref first, y, 2, "pause.no", ShowMain);
        AddButton(ref first, y, 3, "pause.yes", () => confirmed?.Invoke());
        Select(first); // "No" first, so Enter never quits by accident
    }

    // Window: raised panel, dark title bar, sunken paper area holding one column of buttons.
    Button BuildPage(Page target, string titleKey, int rows, out float top)
    {
        ClearPage(); page = target;
        float paperH = 24 + rows * 58, w = 400, h = 44 + paperH + 12;
        window = style.CenteredBevel(root, "Window", w, h, style.panel, true);
        var bar = style.Box(window, "Title bar", 4, 4, w - 8, 32, style.titleBar);
        Localized(style.Text(bar, "Title", 12, 0, w - 80, 32, "", style.textBoldFont, 20, style.cream, TextAlignmentOptions.MidlineLeft), () => GameText.UI(titleKey));
        for (int i = 0; i < 2; i++) style.Bevel(window, "Title bar button " + i, w - 34 - i * 28, 9, 22, 22, style.panel, true);
        buttons = style.Bevel(window, "Paper", 12, 44, w - 24, paperH, style.paper, false);
        top = 12; return null;
    }
    Button AddButton(ref Button first, float top, int row, string key, Action action)
    {
        var b = style.Button(buttons, key ?? "Option " + row, 28, top + row * 58, 320, 46, "", action);
        if (key != null) Localized(b.GetComponentInChildren<TMP_Text>(), () => GameText.UI(key));
        if (!first) first = b; return b;
    }
    void ClearPage() { if (window) Destroy(window.gameObject); window = null; buttons = null; localized.Clear(); }
    void Select(Selectable s) { if (s && EventSystem.current) EventSystem.current.SetSelectedGameObject(s.gameObject); }
    void Localized(TMP_Text text, Func<string> value) { text.text = value(); localized.Add((text, value)); }
    void Relocalize(Locale _) { foreach (var (text, value) in localized) if (text) text.text = value(); }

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
