using UnityEngine;

// Hard motion curves for doors and windows (no SmoothStep): things are thrown, hit their stop and bounce.
public static class Snap
{
    // Fast start, dead stop.
    public static float ExpoOut(float t) { t = Mathf.Clamp01(t); return t >= 1 ? 1 : 1 - Mathf.Pow(2, -10 * t); }
    // Accelerates into the stop (a slam).
    public static float QuadIn(float t) { t = Mathf.Clamp01(t); return t * t; }
    // Damped bounce around the rest value: starts at +amplitude, swings back and forth `bounces` times and ends exactly at 0.
    public static float Bounce(float t, float seconds, float amplitude, int bounces)
    {
        if (t < 0 || t >= seconds) return 0; float u = t / seconds;
        return amplitude * Mathf.Exp(-3 * u) * (1 - u) * Mathf.Cos(Mathf.PI * 2 * bounces * u);
    }
    // A single small kick away from the rest value and back (rebound after a slam); peaks near the amplitude.
    public static float Rebound(float t, float seconds, float amplitude)
    {
        if (t < 0 || t >= seconds) return 0; float u = t / seconds;
        return amplitude * 1.7f * Mathf.Sin(Mathf.PI * u) * (1 - u);
    }
}
