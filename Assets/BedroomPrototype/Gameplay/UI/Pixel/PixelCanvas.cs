using UnityEngine;
using UnityEngine.UI;

// Pixel-perfect scale for a screen-space canvas: constant pixel size with scale factor max(1, floor(height / 270)),
// re-applied whenever the resolution changes. Lines, boxes and the pixel font then stay blocky and sharp.
[RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
public sealed class PixelCanvas : MonoBehaviour
{
    CanvasScaler scaler; int appliedHeight = -1;
    public int AppliedScale { get; private set; }
    void OnEnable() { appliedHeight = -1; Apply(); }
    void Update() { if (Screen.height != appliedHeight) Apply(); }
    void Apply()
    {
        if (!scaler) scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.referencePixelsPerUnit = 100;
        AppliedScale = PixelUi.Scale; scaler.scaleFactor = AppliedScale; appliedHeight = Screen.height;
        GetComponent<Canvas>().pixelPerfect = true;
    }
}
