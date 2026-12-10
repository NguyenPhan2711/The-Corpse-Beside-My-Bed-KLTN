using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared look for every non-laptop UI (HUD, dialogue, pause, game over, 6 AM): plain, dark and pixelated, laid out on a
// 640x360 reference and scaled by a whole number (PixelCanvas). Units below are reference pixels.
// Text uses the Tiny5 pixel font, which is only crisp at multiples of 8: Body (16) for anything to read, Tag (8) only for
// tiny labels, Title (24) and Huge (32) for headings and the clock. Every text gets a 1 px black outline and drop shadow.
public static class PixelUi
{
    public const int ReferenceHeight = 360;
    public const float Tag = 8, Body = 16, Title = 24, Huge = 32;
    // One line of body text: 18 units of glyph box plus 6 of air.
    public const float BodyLineHeight = 18, BodyLine = 24;
    // Keep lines no wider than this share of the screen.
    public const float MaxLineShare = .7f;
    public static readonly Color TextColor = Hex(0xF2EEE4), Dim = Hex(0x8C867A), Thought = Hex(0xC4BEB0), Alert = Hex(0xB0262C);
    public static readonly Color TruthName = Hex(0xD6BE80), MomName = Hex(0xD9A0A0), MeName = Hex(0xA9B8C8);
    public static readonly Color BoxFill = new Color(0, 0, 0, .85f), ThoughtFill = new Color(0, 0, 0, .65f), PauseDim = new Color(0, 0, 0, .65f);
    public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);

    // Whole-number UI scale: 3x at 1080p, 2x at 720p.
    public static int Scale => Mathf.Max(1, Screen.height / ReferenceHeight);

    // TMP line spacing that adds exactly `units` reference pixels between lines at the given size, keeping lines on the grid.
    public static float LineGap(float fontSize, float units) => units / (fontSize * .01f);

    public static Canvas CreateCanvas(Transform parent, string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = sortingOrder;
        go.AddComponent<PixelCanvas>();
        return canvas;
    }
    public static RectTransform Stretch(Transform parent, string name, Color? color = null)
    {
        var rt = New(parent, name); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (color.HasValue) Fill(rt, color.Value);
        return rt;
    }
    // A rect anchored and pivoted at `anchor` (0..1 on each axis), offset by `position` reference pixels.
    public static RectTransform Place(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color? color = null)
    {
        var rt = New(parent, name); rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y)); rt.sizeDelta = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
        if (color.HasValue) Fill(rt, color.Value);
        return rt;
    }
    public static Image Fill(RectTransform rt, Color color) { var img = rt.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false; return img; }

    public static TextMeshProUGUI Text(RectTransform rt, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, bool wrap = false)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        Style(t, font, size, color, align, wrap);
        t.text = "";
        return t;
    }
    // Applies the pixel look to an existing text (also used by the editor setup of the HUD).
    public static void Style(TMP_Text t, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, bool wrap)
    {
        if (font) { t.font = font; t.fontSharedMaterial = font.material; }
        t.fontSize = size; t.enableAutoSizing = false; t.color = color; t.alignment = align; t.fontStyle = FontStyles.Normal;
        t.richText = false; t.raycastTarget = false; t.margin = Vector4.zero; t.characterSpacing = 0; t.wordSpacing = 0;
        t.lineSpacing = LineGap(size, size <= Tag ? 3 : BodyLine - BodyLineHeight); t.extraPadding = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
        if (!t.GetComponent<PixelShadow>()) t.gameObject.AddComponent<PixelShadow>();
    }
    static RectTransform New(Transform parent, string name)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(parent, false); return rt;
    }
}
