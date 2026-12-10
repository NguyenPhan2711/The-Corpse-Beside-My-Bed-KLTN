#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Editor-only screenshot probe for the monster models (run like a check suite: PlayModeCheckRunner.RunAll("MonsterShotsProbe")).
// Night 1 from the bed camera: each monster at its key moments, the window monster waiting (dimmed), the under-bed bite
// at frame 11 and one attack per monster. Files go to Development/Monsters/; the notes list clip, frame and positions.
public sealed class MonsterShotsProbe : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    const string Folder = "Development/Monsters/";
    BedroomPhaseController phase; BedroomEncounterDirector director; NightIntroductionController intro; SchedulingTestOverride scheduling;
    Quaternion anchorRotation; bool skipWas; UnderBedEncounterConfig[] bedConfigs;

    IEnumerator Start()
    {
        phase = FindAnyObjectByType<BedroomPhaseController>(); director = phase.corpse.director; intro = phase.introductions;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true; anchorRotation = phase.nightCameraAnchor.rotation;
        bedConfigs = director.underBed.nightConfigs; director.underBed.nightConfigs = bedConfigs.Select(Instantiate).ToArray();
        scheduling = SchedulingTestOverride.Configure(director, .35f); director.disableFakeOuts = true; Directory.CreateDirectory(Folder);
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
        if (bedConfigs != null && director) { foreach (var c in director.underBed.nightConfigs) if (!bedConfigs.Contains(c)) Destroy(c); director.underBed.nightConfigs = bedConfigs; bedConfigs = null; }
        if (scheduling) Destroy(scheduling.gameObject); scheduling = null;
    }

    IEnumerator Night(params MonoBehaviour[] only)
    {
        director.door.SetEncountersEnabled(false); director.window.SetEncountersEnabled(false); director.underBed.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(1);
        yield return Wait(() => phase.State == BedroomPhase.NightGameplay, 10);
        director.window.panel.SetOpenAmount(0);
        foreach (var m in only) { if (m is DoorMonsterEncounter d) d.SetEncountersEnabled(true); if (m is WindowMonsterEncounter w) w.SetEncountersEnabled(true); if (m is UnderBedMonsterAI u) u.SetEncountersEnabled(true); }
    }
    void Aim(Vector3 target) { var a = phase.nightCameraAnchor; a.rotation = Quaternion.LookRotation(target - a.position); }
    IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Shot(string name, bool reached, MonsterAnimation anim, Transform root, Transform head, string state)
    {
        yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Folder + name + ".png", image.EncodeToPNG()); Destroy(image);
        var a = anim ? anim.animator : null; var info = a ? a.GetCurrentAnimatorStateInfo(0) : default;
        float frames = a && a.GetCurrentAnimatorClipInfo(0).Length > 0 ? a.GetCurrentAnimatorClipInfo(0)[0].clip.length * 24 : 0;
        string clip = anim ? anim.Current + " frame " + (info.normalizedTime % (info.loop ? 1 : 1000) * frames).ToString("F0") + "/" + frames.ToString("F0") + " speed " + anim.Speed.ToString("F2") : "-";
        report.checks.Add((reached ? "SHOT: " : "SHOT (state not reached): ") + name + " | " + state + " | " + clip + " | root " + root.position.ToString("F2") + " yaw " + root.eulerAngles.y.ToString("F0") + " | head " + head.position.ToString("F2"));
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        var door = director.door; var win = director.window; var bed = director.underBed;

        // Door: opening (hand on the door edge), listening, attack (no breath held).
        yield return Night(door); yield return Seconds(1);
        yield return Wait(() => door.State == DoorMonsterState.DoorOpening && door.StateElapsed >= door.Config.handleDuration + .45f, 60);
        Aim(new Vector3(.15f, 1.35f, -2.8f)); yield return null;
        yield return Shot("door_opening", door.State == DoorMonsterState.DoorOpening, door.anim, door.visual, door.head, "door " + door.State + " " + door.StateElapsed.ToString("F2") + " s");
        yield return Wait(() => door.State == DoorMonsterState.Listening, 10); yield return Seconds(.1f);
        yield return Shot("door_listening", door.State == DoorMonsterState.Listening, door.anim, door.visual, door.head, "door " + door.State);
        yield return Wait(() => door.State == DoorMonsterState.Attack && door.StateElapsed >= door.Config.attackDuration * .5f, 15);
        yield return Shot("door_attack", door.State == DoorMonsterState.Attack, door.anim, door.visual, door.head, "door " + door.State + " " + door.StateElapsed.ToString("F2") + " s");

        // Window: emerging, staring, attack (torch off).
        yield return Night(win); yield return Seconds(1);
        yield return Wait(() => win.State == WindowMonsterState.HeadEmerging && win.StateElapsed >= .9f, 60);
        Aim(win.head.position); yield return null;
        yield return Shot("window_emerging", win.State == WindowMonsterState.HeadEmerging, win.anim, win.visual, win.head, "window " + win.State + " " + win.StateElapsed.ToString("F2") + " s");
        yield return Wait(() => win.State == WindowMonsterState.AttackWarning, 10); yield return Seconds(.4f);
        Aim(win.faceTarget.bounds.center); yield return null;
        yield return Shot("window_staring", win.State == WindowMonsterState.AttackWarning, win.anim, win.visual, win.head, "window " + win.State + " | face target " + win.faceTarget.bounds.center.ToString("F2"));
        yield return Wait(() => win.State == WindowMonsterState.Attack && win.StateElapsed >= win.Config.attackDuration * .6f, 15);
        yield return Shot("window_attack", win.State == WindowMonsterState.Attack, win.anim, win.visual, win.head, "window " + win.State + " " + win.StateElapsed.ToString("F2") + " s");

        // Under the bed: emerging, exposed, the bite at frame 11.
        yield return Night(bed); yield return Seconds(.5f);
        bed.ForceStartEncounter();
        yield return Wait(() => bed.State == UnderBedState.Emerging && bed.StateElapsed >= bed.CurrentConfig.emergingDuration * .85f, 30);
        Aim(bed.head.position); yield return null;
        yield return Shot("underbed_emerging", bed.State == UnderBedState.Emerging, bed.anim, bed.visualRoot, bed.head, "under bed " + bed.State + " " + bed.StateElapsed.ToString("F2") + " s");
        yield return Wait(() => bed.State == UnderBedState.FullyExposed, 30); yield return Seconds(.3f);
        Aim(bed.head.position); yield return null;
        yield return Shot("underbed_exposed", bed.State == UnderBedState.FullyExposed, bed.anim, bed.visualRoot, bed.head, "under bed " + bed.State);
        yield return Wait(() => bed.State == UnderBedState.Attack, 30); float bite = Time.time + bed.biteSeconds;
        while (Time.time < bite && bed.State == UnderBedState.Attack) yield return null;
        yield return Shot("underbed_chomp_frame11", bed.State == UnderBedState.Attack, bed.anim, bed.visualRoot, bed.head, "under bed " + bed.State + " " + bed.StateElapsed.ToString("F2") + " s, mouth-to-camera " + Vector3.Distance(bed.head.position, phase.view.transform.position).ToString("F2") + " m");

        // Window waiting (dimmed) behind the under-bed defense, as NightPacingChecks.EarlyTorch sets it up: Night 3, window open.
        foreach (var c in bed.nightConfigs) c.reactionWindow = 60;
        var saved = director.nightSchedules; var night3 = Instantiate(saved[2]); night3.underBedWeight = night3.doorWeight = night3.corpseWeight = 0; night3.windowWeight = 1; night3.initialDelay = 0; night3.useShuffleBag = false; night3.allowOverlappingWarnings = true; night3.maximumWarningConcurrency = 2; night3.allowConcurrentDefense = false;
        director.automaticScheduling = false; director.window.SetEncountersEnabled(true); director.underBed.SetEncountersEnabled(true); director.door.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(3);
        yield return Wait(() => phase.CanUseNightDefenses && phase.corpse.reveal.Finished, 30); yield return Seconds(director.quietInterval + .5f);
        director.nightSchedules = new[] { saved[0], saved[1], night3 }; win.panel.SetOpenAmount(1);
        bed.ForceStartEncounter(); yield return Seconds(4.2f);
        director.automaticScheduling = true; director.RestartAutomaticScheduling(); yield return Wait(() => win.State != WindowMonsterState.Dormant, 3); director.automaticScheduling = false;
        yield return Wait(() => win.IsWaiting, 30); yield return Seconds(win.Config.waitingLeanInSeconds + 1.5f);
        Aim(win.faceTarget.bounds.center); yield return Seconds(.2f);
        yield return Shot("window_waiting_dimmed", win.IsWaiting, win.anim, win.visual, win.head, "window " + win.State + " waiting " + win.IsWaiting + ", under bed " + bed.State);
        director.nightSchedules = saved; Destroy(night3);
        phase.nightCameraAnchor.rotation = anchorRotation; director.window.panel.SetOpenAmount(0);
    }
}
#endif
