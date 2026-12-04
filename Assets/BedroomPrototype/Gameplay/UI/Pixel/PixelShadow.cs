using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 1 px black outline plus a 1 px drop shadow (down-right, just outside the outline) for pixel-font text. The bitmap
// font shader has no outline or underlay, so each one is a copy of the text drawn just behind it as a sibling, kept in
// step every frame (text, typing reveal, layout, alpha).
[DisallowMultipleComponent, RequireComponent(typeof(TextMeshProUGUI))]
public sealed class PixelShadow : MonoBehaviour
{
    static readonly Vector2[] Offsets =
    {
        new Vector2(2, -2),                                                    // drop shadow
        new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(0, -1), // outline
        new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1),
    };
    public Color color = Color.black;
    TextMeshProUGUI source; TextMeshProUGUI[] copies;

    void Awake()
    {
        source = GetComponent<TextMeshProUGUI>();
        copies = new TextMeshProUGUI[Offsets.Length];
        for (int i = 0; i < copies.Length; i++)
        {
            var go = new GameObject(name + " (shadow)", typeof(RectTransform), typeof(LayoutElement));
            go.hideFlags = HideFlags.DontSave;
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            go.transform.SetParent(transform.parent, false);
            go.transform.SetSiblingIndex(transform.GetSiblingIndex());
            copies[i] = go.AddComponent<TextMeshProUGUI>(); copies[i].raycastTarget = false;
            go.SetActive(isActiveAndEnabled);
        }
        Sync();
    }
    void OnEnable() { if (copies == null) return; foreach (var c in copies) if (c) c.gameObject.SetActive(true); Sync(); }
    void OnDisable() { if (copies == null) return; foreach (var c in copies) if (c) c.gameObject.SetActive(false); }
    void OnDestroy() { if (copies == null) return; foreach (var c in copies) if (c) Destroy(c.gameObject); }
    void LateUpdate() { Sync(); }

    public void Sync()
    {
        if (copies == null || !source) return;
        var c0 = color; c0.a *= source.color.a;
        RectTransform from = source.rectTransform;
        for (int i = 0; i < copies.Length; i++)
        {
            var copy = copies[i]; if (!copy) continue;
            // Keep every copy directly behind its text even if siblings were reordered.
            if (copy.transform.parent != transform.parent) copy.transform.SetParent(transform.parent, false);
            int index = transform.GetSiblingIndex(), at = copy.transform.GetSiblingIndex();
            if (at > index) copy.transform.SetSiblingIndex(index);
            copy.enabled = source.enabled;
            if (copy.font != source.font) { copy.font = source.font; copy.fontSharedMaterial = source.fontSharedMaterial; }
            copy.fontSize = source.fontSize; copy.fontStyle = source.fontStyle; copy.alignment = source.alignment;
            copy.textWrappingMode = source.textWrappingMode; copy.overflowMode = source.overflowMode; copy.richText = source.richText;
            copy.margin = source.margin; copy.lineSpacing = source.lineSpacing; copy.characterSpacing = source.characterSpacing; copy.wordSpacing = source.wordSpacing;
            copy.maxVisibleCharacters = source.maxVisibleCharacters;
            if (copy.text != source.text) copy.text = source.text;
            copy.color = c0;
            RectTransform to = copy.rectTransform;
            to.anchorMin = from.anchorMin; to.anchorMax = from.anchorMax; to.pivot = from.pivot; to.sizeDelta = from.sizeDelta;
            to.anchoredPosition = from.anchoredPosition + Offsets[i]; to.localScale = from.localScale; to.localRotation = from.localRotation;
        }
    }
}
