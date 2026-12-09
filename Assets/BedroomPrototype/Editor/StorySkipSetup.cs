using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

// "Skip: intro and dialogue": the GameUI keys, the StorySkip component in the bedroom scene and the
// "Story scenes: Play / Skip" row in the main menu settings. Safe to run again.
public static class StorySkipSetup
{
    static readonly (string key, string en, string vi)[] Keys =
    {
        ("skip.hold", "Hold [Tab] to skip", "Giữ [Tab] để bỏ qua"),
        ("settings.storyScenes", "Story scenes", "Cảnh truyện"),
        ("settings.play", "Play", "Xem"),
        ("settings.skip", "Skip", "Bỏ qua"),
    };

    [MenuItem("Tools/Bedroom Prototype/Set Up Story Skip")]
    public static string Apply()
    {
        var table = LocalizationEditorSettings.GetStringTableCollection(GameText.GameUI);
        foreach (var (key, en, vi) in Keys)
        {
            if (table.SharedData.GetEntry(key) == null) table.SharedData.AddKey(key);
            ((StringTable)table.GetTable("en")).AddEntry(key, en); ((StringTable)table.GetTable("vi")).AddEntry(key, vi);
        }
        foreach (var t in table.StringTables) EditorUtility.SetDirty(t); EditorUtility.SetDirty(table.SharedData);

        var phases = Object.FindAnyObjectByType<BedroomPhaseController>();
        var skip = phases.ui.GetComponent<StorySkip>(); if (!skip) skip = phases.ui.gameObject.AddComponent<StorySkip>();
        skip.phases = phases; var pry = Object.FindAnyObjectByType<FacePryActivity>(FindObjectsInactive.Include); if (pry && pry.font) skip.font = pry.font;
        EditorUtility.SetDirty(skip);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(phases.gameObject.scene); EditorSceneManager.SaveScene(phases.gameObject.scene);
        return "keys " + Keys.Length + ", StorySkip on " + skip.gameObject.name + " (font " + (skip.font ? skip.font.name : "dialogue box") + "), " + MainMenuRow();
    }

    // Main menu: a Story scenes row like the Hints one (Play / Skip), right under it.
    static string MainMenuRow()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        try
        {
            var panel = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SettingsPanel>(true)).First(); var rows = (RectTransform)panel.rowsRoot;
            var existing = rows.Find("Row_StoryScenes"); if (existing) Object.DestroyImmediate(existing.gameObject);
            var hints = rows.Find("Row_Hints"); var row = Object.Instantiate(hints.gameObject, rows); row.name = "Row_StoryScenes"; row.transform.SetSiblingIndex(hints.GetSiblingIndex() + 1);
            Object.DestroyImmediate(row.GetComponent<HintsSelector>()); var selector = row.AddComponent<StorySelector>();
            var play = row.transform.Find("Control/On"); var skip = row.transform.Find("Control/Off"); play.name = "Play"; skip.name = "Skip";
            selector.playButton = play.GetComponent<Button>(); selector.skipButton = skip.GetComponent<Button>(); selector.rowLabel = row.transform.Find("Label").GetComponent<TMP_Text>();
            selector.playLabel = play.Find("Label").GetComponent<TMP_Text>(); selector.skipLabel = skip.Find("Label").GetComponent<TMP_Text>();
            float rowHeight = ((RectTransform)hints).rect.height; if (rowHeight < 1) rowHeight = 80;
            // Five rows of 64 with 10 between (was four with 16): 360 high, its top 10 under the title, Back 20 lower to stay clear.
            var layout = rows.GetComponent<VerticalLayoutGroup>(); if (layout) layout.spacing = 10;
            rows.sizeDelta = new Vector2(rows.sizeDelta.x, 360); rows.anchoredPosition = new Vector2(rows.anchoredPosition.x, -15);
            var back = (RectTransform)panel.transform.Find("BackButton"); if (back) back.anchoredPosition = new Vector2(back.anchoredPosition.x, -250);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "main menu row added (" + rows.childCount + " rows, row height " + rowHeight + ")";
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
}
