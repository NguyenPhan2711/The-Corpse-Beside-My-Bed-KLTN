using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Retro button feedback shared by mouse and keyboard: hovering selects the button (like MenuSelectable), the selected
// button is filled with the title-bar colour, and the bevel flips while pressed (like LaptopPixelButton).
[RequireComponent(typeof(Button))]
public sealed class RetroButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    Image face; TMP_Text label; GameObject raised, sunken; RectTransform content; Vector2 contentRest;
    Color idleFill, idleText, focusFill, focusText; bool focused, down;
    public void Setup(Image face, TMP_Text label, GameObject raised, GameObject sunken, RectTransform content, Color idleFill, Color idleText, Color focusFill, Color focusText)
    {
        this.face = face; this.label = label; this.raised = raised; this.sunken = sunken; this.content = content; contentRest = content.anchoredPosition;
        this.idleFill = idleFill; this.idleText = idleText; this.focusFill = focusFill; this.focusText = focusText; Apply();
    }
    public void SetLabelColor(Color idle) { idleText = idle; Apply(); }
    void OnEnable() { focused = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject; down = false; Apply(); }
    public void OnSelect(BaseEventData e) { focused = true; Apply(); }
    public void OnDeselect(BaseEventData e) { focused = false; down = false; Apply(); }
    public void OnPointerEnter(PointerEventData e) { if (EventSystem.current && GetComponent<Button>().interactable) EventSystem.current.SetSelectedGameObject(gameObject); }
    public void OnPointerExit(PointerEventData e) { down = false; Apply(); }
    public void OnPointerDown(PointerEventData e) { down = true; Apply(); }
    public void OnPointerUp(PointerEventData e) { down = false; Apply(); }
    void Apply()
    {
        if (!face) return;
        face.color = focused ? focusFill : idleFill; label.color = focused ? focusText : idleText;
        raised.SetActive(!down); sunken.SetActive(down);
        content.anchoredPosition = contentRest + (down ? new Vector2(2, -2) : Vector2.zero);
    }
}
