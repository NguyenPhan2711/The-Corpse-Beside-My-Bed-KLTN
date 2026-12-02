using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Applies the PS1/PS2 pixel look (PixelUi) to the bedroom HUD in the open scene: integer-scaled 480x270 canvas,
// Tiny5 everywhere at 8/16, 1 px shadows, no boxes behind HUD text, and the dialogue box from the mockup
// (Docs/UI_Pixel_Mockup.png). Dev-only debug panels move to their own canvas so they keep their old size.
// Safe to run again. The laptop has its own canvas and is not touched.
public static class PixelHudSetup
{
    static readonly string[] DebugPanels = { "UnderBedDebug", "DoorEncounterDebug", "WindowEncounterDebug", "NarrativeDebugPanel" };

    [MenuItem("Tools/Bedroom/Apply pixel HUD layout")]
    public static string Apply()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontBuilder.AssetPath);
        if (!font) return "Build the Tiny5 pixel font first (Tools/Bedroom/Build Tiny5 pixel font).";
        var ui = Object.FindAnyObjectByType<BedroomGameUI>(FindObjectsInactive.Include);
        if (!ui) return "No BedroomGameUI in the open scene.";
        var hud = ui.prompt.canvas.rootCanvas.transform;

        // Debug panels: their own canvas with the old 1280x720 scaling, above the HUD.
        var debugCanvas = hud.parent.Find("BedroomDebugHUD");
        if (!debugCanvas)
        {
            var go = new GameObject("BedroomDebugHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = hud.gameObject.layer; go.transform.SetParent(hud.parent, false); go.transform.SetSiblingIndex(hud.GetSiblingIndex() + 1);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 150;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1280, 720); s.matchWidthOrHeight = .5f;
            debugCanvas = go.transform;
        }
        foreach (var name in DebugPanels) { var panel = hud.Find(name); if (panel) panel.SetParent(debugCanvas, false); }

        // HUD canvas: constant pixel size, whole-number scale (PixelCanvas keeps it updated at runtime).
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 4; scaler.referencePixelsPerUnit = 100;
        hud.GetComponent<Canvas>().pixelPerfect = true;
        if (!hud.GetComponent<PixelCanvas>()) hud.gameObject.AddComponent<PixelCanvas>();

        var bottom = new Vector2(.5f, 0); var topLeft = new Vector2(0, 1); var topRight = new Vector2(1, 1);
        Text(hud, "InteractionPrompt", font, bottom, new Vector2(0, 20), new Vector2(464, 12), TextAlignmentOptions.Bottom, false, 1);
        Text(hud, "OpeningLookHint", font, bottom, new Vector2(0, 20), new Vector2(464, 12), TextAlignmentOptions.Bottom, false, .75f);
        var checklist = (RectTransform)hud.Find("MorningChecklist");
        Object.DestroyImmediate(checklist.GetComponent<Image>()); // no box behind the objective list
        Place(checklist, topLeft, new Vector2(8, -8), new Vector2(240, 140));
        Text(checklist, "Tasks", font, topLeft, Vector2.zero, new Vector2(240, 140), TextAlignmentOptions.TopLeft, true, 1);
        Text(hud, "DayAndNightClock", font, topRight, new Vector2(-8, -8), new Vector2(240, 10), TextAlignmentOptions.TopRight, false, 1);
        Text(hud, "OpeningObjective", font, topRight, new Vector2(-8, -22), new Vector2(240, 30), TextAlignmentOptions.TopRight, true, 1);
        Text(hud, "SeenIntroductionSkip", font, topRight, new Vector2(-8, -22), new Vector2(240, 10), TextAlignmentOptions.TopRight, false, 1, PixelUi.Dim);
        Text(hud, "Crosshair", font, new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 8), TextAlignmentOptions.Center, false, 1);
        Text(hud, "UnderBedCue", font, bottom, new Vector2(0, 36), new Vector2(464, 20), TextAlignmentOptions.Bottom, true, 1);
        Text(hud, "DoorEncounterCue", font, bottom, new Vector2(0, 60), new Vector2(464, 20), TextAlignmentOptions.Bottom, true, 1);
        Text(hud, "WindowEncounterCue", font, bottom, new Vector2(0, 84), new Vector2(464, 20), TextAlignmentOptions.Bottom, true, 1);
        var corpseCue = hud.Find("CorpseDefenseCue").GetComponent<TextMeshProUGUI>(); // keeps its relative anchors
        Restyle(corpseCue, font, PixelUi.Small, TextAlignmentOptions.Center, true, 1);

        SetupModal(hud, font);
        SetupDialogue(ui, font);

        foreach (var behaviour in new MonoBehaviour[] { ui.pauseMenu, ui.nightScreens })
            if (behaviour) { var so = new SerializedObject(behaviour); so.FindProperty("font").objectReferenceValue = font; so.ApplyModifiedPropertiesWithoutUndo(); }

        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        EditorSceneManager.SaveScene(ui.gameObject.scene);
        return "Pixel HUD applied and scene saved: " + ui.gameObject.scene.path;
    }

    static void SetupDialogue(BedroomGameUI ui, TMP_FontAsset font)
    {
        var box = (RectTransform)ui.dialoguePanel.transform;
        foreach (var c in new Component[] { box.GetComponent<Outline>(), box.GetComponent<VerticalLayoutGroup>(), box.GetComponent<ContentSizeFitter>() }) if (c) Object.DestroyImmediate(c);
        var fill = box.GetComponent<Image>(); fill.sprite = null; fill.type = Image.Type.Simple; fill.color = PixelUi.BoxFill;
        box.anchorMin = new Vector2(0, 0); box.anchorMax = new Vector2(1, 0); box.pivot = new Vector2(.5f, 0);
        box.anchoredPosition = new Vector2(0, 8); box.sizeDelta = new Vector2(-16, 56);

        var top = Rule(box, "RuleTop", 1); var bottom = Rule(box, "RuleBottom", 0);
        top.SetSiblingIndex(0); bottom.SetSiblingIndex(1);

        Restyle(ui.dialogueSpeaker, font, PixelUi.Small, TextAlignmentOptions.TopLeft, false, 1, keepRichText: true);
        Restyle(ui.dialogueText, font, PixelUi.Small, TextAlignmentOptions.TopLeft, true, 1, keepRichText: true);
        foreach (var t in new[] { ui.dialogueSpeaker.rectTransform, ui.dialogueText.rectTransform, (RectTransform)ui.dialogueChoiceRoot })
        { t.anchorMin = new Vector2(0, 1); t.anchorMax = Vector2.one; t.pivot = new Vector2(.5f, 1); t.sizeDelta = new Vector2(-16, 9); }
        ui.dialogueSpeaker.rectTransform.anchoredPosition = new Vector2(0, -7);
        ui.dialogueText.rectTransform.anchoredPosition = new Vector2(0, -21);
        var choiceLayout = ui.dialogueChoiceRoot.GetComponent<VerticalLayoutGroup>(); if (choiceLayout) Object.DestroyImmediate(choiceLayout);

        // Blinking down-triangle (5-3-1 px) with a 1 px shadow, bottom-right of the box. Replaces the old text hints.
        var old = box.Find("ContinueIndicator"); if (old) Object.DestroyImmediate(old.gameObject);
        var mark = box.Find("ContinueMark"); if (mark) Object.DestroyImmediate(mark.gameObject);
        var markRect = Rect(box, "ContinueMark", new Vector2(1, 0), new Vector2(-8, 6), new Vector2(6, 4));
        for (int pass = 0; pass < 2; pass++)
            for (int row = 0; row < 3; row++)
            {
                int width = 5 - row * 2;
                var px = Rect(markRect, (pass == 0 ? "Shadow " : "Row ") + row, new Vector2(0, 1), new Vector2(row + pass * 1, -row - pass), new Vector2(width, 1));
                var img = px.gameObject.AddComponent<Image>(); img.color = pass == 0 ? Color.black : PixelUi.TextColor; img.raycastTarget = false;
            }
        markRect.gameObject.SetActive(false);

        var so = new SerializedObject(ui);
        so.FindProperty("dialogueContinue").objectReferenceValue = markRect.gameObject;
        var rules = so.FindProperty("dialogueRules"); rules.arraySize = 2;
        rules.GetArrayElementAtIndex(0).objectReferenceValue = top.gameObject; rules.GetArrayElementAtIndex(1).objectReferenceValue = bottom.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        ui.speakers = new[]
        {
            new DialogueSpeakerStyle { id = "TheTruth", displayName = "THE TRUTH", nameColor = PixelUi.TruthName, textColor = PixelUi.TextColor },
            new DialogueSpeakerStyle { id = "Mom", displayName = "MOM", nameColor = PixelUi.MomName, textColor = PixelUi.TextColor },
            new DialogueSpeakerStyle { id = "Protagonist", displayName = "ME", nameColor = PixelUi.MeName, textColor = PixelUi.TextColor },
            new DialogueSpeakerStyle { id = "Narration", displayName = "NARRATION", nameColor = PixelUi.Dim, textColor = PixelUi.TextColor },
            new DialogueSpeakerStyle { id = "Thought", displayName = "", nameColor = PixelUi.Dim, textColor = PixelUi.Thought, hideName = true },
        };
        EditorUtility.SetDirty(ui);
    }

    // Prototype text window (only used when no laptop is assigned): plain dark box, no grey buttons.
    static void SetupModal(Transform hud, TMP_FontAsset font)
    {
        var panel = (RectTransform)hud.Find("ModalOverlay/PrototypePanel");
        panel.sizeDelta = new Vector2(360, 220);
        var img = panel.GetComponent<Image>(); img.sprite = null; img.color = PixelUi.BoxFill;
        var layout = panel.GetComponent<VerticalLayoutGroup>(); layout.padding = new RectOffset(8, 8, 8, 8); layout.spacing = 4;
        Pref(panel.Find("Title"), 20); Restyle(panel.Find("Title").GetComponent<TextMeshProUGUI>(), font, PixelUi.Medium, TextAlignmentOptions.TopLeft, false, 1);
        Pref(panel.Find("Body"), 96); Restyle(panel.Find("Body").GetComponent<TextMeshProUGUI>(), font, PixelUi.Small, TextAlignmentOptions.TopLeft, true, 1);
        var replies = panel.Find("ReplyButtons"); Pref(replies, 60);
        var replyLayout = replies.GetComponent<VerticalLayoutGroup>(); if (replyLayout) replyLayout.spacing = 2;
        foreach (var button in new[] { replies.Find("ReplyTemplate"), panel.Find("ClosePanel") })
        {
            Pref(button, 14); button.GetComponent<Image>().color = Color.clear;
            var label = button.Find("Label").GetComponent<TextMeshProUGUI>();
            Restyle(label, font, PixelUi.Small, TextAlignmentOptions.MidlineLeft, false, 1);
            label.rectTransform.offsetMin = Vector2.zero; label.rectTransform.offsetMax = Vector2.zero;
        }
    }

    static RectTransform Rule(RectTransform box, string name, float edge)
    {
        var existing = box.Find(name); if (existing) Object.DestroyImmediate(existing.gameObject);
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(Image)).transform; rt.SetParent(box, false);
        rt.gameObject.layer = box.gameObject.layer;
        rt.anchorMin = new Vector2(0, edge); rt.anchorMax = new Vector2(1, edge); rt.pivot = new Vector2(.5f, edge);
        rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(0, 1);
        var img = rt.GetComponent<Image>(); img.color = PixelUi.Dim; img.raycastTarget = false;
        return rt;
    }
    static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(parent, false);
        rt.gameObject.layer = parent.gameObject.layer; Place(rt, anchor, position, size); return rt;
    }
    static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = position; rt.sizeDelta = size;
    }
    static void Pref(Transform t, float height) { var le = t.GetComponent<LayoutElement>(); if (le) { le.preferredHeight = le.minHeight = height; } }
    static void Text(Transform parent, string name, TMP_FontAsset font, Vector2 anchor, Vector2 position, Vector2 size, TextAlignmentOptions align, bool wrap, float alpha, Color? color = null)
    {
        var t = parent.Find(name).GetComponent<TextMeshProUGUI>();
        Place(t.rectTransform, anchor, position, size);
        Restyle(t, font, PixelUi.Small, align, wrap, alpha, color);
    }
    static void Restyle(TMP_Text t, TMP_FontAsset font, float size, TextAlignmentOptions align, bool wrap, float alpha, Color? color = null, bool keepRichText = true)
    {
        bool rich = t.richText;
        var c = color ?? PixelUi.TextColor; c.a = alpha;
        PixelUi.Style(t, font, size, c, align, wrap);
        if (keepRichText) t.richText = rich;
        EditorUtility.SetDirty(t);
    }
}
