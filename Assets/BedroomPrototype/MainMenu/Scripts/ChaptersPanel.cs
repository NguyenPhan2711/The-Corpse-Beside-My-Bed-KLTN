using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// Main menu > Chapters (for the demo): Day 1, Night 1, Day 2 ... Night 3, then Back. Always unlocked, nothing saved.
// Choosing one starts the game there (MainMenuController.PlayChapter -> ChapterSelect -> BedroomPhaseController.StartChapter).
// Texts come from the GameUI table (chapters.*). Escape or Back closes it.
public sealed class ChaptersPanel : MonoBehaviour
{
    [Serializable] public struct Entry { public Button button; public TMP_Text label; [Range(1, 3)] public int day; public bool night; }
    public Entry[] entries = new Entry[0];
    public Button backButton;
    public InputAction closeAction = new InputAction("Close chapters", InputActionType.Button, "<Keyboard>/escape");
    public bool IsOpen => gameObject.activeSelf;
    public Selectable FirstSelected => entries.Length > 0 ? entries[0].button : backButton;
    public event Action<int, bool> Chosen;
    Action closed;

    // The panel starts inactive in the scene, so Awake runs on the first Open.
    void Awake()
    {
        backButton.onClick.AddListener(Close);
        foreach (var e in entries) { var entry = e; entry.button.onClick.AddListener(() => Chosen?.Invoke(entry.day, entry.night)); }
    }
    void OnEnable() { closeAction.Enable(); LocalizationSettings.SelectedLocaleChanged += Relocalize; Fill(); }
    void OnDisable() { closeAction.Disable(); LocalizationSettings.SelectedLocaleChanged -= Relocalize; }
    void OnDestroy() { closeAction.Dispose(); }
    void Relocalize(UnityEngine.Localization.Locale _) => Fill();
    void Update() { if (closeAction.WasPressedThisFrame()) { GameAudio.Ui(GameAudio.UiCue.Back); Close(); } }

    public void Open(Action onClosed) { closed = onClosed; gameObject.SetActive(true); MainMenuController.Select(FirstSelected); }
    public void Close()
    {
        if (!IsOpen) return;
        gameObject.SetActive(false); var callback = closed; closed = null; callback?.Invoke();
    }
    public static string Key(int day, bool night) => "chapters." + (night ? "night" : "day") + day;
    void Fill() { foreach (var e in entries) if (e.label) e.label.text = GameText.UI(Key(e.day, e.night)); }
}
