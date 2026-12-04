using UnityEngine;

// Tuning for the PS1/PS2 look (RetroLook + RetroDitherFeature). One asset: Rendering/RetroLookSettings.asset.
[CreateAssetMenu(menuName = "Bedroom Prototype/Retro Look Settings", fileName = "RetroLookSettings")]
public sealed class RetroLookSettings : ScriptableObject
{
    [Tooltip("Internal render size of the game camera. The height sets the pixel size; the width follows the screen's aspect ratio.")]
    public Vector2Int internalResolution = new Vector2Int(480, 270);
    [Tooltip("Round the upscale to a whole number (every low-res pixel the same size on screen). The internal height then lands near, not exactly on, the value above on screens that aren't a multiple of it (720p: 240).")]
    public bool integerScale = true;
    [Tooltip("Bits per colour channel after quantizing (5 = 32 levels).")] [Range(2, 8)] public int colorBits = 5;
    [Tooltip("0 = off, 1 = full quantize + 4x4 ordered dither. Near-black is never dithered so the dark room stays clean.")] [Range(0, 1)] public float ditherStrength = .5f;
}
