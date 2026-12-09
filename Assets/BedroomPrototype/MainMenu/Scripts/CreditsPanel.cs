using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// Main menu credits: one scrolling text page built from the GameUI table (credits.*), a heading over each section.
// It scrolls by itself after a moment; W/S, the arrows or the mouse wheel scroll it by hand. Escape or Back closes it.
public sealed class CreditsPanel : MonoBehaviour
{
    // Heading key, body key. Bodies are one entry per section, lines split by newlines.
    static readonly (string heading, string body)[] Sections =
    {
        ("credits.game", "credits.gameLines"),
        ("credits.advisor", "credits.advisorLines"),
        ("credits.audio", "credits.audioLines"),
        ("credits.art", "credits.artLines"),
        ("credits.font", "credits.fontLines"),
    };

    public Button backButton;
    [Tooltip("Masked area the text scrolls in.")] public RectTransform viewport;
    public TMP_Text body;
    public Color headingColor = new Color(.52f, .5f, .47f);
    [Tooltip("Pixels per second (canvas units) once the auto-scroll starts.")] public float scrollSpeed = 30;
    public float manualSpeed = 400, wheelStep = 60, autoScrollDelay = 1.5f, resumeAfterManual = 3;
    public InputAction closeAction = new InputAction("Close credits", InputActionType.Button, "<Keyboard>/escape");
    public bool IsOpen => gameObject.activeSelf;
    public float Scroll { get; private set; }
    public float MaxScroll => body && viewport ? Mathf.Max(0, body.preferredHeight - viewport.rect.height) : 0;
    Action closed; float autoAt;

    // The panel starts inactive in the scene, so Awake runs on the first Open.
    void Awake() { backButton.onClick.AddListener(Close); }
    void OnEnable() { closeAction.Enable(); LocalizationSettings.SelectedLocaleChanged += Relocalize; }
    void OnDisable() { closeAction.Disable(); LocalizationSettings.SelectedLocaleChanged -= Relocalize; }
    void OnDestroy() { closeAction.Dispose(); }
    void Relocalize(UnityEngine.Localization.Locale _) => Fill();

    public void Open(Action onClosed)
    {
        closed = onClosed; gameObject.SetActive(true); Fill(); SetScroll(0); autoAt = Time.unscaledTime + autoScrollDelay;
        MainMenuController.Select(backButton);
    }
    public void Close()
    {
        if (!IsOpen) return;
        gameObject.SetActive(false); var callback = closed; closed = null; callback?.Invoke();
    }

    void Update()
    {
        if (closeAction.WasPressedThisFrame()) { GameAudio.Ui(GameAudio.UiCue.Back); Close(); return; }
        float manual = 0; var keys = Keyboard.current; var mouse = Mouse.current;
        if (keys != null)
        {
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) manual += manualSpeed * Time.unscaledDeltaTime;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) manual -= manualSpeed * Time.unscaledDeltaTime;
        }
        if (mouse != null) { float wheel = mouse.scroll.ReadValue().y; if (Mathf.Abs(wheel) > .01f) manual -= Mathf.Sign(wheel) * wheelStep; }
        if (manual != 0) { SetScroll(Scroll + manual); autoAt = Time.unscaledTime + resumeAfterManual; }
        else if (Time.unscaledTime >= autoAt) SetScroll(Scroll + scrollSpeed * Time.unscaledDeltaTime);
    }

    void SetScroll(float value)
    {
        Scroll = Mathf.Clamp(value, 0, MaxScroll);
        if (body) body.rectTransform.anchoredPosition = new Vector2(body.rectTransform.anchoredPosition.x, Mathf.Round(Scroll)); // whole pixels: the pixel font stays crisp
    }

    public void Fill()
    {
        if (!body) return;
        var text = new StringBuilder(); string hex = ColorUtility.ToHtmlStringRGB(headingColor);
        foreach (var (heading, lines) in Sections)
        {
            if (text.Length > 0) text.Append("\n\n");
            text.Append("<color=#").Append(hex).Append('>').Append(GameText.UI(heading)).Append("</color>\n").Append(GameText.UI(lines));
        }
        body.text = text.ToString(); body.ForceMeshUpdate();
        body.rectTransform.sizeDelta = new Vector2(body.rectTransform.sizeDelta.x, Mathf.Ceil(body.preferredHeight));
        SetScroll(Scroll);
    }
}
