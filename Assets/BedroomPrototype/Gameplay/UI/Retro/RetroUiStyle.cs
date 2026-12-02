using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared look for full-screen bedroom UI (pause, game over, night survived): the same palette, 2px bevels and fonts
// as the laptop messenger (LaptopChatUI). Coordinates are in reference pixels (1280x720), top-left of the parent.
[Serializable]
public sealed class RetroUiStyle
{
    [Tooltip("Anything localized; must cover Vietnamese.")] public TMP_FontAsset textFont, textBoldFont;
    [Tooltip("Short ASCII labels and numbers.")] public TMP_FontAsset labelFont;
    public Color panel = Hex(0xBDB8A8), paper = Hex(0xFBF8EC), titleBar = Hex(0x2C305C), ink = Hex(0x1C1B18), alert = Hex(0x8C2F39);
    public Color bevelLight = Hex(0xEDE9DA), shade = Hex(0x6F6B5F), cream = Hex(0xF2EEDC);
    public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);

    // Overlay canvas scaled like the HUD, drawn above it.
    public static Canvas CreateCanvas(Transform parent, string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        return canvas;
    }
    public RectTransform Stretch(Transform parent, string name, Color? color = null)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (color.HasValue) { var img = rt.gameObject.AddComponent<Image>(); img.color = color.Value; }
        return rt;
    }
    // A window centred on screen; its children use top-left coordinates.
    public RectTransform CenteredBevel(Transform parent, string name, float w, float h, Color fill, bool raised)
    {
        var rt = Box(parent, name, 0, 0, w, h, fill); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = Vector2.zero;
        Edges(rt, w, h, raised); return rt;
    }
    public RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color? color = null)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y)); rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
        if (color.HasValue) { var img = rt.gameObject.AddComponent<Image>(); img.color = color.Value; img.raycastTarget = false; }
        return rt;
    }
    public RectTransform Bevel(Transform parent, string name, float x, float y, float w, float h, Color fill, bool raised)
    {
        var r = Box(parent, name, x, y, w, h, fill); Edges(r, w, h, raised); return r;
    }
    // 2px bevel: raised = light top-left, ink bottom-right with inner shade; sunken is the reverse (as in LaptopChatUI).
    public RectTransform Edges(Transform parent, float w, float h, bool raised)
    {
        var e = Box(parent, raised ? "Bevel raised" : "Bevel sunken", 0, 0, w, h);
        Color outerTL = raised ? bevelLight : shade, innerTL = raised ? bevelLight : ink, outerBR = raised ? ink : bevelLight, innerBR = raised ? shade : panel;
        Box(e, "T", 0, 0, w, 2, outerTL); Box(e, "L", 0, 0, 2, h, outerTL);
        Box(e, "B", 0, h - 2, w, 2, outerBR); Box(e, "R", w - 2, 0, 2, h, outerBR);
        if (!raised) { Box(e, "T2", 2, 2, w - 4, 2, innerTL); Box(e, "L2", 2, 2, 2, h - 4, innerTL); }
        else { Box(e, "B2", 2, h - 4, w - 4, 2, innerBR); Box(e, "R2", w - 4, 2, 2, h - 4, innerBR); }
        return e;
    }
    public TextMeshProUGUI Text(Transform parent, string name, float x, float y, float w, float h, string value, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, bool wrap = false)
    {
        var t = Box(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.fontSize = size; t.color = color; t.alignment = align; t.richText = false; t.raycastTarget = false; t.margin = Vector4.zero;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
        t.text = value ?? ""; return t;
    }
    // Bevelled push button. Hover or keyboard focus fills it with the title-bar colour; it sinks while pressed.
    public Button Button(Transform parent, string name, float x, float y, float w, float h, string label, Action onClick, float fontSize = 22)
    {
        var root = Box(parent, name, x, y, w, h, panel); var face = root.GetComponent<Image>(); face.raycastTarget = true;
        var raised = Edges(root, w, h, true); var sunken = Edges(root, w, h, false);
        var content = Box(root, "Content", 0, 0, w, h);
        var text = Text(content, "Label", 8, 0, w - 16, h, label, textBoldFont, fontSize, ink, TextAlignmentOptions.Center);
        var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = face; button.transition = Selectable.Transition.None;
        // A button created inside a non-interactable CanvasGroup already got the default "disabled" tint on enable; clear it.
        face.canvasRenderer.SetColor(Color.white);
        button.onClick.AddListener(() => onClick?.Invoke());
        var retro = root.gameObject.AddComponent<RetroButton>();
        retro.Setup(face, text, raised.gameObject, sunken.gameObject, content, panel, ink, titleBar, cream);
        return button;
    }
}
