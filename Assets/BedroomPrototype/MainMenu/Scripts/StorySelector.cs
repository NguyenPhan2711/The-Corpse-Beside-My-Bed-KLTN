using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// The "Story scenes: Play / Skip" row of the settings screen, like HintsSelector: two buttons, the current one marked.
// Choosing one saves the setting at once (GameSettings.SetSkipStoryScenes). Texts come from the GameUI table.
public sealed class StorySelector : MonoBehaviour
{
    public Button playButton, skipButton;
    public TMP_Text rowLabel, playLabel, skipLabel;
    void Awake() { playButton.onClick.AddListener(() => GameSettings.SetSkipStoryScenes(false)); skipButton.onClick.AddListener(() => GameSettings.SetSkipStoryScenes(true)); }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += OnLocale; GameSettings.StoryScenesChanged += OnStory; Refresh(); }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= OnLocale; GameSettings.StoryScenesChanged -= OnStory; }
    void OnLocale(Locale _) { Refresh(); }
    void OnStory(bool _) { Refresh(); }
    void Refresh()
    {
        rowLabel.text = GameText.UI("settings.storyScenes"); playLabel.text = GameText.UI("settings.play"); skipLabel.text = GameText.UI("settings.skip");
        bool skip = GameSettings.SkipStoryScenes;
        var playStyle = playButton.GetComponent<MenuSelectable>(); if (playStyle) playStyle.SetActiveChoice(!skip);
        var skipStyle = skipButton.GetComponent<MenuSelectable>(); if (skipStyle) skipStyle.SetActiveChoice(skip);
    }
}
