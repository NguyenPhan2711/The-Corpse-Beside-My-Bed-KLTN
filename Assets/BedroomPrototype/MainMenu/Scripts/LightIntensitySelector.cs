using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// The "Light intensity" row of the settings screen: < and > buttons and the value. Saved at once
// (GameSettings.SetLightIntensity). The label comes from the GameUI table (settings.lightIntensity).
public sealed class LightIntensitySelector : MonoBehaviour
{
    public Button lower, higher;
    public TMP_Text rowLabel, lowerLabel, higherLabel;
    void Awake() { lower.onClick.AddListener(() => GameSettings.StepLightIntensity(-1)); higher.onClick.AddListener(() => GameSettings.StepLightIntensity(1)); }
    void OnEnable() { LocalizationSettings.SelectedLocaleChanged += OnLocale; GameSettings.LightIntensityChanged += OnChanged; Refresh(); }
    void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= OnLocale; GameSettings.LightIntensityChanged -= OnChanged; }
    void OnLocale(Locale _) { Refresh(); }
    void OnChanged(float _) { Refresh(); }
    void Refresh() { rowLabel.text = GameSettings.LightIntensityLabel(false); lowerLabel.text = "<"; higherLabel.text = ">"; }
}
