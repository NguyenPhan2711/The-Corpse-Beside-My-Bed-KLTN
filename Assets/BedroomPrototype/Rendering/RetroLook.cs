using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// PS1/PS2 look for the bedroom view. The game camera renders at a low internal resolution (default 480x270, screen
// aspect) through URP's render scale, set for that one camera only (just before it renders), with point upscaling so
// the pixels stay crisp; RetroDitherFeature quantizes and dithers on that low-res grid. Every other camera (the
// laptop's own render-texture camera, the Scene view) keeps full resolution, the pixel HUD is an overlay canvas and
// stays sharp, and lights, cookies and post-processing are the same scene at fewer pixels. While the laptop is open
// the filter steps aside so the laptop screen looks exactly as before. Saved setting: GameSettings.RetroOn.
// Developer mode: F2 flips it.
[DefaultExecutionOrder(1000)]
public sealed class RetroLook : MonoBehaviour
{
    public RetroLookSettings settings;
    [Tooltip("Game camera (BedroomPhaseController.view).")] public Camera view;
    [Tooltip("While it is open the filter is off, so the laptop screen keeps its full resolution.")] public LaptopChatUI laptop;

    // Read by RetroDitherFeature.
    public static Camera DitherCamera { get; private set; }
    public static float DitherStrength { get; private set; }
    public static float DitherLevels { get; private set; } = 31;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { DitherCamera = null; DitherStrength = 0; DitherLevels = 31; }

    public bool IsOn { get; private set; }
    public float RenderScale { get; private set; } = 1;
    public Vector2Int InternalSize => new Vector2Int((int)(Screen.width * RenderScale), (int)(Screen.height * RenderScale));

    UniversalRenderPipelineAsset asset; float assetScale; UpscalingFilterSelection assetFilter;

    void Awake() { if (!view) { var phases = GetComponent<BedroomPhaseController>(); if (phases) view = phases.view; } }
    void OnEnable() { RenderPipelineManager.beginCameraRendering += BeforeCamera; }
    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeforeCamera;
        IsOn = false; if (DitherCamera == view) DitherCamera = null;
        RestoreAsset();
    }

    void LateUpdate()
    {
        var keyboard = Keyboard.current;
        if (DevMode.Enabled && keyboard != null && keyboard.f2Key.wasPressedThisFrame) GameSettings.SetRetro(!GameSettings.RetroOn);
        IsOn = settings && view && GameSettings.RetroOn && !(laptop && laptop.IsOpen);
        if (IsOn)
        {
            int height = Mathf.Max(1, Screen.height), want = Mathf.Max(16, settings.internalResolution.y);
            RenderScale = settings.integerScale ? 1f / Mathf.Max(1, Mathf.RoundToInt(height / (float)want)) : Mathf.Min(1, want / (float)height);
            RenderScale = Mathf.Max(.1f, RenderScale); // URP's minimum
            DitherCamera = view; DitherStrength = settings.ditherStrength; DitherLevels = (1 << Mathf.Clamp(settings.colorBits, 1, 8)) - 1;
        }
        else { RenderScale = 1; if (DitherCamera == view) DitherCamera = null; }
    }

    // Render scale is a pipeline-wide value, so it is set right before each camera renders: low for the game camera
    // while the filter is on, the asset's own value for every other camera. Restored when this component goes away.
    void BeforeCamera(ScriptableRenderContext context, Camera camera)
    {
        var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (!current) return;
        if (current != asset) { RestoreAsset(); asset = current; assetScale = current.renderScale; assetFilter = current.upscalingFilter; }
        bool low = IsOn && camera == view && RenderScale < 1;
        current.renderScale = low ? RenderScale : assetScale;
        current.upscalingFilter = low ? UpscalingFilterSelection.Point : assetFilter;
    }

    void RestoreAsset()
    {
        if (!asset) return;
        asset.renderScale = assetScale; asset.upscalingFilter = assetFilter; asset = null;
    }
}
