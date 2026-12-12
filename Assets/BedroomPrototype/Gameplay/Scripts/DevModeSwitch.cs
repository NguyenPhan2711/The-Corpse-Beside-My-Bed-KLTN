using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Toggles DevMode with F1 and shows a tiny "DEV  F7 skip night" tag in the bottom-right corner while it is on ("DEV OFF" for a moment
// after turning it off). Does nothing outside the editor and development builds.
public sealed class DevModeSwitch : MonoBehaviour
{
    [Tooltip("Tiny5 pixel font (PixelFontBuilder).")] public TMP_FontAsset font;
    public InputAction toggle = new InputAction("Developer mode", InputActionType.Button, "<Keyboard>/f1");
    [Min(0)] public float offTagSeconds = 1.5f;
    // Developer-only help (never seen by players): the debug keys that work everywhere.
    public const string OnText = "DEV  F7 skip night";
    TMP_Text tag; float offUntil = -1;
    public bool TagVisible => tag && tag.gameObject.activeSelf;
    public string TagText => tag ? tag.text : "";

    void OnEnable() { if (!DevMode.Allowed) return; toggle.Enable(); DevMode.Changed += OnChanged; }
    void OnDisable() { toggle.Disable(); DevMode.Changed -= OnChanged; }
    void OnDestroy() { toggle.Dispose(); }
    void Update()
    {
        if (!DevMode.Allowed) return;
        if (toggle.WasPressedThisFrame()) DevMode.Enabled = !DevMode.Enabled;
        if (tag) { bool show = DevMode.Enabled || Time.unscaledTime < offUntil; if (tag.gameObject.activeSelf != show) tag.gameObject.SetActive(show); }
    }
    void OnChanged(bool on)
    {
        if (!tag)
        {
            var canvas = PixelUi.CreateCanvas(transform, "Developer mode canvas", 1000);
            canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().enabled = false;
            tag = PixelUi.Text(PixelUi.Place(canvas.transform, "DEV tag", new Vector2(1, 0), new Vector2(-2, 1), new Vector2(120, 9)), font, PixelUi.Tag, PixelUi.Alert, TextAlignmentOptions.BottomRight);
        }
        tag.text = on ? OnText : "DEV OFF"; offUntil = on ? -1 : Time.unscaledTime + offTagSeconds;
        tag.gameObject.SetActive(true);
    }
}
