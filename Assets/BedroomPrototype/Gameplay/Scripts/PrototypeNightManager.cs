using System;
using UnityEngine;

public sealed class PrototypeNightManager : MonoBehaviour
{
    [Tooltip("Its current night's schedule is the Normal (5 min) reference for the pace of the night.")] public BedroomEncounterDirector director;
    float testSeconds;
    // Length of the current night: Settings > Night length (GameSettings.NightLengthSeconds). Setting it overrides that for
    // this Play session only (checks and debugging); setting the configured value again ends the override.
    public float nightDurationSeconds { get => testSeconds > 0 ? testSeconds : ConfiguredSeconds; set { testSeconds = Mathf.Approximately(value, ConfiguredSeconds) ? 0 : value; lastDuration = nightDurationSeconds; } }
    public static float ConfiguredSeconds => GameSettings.NightLengthSeconds;
    public float Elapsed { get; private set; }
    public bool Running { get; private set; }
    public event Action Won;
    public event Action Began;
    // 0 = 12 AM ... 6 = 6 AM. Display text is localized by the UI; Clock stays as the English value for checks.
    public int Hour => Elapsed >= nightDurationSeconds ? 6 : Mathf.FloorToInt(Mathf.Clamp01(Elapsed / nightDurationSeconds) * 6);
    public string Clock => Hour == 0 ? "12 AM" : Hour + " AM";
    float lastDuration;
    void OnEnable() { lastDuration = nightDurationSeconds; GameSettings.NightLengthChanged += OnLengthChanged; }
    void OnDisable() { GameSettings.NightLengthChanged -= OnLengthChanged; }
    void OnLengthChanged(GameSettings.NightLengthOption _) => KeepHour(lastDuration);
    // A new length mid-night (pause menu): the same point of the night, so the in-game hour stays where it was.
    void KeepHour(float before)
    {
        float now = nightDurationSeconds; lastDuration = now;
        if (Running && before > 0 && !Mathf.Approximately(before, now)) Elapsed = Mathf.Clamp(Elapsed * now / before, 0, now - .01f);
    }
    public void PrepareNight() { Elapsed=0; Running=false; lastDuration = nightDurationSeconds; }
    public void BeginNight() { Elapsed = 0; Running = true; lastDuration = nightDurationSeconds; Began?.Invoke(); }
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
