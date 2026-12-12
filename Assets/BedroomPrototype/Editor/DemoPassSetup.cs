using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

// T21 demo pass: the text keys, the main menu "Night length" settings row (three choices, like Retro filter), and the
// "Chapters" button under Play with its list (Day 1 ... Night 3, Back). Safe to run again.
public static class DemoPassSetup
{
    const string MenuScene = "Assets/Scenes/MainMenu.unity";
    static readonly (string key, string en, string vi)[] UiKeys =
    {
        ("settings.nightLength", "Night length", "Độ dài đêm"),
        ("settings.nightLength.short", "Short 2 min", "Ngắn 2 phút"),
        ("settings.nightLength.medium", "Medium 3 min", "Vừa 3 phút"),
        ("settings.nightLength.normal", "Normal 5 min", "Đầy đủ 5 phút"),
        ("chapters.title", "Chapters", "Chọn chương"),
        ("chapters.day1", "Day 1", "Ngày 1"), ("chapters.night1", "Night 1", "Đêm 1"),
        ("chapters.day2", "Day 2", "Ngày 2"), ("chapters.night2", "Night 2", "Đêm 2"),
        ("chapters.day3", "Day 3", "Ngày 3"), ("chapters.night3", "Night 3", "Đêm 3"),
    };
    static readonly (string key, string en, string vi)[] MenuKeys = { ("chapters", "Chapters", "Chọn chương") };

    [MenuItem("Tools/Bedroom Prototype/Set Up Demo Pass (T21)")]
    public static string Apply()
    {
        AddKeys(GameText.GameUI, UiKeys); AddKeys(GameText.Menu, MenuKeys); AssetDatabase.SaveAssets();
        var log = new StringBuilder("keys " + (UiKeys.Length + MenuKeys.Length) + "; ");
        var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Additive);
        try
        {
            var controller = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MainMenuController>(true)).First();
            log.Append(NightLengthRow(controller.settings)).Append("; ").Append(ChaptersButton(controller)).Append("; ").Append(ChaptersPanelPage(controller));
            EditorUtility.SetDirty(controller); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
        return log.ToString();
    }

    static void AddKeys(string tableName, IEnumerable<(string key, string en, string vi)> keys)
    {
        var table = LocalizationEditorSettings.GetStringTableCollection(tableName);
        foreach (var (key, en, vi) in keys)
        {
            if (table.SharedData.GetEntry(key) == null) table.SharedData.AddKey(key);
            ((StringTable)table.GetTable("en")).AddEntry(key, en); ((StringTable)table.GetTable("vi")).AddEntry(key, vi);
        }
        foreach (var t in table.StringTables) EditorUtility.SetDirty(t); EditorUtility.SetDirty(table.SharedData);
    }

    // A copy of the Retro filter row with a third button; the button texts shrink to fit (Vietnamese is the longest).
    static string NightLengthRow(SettingsPanel panel)
    {
        var rows = (RectTransform)panel.rowsRoot;
        var existing = rows.Find("Row_NightLength"); if (existing) Object.DestroyImmediate(existing.gameObject);
        var retro = rows.Find("Row_Retro"); var row = Object.Instantiate(retro.gameObject, rows); row.name = "Row_NightLength"; row.transform.SetAsLastSibling();
        Object.DestroyImmediate(row.GetComponent<RetroSelector>()); var selector = row.AddComponent<NightLengthSelector>();
        var control = row.transform.Find("Control"); var first = control.Find("On"); var second = control.Find("Off");
        var third = Object.Instantiate(second.gameObject, control).transform;
        first.name = "Short"; second.name = "Medium"; third.name = "Normal";
        var buttons = new[] { first, second, third };
        var label = row.transform.Find("Label"); var labelLayout = label.GetComponent<LayoutElement>();
        float labelWidth = labelLayout ? Mathf.Max(labelLayout.preferredWidth, labelLayout.minWidth) : 200;
        var hl = control.GetComponent<HorizontalLayoutGroup>(); float spacing = hl ? hl.spacing : 0;
        float buttonWidth = Mathf.Floor((rows.sizeDelta.x - labelWidth - 3 * spacing - (row.GetComponent<HorizontalLayoutGroup>()?.spacing ?? 0)) / 3);
        selector.buttons = buttons.Select(b => b.GetComponent<Button>()).ToArray(); selector.rowLabel = label.GetComponent<TMP_Text>();
        selector.labels = buttons.Select(b => b.Find("Label").GetComponent<TMP_Text>()).ToArray();
        foreach (var b in buttons)
        {
            var le = b.GetComponent<LayoutElement>(); if (le) { le.preferredWidth = buttonWidth; le.minWidth = Mathf.Min(le.minWidth, buttonWidth); }
            ((RectTransform)b).sizeDelta = new Vector2(buttonWidth, ((RectTransform)b).sizeDelta.y);
            var t = b.Find("Label").GetComponent<TMP_Text>(); float size = t.fontSize; t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = Mathf.Round(size * .5f);
            var loc = t.GetComponent<LocalizeStringEvent>(); if (loc) Object.DestroyImmediate(loc);
        }
        { var loc = label.GetComponent<LocalizeStringEvent>(); if (loc) Object.DestroyImmediate(loc); }
        // Grow the rows block and keep the title and Back clear of it (as the Light intensity row did).
        var layout = rows.GetComponent<VerticalLayoutGroup>(); float gap = layout ? layout.spacing : 10, height = 0; foreach (RectTransform r in rows) height += r.sizeDelta.y; height += gap * (rows.childCount - 1);
        rows.sizeDelta = new Vector2(rows.sizeDelta.x, height);
        var title = (RectTransform)panel.transform.Find("Title"); var back = (RectTransform)panel.transform.Find("BackButton");
        float top = rows.anchoredPosition.y + height / 2, bottom = rows.anchoredPosition.y - height / 2;
        if (title) title.anchoredPosition = new Vector2(title.anchoredPosition.x, Mathf.Max(title.anchoredPosition.y, top + 8 + title.sizeDelta.y / 2));
        if (back) back.anchoredPosition = new Vector2(back.anchoredPosition.x, Mathf.Min(back.anchoredPosition.y, bottom - 16 - back.sizeDelta.y / 2));
        return "night length row (" + rows.childCount + " rows, " + height + " px, buttons " + buttonWidth + " px; title y " + (title ? title.anchoredPosition.y : 0) + ", back y " + (back ? back.anchoredPosition.y : 0) + ")";
    }

    // "Chapters" right under Play: a copy of the Settings button; the column grows downwards so its top stays put.
    static string ChaptersButton(MainMenuController controller)
    {
        var column = (RectTransform)controller.playButton.transform.parent;
        var old = column.Find("ChaptersButton"); if (old) Object.DestroyImmediate(old.gameObject);
        var button = Object.Instantiate(controller.settingsButton.gameObject, column); button.name = "ChaptersButton";
        button.transform.SetSiblingIndex(controller.playButton.transform.GetSiblingIndex() + 1);
        button.GetComponentInChildren<LocalizeStringEvent>(true).StringReference.SetReference(GameText.Menu, "chapters");
        var layout = column.GetComponent<VerticalLayoutGroup>();
        if (layout)
        {
            float needed = layout.padding.vertical + layout.spacing * (column.childCount - 1); foreach (RectTransform child in column) needed += LayoutUtility.GetPreferredHeight(child);
            float grow = needed - column.sizeDelta.y;
            if (grow > 0) { column.sizeDelta = new Vector2(column.sizeDelta.x, needed); column.anchoredPosition -= new Vector2(0, grow * column.pivot.y); }
        }
        controller.chaptersButton = button.GetComponent<Button>();
        return "Chapters button (column " + column.sizeDelta.y + " px at y " + column.anchoredPosition.y + ")";
    }

    // The list page: a copy of the settings page (title, Back) with its rows replaced by six entries made from Back.
    static string ChaptersPanelPage(MainMenuController controller)
    {
        var settingsPanel = controller.settings;
        var old = settingsPanel.transform.parent.Find("ChaptersPanel"); if (old) Object.DestroyImmediate(old.gameObject);
        var panelGo = Object.Instantiate(settingsPanel.gameObject, settingsPanel.transform.parent); panelGo.name = "ChaptersPanel"; panelGo.SetActive(false);
        Object.DestroyImmediate(panelGo.GetComponent<SettingsPanel>());
        var rows = (RectTransform)panelGo.transform.Find("Rows"); Object.DestroyImmediate(rows.gameObject);
        panelGo.transform.Find("Title").GetComponent<LocalizeStringEvent>().StringReference.SetReference(GameText.Menu, "chapters");
        var back = (RectTransform)panelGo.transform.Find("BackButton"); back.anchoredPosition = new Vector2(back.anchoredPosition.x, -250);
        var title = (RectTransform)panelGo.transform.Find("Title"); title.anchoredPosition = new Vector2(title.anchoredPosition.x, 220);

        var list = (RectTransform)new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup)).transform; list.SetParent(panelGo.transform, false);
        list.anchorMin = list.anchorMax = list.pivot = new Vector2(.5f, .5f);
        var vl = list.GetComponent<VerticalLayoutGroup>(); vl.spacing = 4; vl.childAlignment = TextAnchor.UpperCenter; vl.childControlWidth = vl.childControlHeight = false; vl.childForceExpandWidth = vl.childForceExpandHeight = false;
        var order = new[] { (1, false), (1, true), (2, false), (2, true), (3, false), (3, true) };
        var entries = new List<ChaptersPanel.Entry>(); float rowHeight = 52;
        foreach (var (day, night) in order)
        {
            var item = (RectTransform)Object.Instantiate(back.gameObject, list).transform; item.name = "Chapter_" + (night ? "Night" : "Day") + day;
            item.sizeDelta = new Vector2(back.sizeDelta.x, rowHeight);
            var le = item.GetComponent<LayoutElement>(); if (le) { le.preferredHeight = rowHeight; le.minHeight = Mathf.Min(le.minHeight, rowHeight); }
            var labelText = item.GetComponentInChildren<TMP_Text>(true); var loc = labelText.GetComponent<LocalizeStringEvent>(); if (loc) Object.DestroyImmediate(loc);
            labelText.text = (night ? "Night " : "Day ") + day;
            entries.Add(new ChaptersPanel.Entry { button = item.GetComponent<Button>(), label = labelText, day = day, night = night });
        }
        float height = order.Length * rowHeight + (order.Length - 1) * vl.spacing;
        list.sizeDelta = new Vector2(back.sizeDelta.x, height); list.anchoredPosition = new Vector2(0, (220 - title.sizeDelta.y / 2 - 12 + (-250 + back.sizeDelta.y / 2 + 12)) / 2);
        var panel = panelGo.AddComponent<ChaptersPanel>(); panel.entries = entries.ToArray(); panel.backButton = back.GetComponent<Button>();
        controller.chapters = panel;
        return "Chapters page (" + entries.Count + " entries, list " + height + " px at y " + list.anchoredPosition.y + ")";
    }
}
