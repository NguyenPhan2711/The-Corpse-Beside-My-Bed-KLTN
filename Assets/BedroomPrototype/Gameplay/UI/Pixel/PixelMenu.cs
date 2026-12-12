using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A vertical list of text options: the selected one in full colour with "> " in front, the others dimmed.
// Mouse hover and the keyboard (W/S or arrows, then E or Enter) both move the selection; clicking also works.
// Every option is a real Button, so code and the play-mode checks can still press it with onClick.
public sealed class PixelMenu : MonoBehaviour
{
    sealed class Option { public Button button, lower, higher; public TMP_Text label; public Func<string> text; public RectTransform rect; public Action<int> step; public string placedFor; public float placedWidth; }
    sealed class Hover : MonoBehaviour, IPointerEnterHandler
    {
        public PixelMenu menu; public int index;
        public void OnPointerEnter(PointerEventData e) { if (menu.options[index].button.IsInteractable()) menu.Move(index); }
    }
    // Stepper rows (and their "<" / ">" hit areas): right-click steps down, the mouse wheel steps up or down.
    sealed class StepInput : MonoBehaviour, IPointerClickHandler, IScrollHandler
    {
        public PixelMenu menu; public int index;
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Right) menu.StepAt(index, -1); }
        public void OnScroll(PointerEventData e) { if (e.scrollDelta.y > 0) menu.StepAt(index, 1); else if (e.scrollDelta.y < 0) menu.StepAt(index, -1); }
    }

    const string Caret = "> ", NoCaret = "  ";
    [Tooltip("Keep handling keys while the game is paused (the pause menu itself).")] public bool worksWhilePaused;
    [Tooltip("Size the menu to its widest option, so a centred menu stays centred as a block.")] public bool fitWidth;
    public float rowHeight = PixelUi.BodyLine, fontSize = PixelUi.Body;
    public Color selectedColor = PixelUi.TextColor, idleColor = PixelUi.Dim;
    public TMP_FontAsset font;
    [Tooltip("Menu sounds (GameAudio): hover, click, back, toggle.")] public bool sounds = true;
    public int Selected { get; private set; }
    public int Count => options.Count;
    public float Height { get; private set; }
    readonly List<Option> options = new List<Option>();
    int armedFrame;

    public static PixelMenu Create(RectTransform rect, TMP_FontAsset font, float rowHeight, bool fitWidth = false)
    {
        var menu = rect.gameObject.AddComponent<PixelMenu>();
        menu.font = font; menu.rowHeight = rowHeight; menu.fitWidth = fitWidth;
        return menu;
    }

    public Button Add(string name, Func<string> text, Action onClick)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(transform, false);
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0, 1);
        var hit = rt.gameObject.AddComponent<Image>(); hit.color = Color.clear; // invisible, but catches the mouse
        var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = hit; button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var cue = CueFor(name); button.onClick.AddListener(() => { Sound(cue); onClick?.Invoke(); });
        var labelRect = PixelUi.Stretch(rt, "Label");
        var label = PixelUi.Text(labelRect, font, fontSize, idleColor, TextAlignmentOptions.TopLeft, !fitWidth);
        var hover = rt.gameObject.AddComponent<Hover>(); hover.menu = this; hover.index = options.Count;
        options.Add(new Option { button = button, label = label, text = text, rect = rt });
        Selected = 0; armedFrame = Time.frameCount; Refresh();
        return button;
    }
    // An option with a value, shown as "Label: < value >". Left/right (A/D, arrows) step it down/up; with the mouse, clicking
    // the "<" half of the value steps down and the ">" half up (two invisible hit areas over the glyphs, placed in Refresh),
    // right-click steps down and the wheel steps either way. Clicking the label text still steps up.
    public Button AddStepper(string name, Func<string> text, Action<int> step)
    {
        var button = Add(name, text, () => { step(1); Refresh(); }); int index = options.Count - 1; var o = options[index]; o.step = step; // Add gives it the toggle sound (settings.*)
        o.lower = StepArea(o.rect, "Lower", index, -1); o.higher = StepArea(o.rect, "Higher", index, 1);
        var input = o.rect.gameObject.AddComponent<StepInput>(); input.menu = this; input.index = index;
        Refresh(); return button;
    }
    Button StepArea(RectTransform row, string name, int index, int direction)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(row, false);
        rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, .5f); rt.sizeDelta = Vector2.zero;
        var hit = rt.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = hit; button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => StepAt(index, direction));
        var input = rt.gameObject.AddComponent<StepInput>(); input.menu = this; input.index = index;
        return button;
    }
    // Steps a stepper row from the mouse: selects it, changes the value, plays the toggle sound.
    public void StepAt(int index, int direction)
    {
        if (index < 0 || index >= options.Count || options[index].step == null || !options[index].button.IsInteractable()) return;
        Move(index); options[index].step(direction); Refresh(); Sound(GameAudio.UiCue.Toggle);
    }
    // The "<" (down) and ">" (up) hit areas of a stepper row, for the checks. Null on other rows.
    public Button LowerArea(int index) => options[index].lower;
    public Button HigherArea(int index) => options[index].higher;
    public Button this[int index] => options[index].button;

    public void Select(int index)
    {
        if (options.Count == 0) return;
        Selected = Mathf.Clamp(index, 0, options.Count - 1); Refresh();
    }
    // Selection moved by the player (mouse or keys): the same, with the hover sound.
    void Move(int index) { int before = Selected; Select(index); if (Selected != before) Sound(GameAudio.UiCue.Hover); }
    void Sound(GameAudio.UiCue cue) { if (sounds) GameAudio.Ui(cue); }
    // Back/no options sound like going back, settings and languages like a switch, everything else like a click.
    static GameAudio.UiCue CueFor(string name)
    {
        string n = name.ToLowerInvariant();
        if (n.EndsWith("back") || n.EndsWith(".no")) return GameAudio.UiCue.Back;
        if (n.StartsWith("settings.") || n.StartsWith("lang.")) return GameAudio.UiCue.Toggle;
        return GameAudio.UiCue.Click;
    }

    // Re-reads the labels (after a language change, too) and lays the options out top to bottom.
    public void Refresh()
    {
        var rt = (RectTransform)transform;
        if (fitWidth)
        {
            float widest = 0;
            foreach (var o in options) widest = Mathf.Max(widest, o.label.GetPreferredValues(Caret + (o.text?.Invoke() ?? ""), 9999, 0).x);
            float w = Mathf.Ceil(widest); if (w % 2 > 0) w++;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
        }
        float y = 0, width = rt.rect.width;
        for (int i = 0; i < options.Count; i++)
        {
            var o = options[i]; bool on = i == Selected;
            string text = o.text?.Invoke() ?? "";
            o.label.text = (on ? Caret : NoCaret) + text;
            o.label.color = on ? selectedColor : idleColor;
            float h = rowHeight;
            if (!fitWidth && width > 0) h = Mathf.Max(rowHeight, Mathf.Ceil(o.label.GetPreferredValues(Caret + text, width, 0).y) + (rowHeight - PixelUi.BodyLineHeight));
            o.rect.anchoredPosition = new Vector2(0, -y); o.rect.sizeDelta = new Vector2(0, h);
            if (o.lower) PlaceStepAreas(o);
            y += h;
        }
        Height = y;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, y);
    }

    // The left half of the value ("<" up to its middle) steps down, the right half (to ">") steps up; a few pixels of slack each side.
    static void PlaceStepAreas(Option o)
    {
        const float Slack = 4;
        string shown = o.label.text; o.placedFor = shown; o.placedWidth = o.label.rectTransform.rect.width;
        int open = -1, close = -1;
        if (o.label.isActiveAndEnabled) { o.label.ForceMeshUpdate(); open = LastGlyph(o.label, '<'); close = LastGlyph(o.label, '>'); }
        if (open <= 0 || close <= open) { o.lower.gameObject.SetActive(false); o.higher.gameObject.SetActive(false); return; }
        var chars = o.label.textInfo.characterInfo;
        float X(float labelX) => o.rect.InverseTransformPoint(o.label.transform.TransformPoint(new Vector3(labelX, 0, 0))).x + o.rect.pivot.x * o.rect.rect.width;
        float left = X(chars[open].bottomLeft.x) - Slack, right = X(chars[close].topRight.x) + Slack, middle = (X(chars[open].topRight.x) + X(chars[close].bottomLeft.x)) / 2;
        Place((RectTransform)o.lower.transform, left, middle); Place((RectTransform)o.higher.transform, middle, right);
    }
    // Index in TMP's character list (not the string: Vietnamese text can hold combining marks, so the two can differ).
    public static int LastGlyph(TMP_Text label, char glyph)
    {
        var info = label.textInfo; for (int i = info.characterCount - 1; i >= 0; i--) if (info.characterInfo[i].character == glyph) return i;
        return -1;
    }
    static void Place(RectTransform rt, float from, float to) { rt.gameObject.SetActive(true); rt.anchoredPosition = new Vector2(from, 0); rt.sizeDelta = new Vector2(Mathf.Max(1, to - from), 0); }

    void OnEnable() { armedFrame = Time.frameCount; }

    // Keys are read in LateUpdate: an option chosen with E then never also reaches gameplay this frame
    // (gameplay reads input in Update), and a menu built this frame ignores the key that opened it.
    void LateUpdate()
    {
        // The hit areas follow the glyphs: placed again whenever a stepper's text or width changed since they were placed.
        foreach (var o in options) if (o.lower && (o.placedFor != o.label.text || !Mathf.Approximately(o.placedWidth, o.label.rectTransform.rect.width))) PlaceStepAreas(o);
        var events = EventSystem.current;
        // Clicking leaves the button selected in the EventSystem, which would let Enter press it a second time.
        if (events && events.currentSelectedGameObject && events.currentSelectedGameObject.transform.parent == transform) events.SetSelectedGameObject(null);
        var keys = Keyboard.current;
        if (keys == null || options.Count == 0 || Time.frameCount <= armedFrame || (GamePause.IsPaused && !worksWhilePaused)) return;
        if (!options[Selected].button.IsInteractable()) return;
        if (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame) Move((Selected + options.Count - 1) % options.Count);
        else if (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame) Move((Selected + 1) % options.Count);
        else if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
        { armedFrame = Time.frameCount; options[Selected].button.onClick.Invoke(); }
        else if (options[Selected].step != null && (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame)) { options[Selected].step(-1); Refresh(); Sound(GameAudio.UiCue.Toggle); }
        else if (options[Selected].step != null && (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)) { options[Selected].step(1); Refresh(); Sound(GameAudio.UiCue.Toggle); }
    }
}
