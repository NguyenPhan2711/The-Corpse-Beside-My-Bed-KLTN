using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// The "Retro filter: On / Off" row of the settings screen, like LanguageSelector: two buttons, the current one marked.
// Choosing one saves the setting at once (GameSettings.SetRetro). Texts come from the GameUI table.
public sealed class RetroSelector : MonoBehaviour
{
    public Button onButton, offButton;
    public TMP_Text rowLabel, onLabel, offLabel;
    void Awake() { onButton.onClick.AddListener(() => GameSettings.SetRetro(true)); offButton.onClick.AddListener(() => GameSettings.SetRetro(false)); }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += OnLocale; GameSettings.RetroChanged += OnRetro; Refresh(); }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= OnLocale; GameSettings.RetroChanged -= OnRetro; }
    void OnLocale(Locale _) { Refresh(); }
    void OnRetro(bool _) { Refresh(); }
    void Refresh()
    {
        rowLabel.text = GameText.UI("settings.retro"); onLabel.text = GameText.UI("settings.on"); offLabel.text = GameText.UI("settings.off");
        bool on = GameSettings.RetroOn;
        var onStyle = onButton.GetComponent<MenuSelectable>(); if (onStyle) onStyle.SetActiveChoice(on);
        var offStyle = offButton.GetComponent<MenuSelectable>(); if (offStyle) offStyle.SetActiveChoice(!on);
    }
}
