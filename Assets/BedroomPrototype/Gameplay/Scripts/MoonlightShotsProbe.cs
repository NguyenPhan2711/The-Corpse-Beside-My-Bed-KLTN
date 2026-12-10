#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Editor-only screenshot probe for the night lighting (run like a check suite: PlayModeCheckRunner.RunAll("MoonlightShotsProbe")).
// From the bed camera on Night 1: the empty room, then the window, under-bed and door monsters, each at its most visible moment.
// Files go to Development/Lighting/Moonlight/<prefix>_<shot>.png; the prefix comes from PlayerPrefs "MoonlightShots.Prefix".
public sealed class MoonlightShotsProbe : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    const string Folder = "Development/Lighting/Moonlight/";
    BedroomPhaseController phase; BedroomEncounterDirector director; NightIntroductionController intro; SchedulingTestOverride scheduling;
    Quaternion anchorRotation; bool skipWas; string prefix;

    IEnumerator Start()
    {
        phase = FindAnyObjectByType<BedroomPhaseController>(); director = phase.corpse.director; intro = phase.introductions;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true;
        prefix = PlayerPrefs.GetString("MoonlightShots.Prefix", "after"); anchorRotation = phase.nightCameraAnchor.rotation;
        scheduling = SchedulingTestOverride.Configure(director, .35f); Directory.CreateDirectory(Folder);
        var runner = Run();
        while (true)
        {
            bool more = false; object next = null;
            try { more = runner.MoveNext(); if (more) next = runner.Current; } catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) break; yield return next;
        }
        Restore(); report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
    }
    void OnDestroy() => Restore();
    void Restore()
    {
        if (intro) intro.debugAutoSkipAllIntroductions = skipWas;
        if (phase) phase.nightCameraAnchor.rotation = anchorRotation;
        if (scheduling) Destroy(scheduling.gameObject); scheduling = null;
    }

    IEnumerator Night(MonoBehaviour only)
    {
        director.door.SetEncountersEnabled(false); director.window.SetEncountersEnabled(false); director.underBed.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(1);
        yield return Wait(() => phase.State == BedroomPhase.NightGameplay, 10);
        if (only is DoorMonsterEncounter d) d.SetEncountersEnabled(true); if (only is WindowMonsterEncounter w) w.SetEncountersEnabled(true); if (only is UnderBedMonsterAI u) u.SetEncountersEnabled(true);
    }
    void Aim(Vector3 target) { var a = phase.nightCameraAnchor; a.rotation = Quaternion.LookRotation(target - a.position); }
    static Transform Bone(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? root;
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Shot(string name, bool ok, string state)
    {
        yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Folder + prefix + "_" + name + ".png", image.EncodeToPNG()); Destroy(image);
        var lights = string.Join(", ", FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.intensity > .001f && l.type != LightType.Directional).Select(l => l.name + " " + l.intensity.ToString("F2")));
        report.checks.Add((ok ? "SHOT: " : "SHOT (state not reached): ") + prefix + "_" + name + " | " + state + " | lights on: " + lights);
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        // 1. Empty room: looking from the pillow at the floor beside the bed, where the under-bed monster stands up.
        yield return Night(null); yield return Seconds(4.5f);
        Aim(new Vector3(.5f, .75f, -.5f)); yield return Seconds(.2f);
        yield return Shot("night1_empty", phase.State == BedroomPhase.NightGameplay, "state " + phase.State + ", camera " + phase.view.transform.position.ToString("F2"));

        // 2. Window monster in the window (head fully out).
        var w = director.window; yield return Night(w); yield return Seconds(3.5f);
        yield return Wait(() => w.State == WindowMonsterState.AttackWarning, 40);
        bool reached = w.State == WindowMonsterState.AttackWarning; yield return Seconds(.2f);
        Aim(Bone(w.visual, "B-head").position); yield return Seconds(.15f);
        yield return Shot("window_monster", reached, "window " + w.State);

        // 3. Under-bed monster FullyExposed.
        var u = director.underBed; yield return Night(u); yield return Seconds(3.5f);
        yield return Wait(() => u.State == UnderBedState.FullyExposed, 40);
        reached = u.State == UnderBedState.FullyExposed; yield return Seconds(.25f);
        Aim(u.head.position + Vector3.down * .15f); yield return Seconds(.15f);
        yield return Shot("underbed_exposed", reached, "under bed " + u.State + ", head " + u.head.position.ToString("F2"));

        // 4. Door monster listening in the open door.
        var d = director.door; yield return Night(d); yield return Seconds(3.5f);
        yield return Wait(() => d.State == DoorMonsterState.Listening, 60);
        reached = d.State == DoorMonsterState.Listening; yield return Seconds(.1f);
        Aim(new Vector3(.15f, 1.45f, -2.8f)); yield return Seconds(.15f);
        yield return Shot("door_monster", reached, "door " + d.State);
        phase.nightCameraAnchor.rotation = anchorRotation;
    }
}
#endif
