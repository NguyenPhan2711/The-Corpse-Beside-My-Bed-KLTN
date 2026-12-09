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
    sealed class Option { public Button button; public TMP_Text label; public Func<string> text; public RectTransform rect; public Action<int> step; }
    sealed class Hover : MonoBehaviour, IPointerEnterHandler
    {
        public PixelMenu menu; public int index;
        public void OnPointerEnter(PointerEventData e) { if (menu.options[index].button.IsInteractable()) menu.Move(index); }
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
    // An option with a value: left/right (A/D, arrows) step it down/up, pressing it steps it up.
    public Button AddStepper(string name, Func<string> text, Action<int> step)
    {
        var button = Add(name, text, () => { step(1); Refresh(); }); options[options.Count - 1].step = step; return button; // Add gives it the toggle sound (settings.*)
    }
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
            y += h;
        }
        Height = y;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, y);
    }

    void OnEnable() { armedFrame = Time.frameCount; }

    // Keys are read in LateUpdate: an option chosen with E then never also reaches gameplay this frame
    // (gameplay reads input in Update), and a menu built this frame ignores the key that opened it.
    void LateUpdate()
    {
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
