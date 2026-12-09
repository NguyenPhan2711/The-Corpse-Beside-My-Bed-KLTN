using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Settings > Brightness: an exposure change on the game camera (GameSettings.Brightness, 1 = the game's own look).
// Post-processing is only switched on while the setting is not 1 (BreathFeedback asks NeedsPostProcessing).
public sealed class ScreenBrightness : MonoBehaviour
{
    public Camera view;
    public static bool NeedsPostProcessing => !Mathf.Approximately(GameSettings.Brightness, 1);
    VolumeProfile profile; ColorAdjustments exposure; Volume volume; UniversalAdditionalCameraData cameraData;

    void Awake()
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.hideFlags = HideFlags.DontSave;
        exposure = profile.Add<ColorAdjustments>(true); exposure.postExposure.overrideState = true;
        var go = new GameObject("Brightness volume"); go.transform.SetParent(transform, false);
        volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 50; volume.sharedProfile = profile;
        if (view) cameraData = view.GetComponent<UniversalAdditionalCameraData>();
    }
    void OnEnable() { GameSettings.BrightnessChanged += Apply; Apply(GameSettings.Brightness); }
    void OnDisable() { GameSettings.BrightnessChanged -= Apply; }
    void OnDestroy() { if (profile) Destroy(profile); }
    void Apply(float brightness)
    {
        exposure.postExposure.value = Mathf.Log(Mathf.Max(.01f, brightness), 2);
        if (cameraData && NeedsPostProcessing) cameraData.renderPostProcessing = true; // BreathFeedback switches it back off when 1 again
    }
}
