#if UNITY_EDITOR
// The seated desk controls of BedroomFlowPlayModeChecks (controlsOnly) as their own suite for PlayModeCheckRunner:
// seated look, laptop cursor, Escape, plus the T19 seat zone (chair seat + desk front edge within 0.9 m, pick-ups first,
// laptop off on Days 2-3 while sitting still works).
public sealed class DeskControlChecks : BedroomFlowPlayModeChecks
{
    void Awake() { controlsOnly = true; }
}
#endif
