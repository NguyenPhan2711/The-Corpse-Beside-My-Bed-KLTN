using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Lets the mouse click the laptop canvas while it is shown on the 3D screen: the screen position is traced
// onto the screen quad and converted to a pixel of the render texture before the normal UI raycast runs.
public sealed class LaptopScreenRaycaster : GraphicRaycaster
{
    public LaptopChatUI laptop;
    public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
    {
        if (!laptop || !laptop.IsOpen) return;
        var canvas = GetComponent<Canvas>();
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) { base.Raycast(eventData, resultAppendList); return; }
        if (!laptop.TryMapScreenPoint(eventData.position, out var screenPixel)) return;
        var original = eventData.position;
        eventData.position = screenPixel;
        try { base.Raycast(eventData, resultAppendList); }
        finally { eventData.position = original; }
    }
}
