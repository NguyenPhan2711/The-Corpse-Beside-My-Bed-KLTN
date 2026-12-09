using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Settings > Light intensity (GameSettings.LightIntensity, 50-200 %, 1 = the game's own look). Separate from Brightness,
// which is a camera exposure. Every enabled scene light and the ambient are multiplied only while a frame renders and put
// back right after, so the values scripts set every frame (NightThreatLights fades, TimeOfDayLightingController,
// NightFlashlightController...) are never compounded or read back scaled. Only intensity changes: the torch's
// detection cone and range stay the same. Works in every scene, nothing to place.
public static class SceneLightIntensity
{
    static readonly List<Light> lights = new List<Light>();
    static readonly List<float> saved = new List<float>();
    static Color ambient; static SphericalHarmonicsL2 probe; static bool applied;
    // The multiplier used for the last rendered frame (for checks).
    public static float LastApplied { get; private set; } = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        RenderPipelineManager.beginContextRendering -= Begin; RenderPipelineManager.beginContextRendering += Begin;
        RenderPipelineManager.endContextRendering -= End; RenderPipelineManager.endContextRendering += End;
    }

    static void Begin(ScriptableRenderContext context, List<Camera> cameras)
    {
        Restore();
        float m = GameSettings.LightIntensity; LastApplied = m;
        if (Mathf.Approximately(m, 1)) return;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
        {
            if (!l.enabled) continue;
            lights.Add(l); saved.Add(l.intensity); l.intensity *= m;
        }
        ambient = RenderSettings.ambientLight; probe = RenderSettings.ambientProbe;
        RenderSettings.ambientLight = ambient * m; RenderSettings.ambientProbe = probe * m;
        applied = true;
    }

    static void End(ScriptableRenderContext context, List<Camera> cameras) => Restore();

    static void Restore()
    {
        if (!applied) return;
        for (int i = 0; i < lights.Count; i++) if (lights[i]) lights[i].intensity = saved[i];
        lights.Clear(); saved.Clear();
        RenderSettings.ambientLight = ambient; RenderSettings.ambientProbe = probe;
        applied = false;
    }
}
