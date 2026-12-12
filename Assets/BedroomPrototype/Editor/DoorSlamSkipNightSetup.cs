using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Tables;

// "Door slam + dev skip night" (T15). Puts Story/Door_Slam on every door config (played as the retreat slams the door
// shut; Door_Bang stays on the door thrown open), adds the Door_Slam credits to the in-game Credits page, and adds the
// developer buttons "Skip night (win)", "Morning Day 2" and "Morning Day 3" to the F6 Narrative debug panel, right
// after Start Night 1/2/3. Safe to run again.
public static class DoorSlamSkipNightSetup
{
    const string Slam = "Assets/BedroomPrototype/Audios/Story/Door_Slam.wav";
    static readonly string[] CreditLines =
    {
        "\"Computer Mouse Clicks\" by YOH (freesound.org) - CC0 - via ESC-50",
    };

    [MenuItem("Tools/Bedroom Prototype/Door Slam + Dev Skip Night")]
    public static string Apply()
    {
        var log = new List<string> { Configs(), Credits(), Buttons() };
        EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
        return string.Join("; ", log);
    }

    static string Configs()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Slam); if (!clip) return "Door_Slam.wav missing";
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:DoorEncounterConfig"))
        {
            var cfg = AssetDatabase.LoadAssetAtPath<DoorEncounterConfig>(AssetDatabase.GUIDToAssetPath(guid));
            cfg.doorSlam = clip; cfg.doorSlamVolume = 1; EditorUtility.SetDirty(cfg); n++;
        }
        return "Door_Slam (" + clip.length.ToString("F2") + " s) on " + n + " door configs";
    }

    static string Credits()
    {
        var ui = LocalizationEditorSettings.GetStringTableCollection(GameText.GameUI); int added = 0;
        foreach (var code in new[] { "en", "vi" })
        {
            var table = (StringTable)ui.GetTable(code); var entry = table.GetEntry("credits.audioLines"); if (entry == null) continue;
            var text = entry.Value;
            foreach (var line in CreditLines) if (!text.Contains(line)) { text = text.TrimEnd('\n') + "\n" + line; added++; }
            entry.Value = text; EditorUtility.SetDirty(table);
        }
        return "credits: " + added + " lines added (EN+VI)";
    }

    static string Buttons()
    {
        var hud = Object.FindAnyObjectByType<NarrativeDebugHUD>(FindObjectsInactive.Include); if (!hud) return "no NarrativeDebugHUD";
        var panel = (RectTransform)hud.panel.transform;
        var after = panel.Find("Start Night 3 introduction"); if (!after) return "no Start Night 3 button";
        var template = after.GetComponent<UnityEngine.UI.Button>(); int index = after.GetSiblingIndex(), added = 0;
        var buttons = new (string name, UnityAction call)[] { ("Skip night (win)", hud.SkipNight), ("Morning Day 2", hud.MorningDay2), ("Morning Day 3", hud.MorningDay3) };
        foreach (var (name, call) in buttons)
        {
            index++;
            var existing = panel.Find(name);
            var button = existing ? existing.GetComponent<UnityEngine.UI.Button>() : Object.Instantiate(template, panel);
            if (!existing) { button.name = name; panel.sizeDelta += new Vector2(0, 50); added++; }
            button.transform.SetSiblingIndex(index);
            button.GetComponentInChildren<TMP_Text>(true).text = name;
            while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
            UnityEventTools.AddPersistentListener(button.onClick, call);
            EditorUtility.SetDirty(button);
        }
        EditorUtility.SetDirty(panel); EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        return "F6 buttons: " + added + " added (" + string.Join(", ", buttons.Select(b => b.name)) + ")";
    }
}
