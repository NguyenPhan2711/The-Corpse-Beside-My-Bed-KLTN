using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// The "Hints: On / Off" row of the settings screen, like LanguageSelector: two buttons, the current one marked.
// Choosing one saves the setting at once (GameSettings.SetHints). Texts come from the GameUI table.
public sealed class HintsSelector : MonoBehaviour
{
    public Button onButton, offButton;
    public TMP_Text rowLabel, onLabel, offLabel;
    void Awake() { onButton.onClick.AddListener(() => GameSettings.SetHints(true)); offButton.onClick.AddListener(() => GameSettings.SetHints(false)); }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += OnLocale; GameSettings.HintsChanged += OnHints; Refresh(); }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= OnLocale; GameSettings.HintsChanged -= OnHints; }
    void OnLocale(Locale _) { Refresh(); }
    void OnHints(bool _) { Refresh(); }
    void Refresh()
    {
        rowLabel.text = GameText.UI("settings.hints"); onLabel.text = GameText.UI("settings.on"); offLabel.text = GameText.UI("settings.off");
        bool on = GameSettings.HintsOn;
        var onStyle = onButton.GetComponent<MenuSelectable>(); if (onStyle) onStyle.SetActiveChoice(on);
        var offStyle = offButton.GetComponent<MenuSelectable>(); if (offStyle) offStyle.SetActiveChoice(!on);
    }
}
