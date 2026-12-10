using System;
using UnityEngine;

public sealed class PrototypeNightManager : MonoBehaviour
{
    [Tooltip("Its current night's schedule sets the length of the night (nightSeconds).")] public BedroomEncounterDirector director;
    float testSeconds;
    // Length of the current night. Setting it overrides the config for this Play session only (checks and debugging);
    // setting the config's own value again ends the override.
    public float nightDurationSeconds { get => testSeconds > 0 ? testSeconds : ConfiguredSeconds; set => testSeconds = Mathf.Approximately(value, ConfiguredSeconds) ? 0 : value; }
    float ConfiguredSeconds => director.CurrentSchedule.nightSeconds;
    public float Elapsed { get; private set; }
    public bool Running { get; private set; }
    public event Action Won;
    public event Action Began;
    // 0 = 12 AM ... 6 = 6 AM. Display text is localized by the UI; Clock stays as the English value for checks.
    public int Hour => Elapsed >= nightDurationSeconds ? 6 : Mathf.FloorToInt(Mathf.Clamp01(Elapsed / nightDurationSeconds) * 6);
    public string Clock => Hour == 0 ? "12 AM" : Hour + " AM";
    public void PrepareNight() { Elapsed=0; Running=false; }
    public void BeginNight() { Elapsed = 0; Running = true; Began?.Invoke(); }
    public void StopNight() { Running = false; }
    // The clock jumps to 6 AM: the same win as running out the night (developer Skip night).
    public void CompleteNow() { if (!Running) return; Elapsed = nightDurationSeconds; Running = false; Won?.Invoke(); }
    void Update()
    {
        if (!Running) return;
        Elapsed += Time.deltaTime;
        if (Elapsed >= nightDurationSeconds) { Elapsed = nightDurationSeconds; Running = false; Won?.Invoke(); }
    }
}


