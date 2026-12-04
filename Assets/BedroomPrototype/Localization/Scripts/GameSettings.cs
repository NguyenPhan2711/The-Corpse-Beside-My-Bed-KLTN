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
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics(){HintsChanged=null;RetroChanged=null;}
}
