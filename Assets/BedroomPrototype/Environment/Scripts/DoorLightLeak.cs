using UnityEngine;

/// Warm hallway light leaking round the closed bedroom door: thin gap strips, a glow on the floor
/// in front of the door and on the lower door. Purely visual. Drive <see cref="intensity"/> (0–1)
/// from code to dim or flicker it, e.g. while something stands outside the door.
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class DoorLightLeak : MonoBehaviour
{
    [Range(0, 1)] public float intensity = 1;
    public Color color = new Color(1f, .72f, .42f);
    [Min(0)] public float gapBrightness = 1.1f;
    [Min(0)] public float floorBrightness = .55f;
    [Min(0)] public float doorBrightness = .22f;
    [Tooltip("Thin additive strips inside the door gaps (top edge, latch side).")]
    public Renderer[] gapStrips;
    [Tooltip("Additive glow on the floor in front of the door.")]
    public Renderer[] floorGlows;
    [Tooltip("Additive glow on the lower door (moves with the door).")]
    public Renderer[] doorGlows;
    [Tooltip("Optional: the gap strips fade out while this hinge is rotated away from its closed pose.")]
    public Transform doorHinge;
    [Min(.1f)] public float gapsHiddenAtDegrees = 4;

    MaterialPropertyBlock block;
    Quaternion closedRotation;
    bool hasClosedRotation;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public float Intensity { get => intensity; set { intensity = Mathf.Clamp01(value); Apply(); } }

    void OnEnable() { CaptureClosed(); Apply(); }
    void OnValidate() { Apply(); }
    void LateUpdate() { Apply(); }

    void CaptureClosed()
    {
        if (doorHinge == null || hasClosedRotation) return;
        closedRotation = doorHinge.localRotation; hasClosedRotation = true;
    }

    public void Apply()
    {
        if (block == null) block = new MaterialPropertyBlock();
        float gapOpen = 1;
        if (doorHinge != null && hasClosedRotation)
            gapOpen = 1 - Mathf.Clamp01(Quaternion.Angle(doorHinge.localRotation, closedRotation) / gapsHiddenAtDegrees);
        float k = Mathf.Clamp01(intensity);
        Set(gapStrips, color * (gapBrightness * k * gapOpen));
        Set(floorGlows, color * (floorBrightness * k));
        Set(doorGlows, color * (doorBrightness * k));
    }

    void Set(Renderer[] renderers, Color c)
    {
        if (renderers == null) return;
        c.a = 1;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block); block.SetColor(BaseColor, c); r.SetPropertyBlock(block);
            r.enabled = c.maxColorComponent > .002f;
        }
    }
}
