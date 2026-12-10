using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

// Single owner of saved player settings. Add future settings (volume, mouse sensitivity) here as new keys.
public static class GameSettings
{
    // Shared with the PlayerPrefLocaleSelector in LocalizationSettings, which restores it on startup in any scene.
    public const string LanguageKey="settings.language";
    public const string DefaultLanguage="en";
    public static string Language=>PlayerPrefs.GetString(LanguageKey,DefaultLanguage);
    public static string CurrentLanguage=>LocalizationSettings.SelectedLocale!=null?LocalizationSettings.SelectedLocale.Identifier.Code:Language;
    public static bool SetLanguage(string code)
    {
        var locale=LocalizationSettings.AvailableLocales.GetLocale(code);
        if(locale==null)return false;
        LocalizationSettings.SelectedLocale=locale;PlayerPrefs.SetString(LanguageKey,code);PlayerPrefs.Save();return true;
    }

    // Hints: instructions, threat cues, objective list and control prompts. Off by default; the player turns them on in Settings.
    public const string HintsKey="settings.hints";
    public static event Action<bool> HintsChanged;
    public static bool HintsOn=>PlayerPrefs.GetInt(HintsKey,0)==1;
    public static void SetHints(bool on)
    {
        if(HintsOn==on)return;
        PlayerPrefs.SetInt(HintsKey,on?1:0);PlayerPrefs.Save();HintsChanged?.Invoke(on);
    }
    // Retro filter: low-res rendering plus colour dither on the bedroom view (RetroLook). On by default.
    public const string RetroKey="settings.retro";
    public static event Action<bool> RetroChanged;
    public static bool RetroOn=>PlayerPrefs.GetInt(RetroKey,1)==1;
    public static void SetRetro(bool on)
    {
        if(RetroOn==on)return;
        PlayerPrefs.SetInt(RetroKey,on?1:0);PlayerPrefs.Save();RetroChanged?.Invoke(on);
    }
    // Brightness: exposure on the game camera, 1 = the game's own look. Steps of 10 %.
    public const string BrightnessKey="settings.brightness";
    public const float MinBrightness=.6f,MaxBrightness=1.6f,BrightnessStep=.1f;
    public static event Action<float> BrightnessChanged;
    public static float Brightness=>Mathf.Clamp(PlayerPrefs.GetFloat(BrightnessKey,1),MinBrightness,MaxBrightness);
    public static void SetBrightness(float value)
    {
        value=Mathf.Clamp(Mathf.Round(value/BrightnessStep)*BrightnessStep,MinBrightness,MaxBrightness);if(Mathf.Approximately(Brightness,value))return;
        PlayerPrefs.SetFloat(BrightnessKey,value);PlayerPrefs.Save();BrightnessChanged?.Invoke(value);
    }
    public static void StepBrightness(int steps)=>SetBrightness(Brightness+steps*BrightnessStep);
    public static string BrightnessLabel(bool arrows=true)=>GameText.Get(GameText.Settings,"brightness")+": "+(arrows?"< ":"")+Mathf.RoundToInt(Brightness*100)+(arrows?"% >":"%");
    // Light intensity: a multiplier on every scene light and the ambient while the frame renders (SceneLightIntensity),
    // 1 = the game's own look. Separate from Brightness (camera exposure). Steps of 10 %, 50-200 %.
    public const string LightIntensityKey="settings.lightIntensity";
    public const float MinLightIntensity=.5f,MaxLightIntensity=2f,LightIntensityStep=.1f;
    public static event Action<float> LightIntensityChanged;
    public static float LightIntensity=>Mathf.Clamp(PlayerPrefs.GetFloat(LightIntensityKey,1),MinLightIntensity,MaxLightIntensity);
    public static void SetLightIntensity(float value)
    {
        value=Mathf.Clamp(Mathf.Round(value/LightIntensityStep)*LightIntensityStep,MinLightIntensity,MaxLightIntensity);if(Mathf.Approximately(LightIntensity,value))return;
        PlayerPrefs.SetFloat(LightIntensityKey,value);PlayerPrefs.Save();LightIntensityChanged?.Invoke(value);
    }
    public static void StepLightIntensity(int steps)=>SetLightIntensity(LightIntensity+steps*LightIntensityStep);
    public static string LightIntensityLabel(bool arrows=true)=>GameText.UI("settings.lightIntensity")+": "+(arrows?"< ":"")+Mathf.RoundToInt(LightIntensity*100)+(arrows?"% >":"%");
    // Story scenes: Play (default) or Skip. Skip passes the opening, every dialogue and the Day 1 laptop chat on its own (StorySkip).
    public const string StoryScenesKey="settings.storyScenes";
    public static event Action<bool> StoryScenesChanged;
    public static bool SkipStoryScenes=>PlayerPrefs.GetInt(StoryScenesKey,0)==1;
    public static void SetSkipStoryScenes(bool skip)
    {
        if(SkipStoryScenes==skip)return;
        PlayerPrefs.SetInt(StoryScenesKey,skip?1:0);PlayerPrefs.Save();StoryScenesChanged?.Invoke(skip);
    }
    public static string StoryScenesLabel()=>GameText.UI("settings.storyScenes")+": "+GameText.UI(SkipStoryScenes?"settings.skip":"settings.play");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics(){HintsChanged=null;RetroChanged=null;BrightnessChanged=null;LightIntensityChanged=null;StoryScenesChanged=null;}
}
