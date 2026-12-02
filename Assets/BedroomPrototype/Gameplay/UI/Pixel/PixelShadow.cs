using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 1 px black drop shadow (down-right) for pixel-font text. The bitmap font shader has no underlay, so the shadow is a
// copy of the text drawn just behind it as a sibling, kept in step every frame (text, typing reveal, layout, alpha).
[DisallowMultipleComponent, RequireComponent(typeof(TextMeshProUGUI))]
public sealed class PixelShadow : MonoBehaviour
{
    public Vector2 offset = new Vector2(1, -1);
    public Color color = Color.black;
    TextMeshProUGUI source, shadow;

    void Awake()
    {
        source = GetComponent<TextMeshProUGUI>();
        var go = new GameObject(name + " (shadow)", typeof(RectTransform), typeof(LayoutElement));
        go.hideFlags = HideFlags.DontSave;
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        go.transform.SetParent(transform.parent, false);
        go.transform.SetSiblingIndex(transform.GetSiblingIndex());
        shadow = go.AddComponent<TextMeshProUGUI>(); shadow.raycastTarget = false;
        go.SetActive(isActiveAndEnabled);
        Sync();
    }
    void OnEnable() { if (shadow) { shadow.gameObject.SetActive(true); Sync(); } }
    void OnDisable() { if (shadow) shadow.gameObject.SetActive(false); }
    void OnDestroy() { if (shadow) Destroy(shadow.gameObject); }
    void LateUpdate() { Sync(); }

    public void Sync()
    {
        if (!shadow || !source) return;
        // Keep the shadow directly behind its text even if siblings were reordered.
        int index = transform.GetSiblingIndex(), shadowIndex = shadow.transform.GetSiblingIndex();
        if (shadow.transform.parent != transform.parent) shadow.transform.SetParent(transform.parent, false);
        if (shadowIndex != index - 1) shadow.transform.SetSiblingIndex(shadowIndex < index ? index - 1 : index);
        shadow.enabled = source.enabled;
        if (shadow.font != source.font) { shadow.font = source.font; shadow.fontSharedMaterial = source.fontSharedMaterial; }
        shadow.fontSize = source.fontSize; shadow.fontStyle = source.fontStyle; shadow.alignment = source.alignment;
        shadow.textWrappingMode = source.textWrappingMode; shadow.overflowMode = source.overflowMode; shadow.richText = source.richText;
        shadow.margin = source.margin; shadow.lineSpacing = source.lineSpacing; shadow.characterSpacing = source.characterSpacing; shadow.wordSpacing = source.wordSpacing;
        shadow.maxVisibleCharacters = source.maxVisibleCharacters;
        if (shadow.text != source.text) shadow.text = source.text;
        var c = color; c.a *= source.color.a; shadow.color = c;
        RectTransform from = source.rectTransform, to = shadow.rectTransform;
        to.anchorMin = from.anchorMin; to.anchorMax = from.anchorMax; to.pivot = from.pivot; to.sizeDelta = from.sizeDelta;
        to.anchoredPosition = from.anchoredPosition + offset; to.localScale = from.localScale; to.localRotation = from.localRotation;
    }
}
