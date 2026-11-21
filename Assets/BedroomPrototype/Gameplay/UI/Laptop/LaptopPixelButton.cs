using UnityEngine;
using UnityEngine.EventSystems;

// Retro button feedback: dotted ring on hover, bevel flips while pressed. Clicks go through the Button component.
public sealed class LaptopPixelButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public GameObject raised, sunken, focusRing;
    [Tooltip("Moved down-right by one screen pixel while pressed.")] public RectTransform content;
    bool hover, down; Vector2 contentRest; bool restCaptured;
    public void OnPointerEnter(PointerEventData e) { hover = true; Apply(); }
    public void OnPointerExit(PointerEventData e) { hover = false; down = false; Apply(); }
    public void OnPointerDown(PointerEventData e) { down = true; Apply(); }
    public void OnPointerUp(PointerEventData e) { down = false; Apply(); }
    void OnDisable() { hover = down = false; Apply(); }
    void Apply()
    {
        if (raised) raised.SetActive(!down);
        if (sunken) sunken.SetActive(down);
        if (focusRing) focusRing.SetActive(hover || down);
        if (content) { if (!restCaptured) { contentRest = content.anchoredPosition; restCaptured = true; } content.anchoredPosition = contentRest + (down ? new Vector2(2, -2) : Vector2.zero); }
    }
}
