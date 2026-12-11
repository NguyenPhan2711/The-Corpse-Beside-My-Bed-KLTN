using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// The "Night length: Short 2 min / Medium 3 min / Normal 5 min" row of the settings screen, like RetroSelector with three
// buttons, the current one marked. Choosing one saves it at once (GameSettings.SetNightLength). Texts: GameUI table.
public sealed class NightLengthSelector : MonoBehaviour
{
    [Tooltip("Short, Medium, Normal.")] public Button[] buttons = new Button[3];
    public TMP_Text rowLabel; public TMP_Text[] labels = new TMP_Text[3];
    void Awake() { for (int i = 0; i < buttons.Length; i++) { var option = (GameSettings.NightLengthOption)i; buttons[i].onClick.AddListener(() => GameSettings.SetNightLength(option)); } }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += OnLocale; GameSettings.NightLengthChanged += OnChanged; Refresh(); }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= OnLocale; GameSettings.NightLengthChanged -= OnChanged; }
    void OnLocale(Locale _) { Refresh(); }
    void OnChanged(GameSettings.NightLengthOption _) { Refresh(); }
    void Refresh()
    {
        rowLabel.text = GameText.UI("settings.nightLength"); var current = (int)GameSettings.NightLength;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (labels[i]) labels[i].text = GameSettings.NightLengthName((GameSettings.NightLengthOption)i);
            var style = buttons[i].GetComponent<MenuSelectable>(); if (style) style.SetActiveChoice(i == current);
        }
        SameSize();
    }
    // The three texts shrink to fit their buttons (set up with auto-size, DemoPassSetup); all take the smallest size, so they match.
    void SameSize()
    {
        float smallest = float.MaxValue;
        foreach (var t in labels) if (t) { t.enableAutoSizing = true; t.ForceMeshUpdate(); smallest = Mathf.Min(smallest, t.fontSize); }
        if (smallest == float.MaxValue) return;
        foreach (var t in labels) if (t) { t.enableAutoSizing = false; t.fontSize = smallest; }
    }
}
