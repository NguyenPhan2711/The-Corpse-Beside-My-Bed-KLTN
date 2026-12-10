using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// The "Brightness" row of the settings screen: darker / brighter buttons and the value. Saved at once
// (GameSettings.SetBrightness). The label comes from the Settings table.
public sealed class BrightnessSelector : MonoBehaviour
{
    public Button darker, brighter;
    public TMP_Text rowLabel, darkerLabel, brighterLabel;
    void Awake() { darker.onClick.AddListener(() => GameSettings.StepBrightness(-1)); brighter.onClick.AddListener(() => GameSettings.StepBrightness(1)); }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += OnLocale; GameSettings.BrightnessChanged += OnChanged; Refresh(); }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= OnLocale; GameSettings.BrightnessChanged -= OnChanged; }
    void OnLocale(Locale _) { Refresh(); }
    void OnChanged(float _) { Refresh(); }
    void Refresh() { rowLabel.text = GameSettings.BrightnessLabel(false); /* the < > buttons sit next to it */ darkerLabel.text = "<"; brighterLabel.text = ">"; }
}
