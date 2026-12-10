#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
// T14 out of bed. The player stands up through the open window (the only way out of bed at night) and:
// - stays up: the warning at 12 s, a door or under-bed start at 18 s, back in bed in time and defended normally;
// - goes back at 17 s: the timer starts again; nothing is forced while a threat is already running;
// - is standing when the door opens / the under-bed monster comes out: lost at once (with screenshots in Development/OutOfBed);
// - gets back during the knocking / scratching, or is still returning when it appears: no loss, the normal defense works;
// - window and corpse never start while standing.
public sealed class OutOfBedChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();
    const string Folder = "Development/OutOfBed/";

    BedroomPhaseController p; BedroomEncounterDirector d; CorpseEncounterController c; DoorMonsterEncounter door; WindowMonsterEncounter win; UnderBedMonsterAI under; WindowNightExcursion exit;
    InputSettings oldInput, testInput; Keyboard keyboard; bool inputTaken, oldSkip; float outAt = -1;
    void Check(bool value, string label) { report.checks.Add((value ? "PASS: " : "FAIL: ") + label); if (!value) throw new Exception(label); }
    IEnumerator Wait(Func<bool> done, float timeout = 30) { float end = Time.realtimeSinceStartup + timeout; while (!done() && Time.realtimeSinceStartup < end) yield return null; if (!done()) throw new Exception("Timed out: phase=" + p.State + " player=" + p.PlayerState + " door=" + door.State + " under=" + under.State); }
    float Standing => Time.time - outAt;

    IEnumerator Start()
    {
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        p = FindAnyObjectByType<BedroomPhaseController>(); c = p.corpse; d = c.director; door = d.door; win = d.window; under = d.underBed; exit = FindAnyObjectByType<WindowNightExcursion>();
        oldSkip = p.introductions.debugAutoSkipAllIntroductions; p.NightPlayerStateChanged += Changed;
        oldInput = InputSystem.settings; testInput = Instantiate(oldInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; inputTaken = true; keyboard = InputSystem.AddDevice<Keyboard>();
        Directory.CreateDirectory(Folder);
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            bool more = false; object next = null;
            try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; } catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) { stack.Pop(); continue; }
            if (next is IEnumerator nested) { stack.Push(nested); continue; }
            yield return next;
        }
        Restore(); report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
        Debug.Log("Out of bed checks: " + report.passed + " " + report.error);
    }
    void Changed(NightPlayerState state) { if (state == NightPlayerState.OutOfBed) outAt = Time.time; }
    void Restore()
    {
        if (!inputTaken) return; inputTaken = false;
        if (p) { p.NightPlayerStateChanged -= Changed; p.introductions.debugAutoSkipAllIntroductions = oldSkip; }
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.RemoveDevice(keyboard);
        InputSystem.settings = oldInput; if (testInput) Destroy(testInput);
        if (d) { d.automaticScheduling = true; d.disableFakeOuts = false; }
    }
    void OnDestroy() { Restore(); }
    void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

    IEnumerator Run()
    {
        yield return null; yield return null;
        yield return WarnThenForce();
        yield return ResetAndBusy();
        yield return DoorCaught();
        yield return UnderBedCaught("bed", new Vector3(.05f, .03f, .3f), -90); yield return UnderBedCaught("door", new Vector3(1f, .03f, -2.4f), 180);
        yield return UnderBedBackInTime();
        yield return ReturningWhenItAppears();
        yield return WindowAndCorpse();
    }

    IEnumerator Night(int night)
    {
        Time.timeScale = 1; Keys(); p.introductions.debugAutoSkipAllIntroductions = true; p.introductions.DebugStartNight(night);
        yield return Wait(() => p.CanUseNightDefenses && (night != 3 || c.reveal.Finished), 60);
        d.automaticScheduling = false; d.disableFakeOuts = true; win.SetEncountersEnabled(false); door.SetEncountersEnabled(true); under.SetEncountersEnabled(true);
        yield return new WaitForSeconds(d.quietInterval + .2f);
    }
    IEnumerator StandUp()
    {
        win.panel.SetOpenAmount(1); yield return null; Check(exit.TryLeaveBed(), "the player gets out of bed (open window)");
        yield return Wait(() => p.NightStanding && !p.IsTransitioning, 5);
    }
    IEnumerator BackToBed() { Check(exit.TryReturnToBed(), "the player can go back to bed"); yield return Wait(() => p.PlayerState == NightPlayerState.InBed && !p.IsTransitioning, 5); }
    IEnumerator Quiet() { yield return Wait(() => !d.HasActiveThreat, 30); yield return new WaitForSeconds(d.quietInterval + .2f); }
    // Held R while it listens, Space once it is out (a human moment later), released when it has gone.
    IEnumerator DefendDoor() { yield return Wait(() => door.State == DoorMonsterState.Listening || door.State == DoorMonsterState.Attack); Keys(Key.R); yield return Wait(() => door.State != DoorMonsterState.Listening); Keys(); }
    IEnumerator DefendUnderBed() { yield return Wait(() => under.State == UnderBedState.FullyExposed || under.State == UnderBedState.Attack); yield return new WaitForSeconds(.4f); Keys(Key.Space); yield return Wait(() => under.State == UnderBedState.Dormant || under.State == UnderBedState.Attack); Keys(); }
    bool DoorWarning => door.State == DoorMonsterState.Approaching || door.State == DoorMonsterState.GentleKnocking || door.State == DoorMonsterState.AggressiveKnocking;
    IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Folder + name + ".png", image.EncodeToPNG()); Destroy(image); }

    IEnumerator WarnThenForce()
    {
        yield return Night(1); int forced = d.OutOfBedForcedStarts; yield return StandUp();
        yield return Wait(() => d.OutOfBedWarned, 20); float warned = Standing, frame = Time.deltaTime;
        Check(warned >= d.outOfBedWarnAt - .001f && warned <= d.outOfBedWarnAt + frame + .001f && d.outOfBedWarnAt == 12, "warning at 12 s standing (" + warned.ToString("F3") + " s, frame " + frame.ToString("F3") + ")");
        Check(d.outOfBedCreakSource.isPlaying && d.outOfBedCreakSource.clip && d.outOfBedCreakSource.clip.name == "Amb_FloorCreak_01", "the floor creaks at the bed");
        yield return null; var hud = FindAnyObjectByType<UnderBedEncounterHUD>();
        Check(GameSettings.HintsOn && d.OutOfBedCue == GameText.Cue("cue.outOfBedWarn") && d.OutOfBedCue.Length > 0 && hud.cue.text == d.OutOfBedCue, "hint line: \"" + d.OutOfBedCue + "\"");
        yield return new WaitForSeconds(d.outOfBedCreakSource.clip.length * .5f + .3f); Check(d.outOfBedBreathSource.isPlaying && Mathf.Approximately(d.outOfBedBreathSource.pitch, .7f) && d.outOfBedBreathSource.clip.name == "Breath_Out", "then a slow breath at the bed (Breath_Out, pitch 0.7)");
        Check(d.OutOfBedForcedStarts == forced && !d.HasActiveThreat, "nothing started before 18 s");
        yield return Wait(() => d.OutOfBedForcedStarts > forced, 10); float at = Standing; frame = Time.deltaTime; var kind = d.LastSelected;
        Check(at >= d.outOfBedForceAfter - .001f && at <= d.outOfBedForceAfter + frame + .001f && d.outOfBedForceAfter == 18, "forced start at 18 s standing (" + at.ToString("F3") + " s): " + kind);
        Check(kind == BedroomEncounterKind.Door ? door.State == DoorMonsterState.Approaching : kind == BedroomEncounterKind.UnderBed && under.State == UnderBedState.Scratching, "it starts with its normal warning stage");
        Check(d.OutOfBedSeconds == 0 && !d.OutOfBedWarned, "the timer starts again after the forced start");
        yield return null; string cue = kind == BedroomEncounterKind.Door ? door.HintCue : under.Cue;
        Check(cue == GameText.Cue("cue.getBackToBed") && cue.Length > 0, "hint while standing in its warning: \"" + cue + "\"");
        yield return BackToBed(); Check(d.OutOfBedSeconds == 0, "back in bed: the timer is 0");
        int saved = door.SuccessfulDefenses + under.SuccessfulDefenses;
        if (kind == BedroomEncounterKind.Door) yield return DefendDoor(); else yield return DefendUnderBed();
        Check(p.State == BedroomPhase.NightGameplay && door.SuccessfulDefenses + under.SuccessfulDefenses == saved + 1, "back in bed in time: the forced " + kind + " is defended normally");
        yield return Quiet();
    }

    IEnumerator ResetAndBusy()
    {
        int forced = d.OutOfBedForcedStarts; yield return StandUp();
        yield return Wait(() => Standing >= 17, 20); yield return BackToBed();
        Check(d.OutOfBedSeconds == 0 && d.OutOfBedForcedStarts == forced, "back in bed at 17 s: timer reset, nothing forced");
        yield return new WaitForSeconds(2); Check(d.OutOfBedForcedStarts == forced && !d.HasActiveThreat, "nothing forced after returning");
        yield return StandUp(); yield return new WaitForSeconds(1); Check(d.OutOfBedSeconds < 1.5f && !d.OutOfBedWarned, "standing again counts from 0 (" + d.OutOfBedSeconds.ToString("F2") + " s)");
        // A door started at 4 s standing is still knocking at 18 s: nothing more may be forced.
        yield return Wait(() => Standing >= 4, 10); Check(door.ForceStartEncounter(), "a door starts while standing");
        yield return Wait(() => Standing >= 18.3f, 20);
        Check(d.OutOfBedForcedStarts == forced && d.OutOfBedSeconds >= 18 && DoorWarning && d.ActiveCount == 1, "nothing forced while a threat is active (" + d.OutOfBedSeconds.ToString("F1") + " s standing, door " + door.State + ")");
        int failed = door.FailedDefenses, saved = door.SuccessfulDefenses; yield return BackToBed();
        Check(DoorWarning, "door: back in bed during the knocking (" + door.State + ")");
        yield return DefendDoor();
        Check(p.State == BedroomPhase.NightGameplay && door.FailedDefenses == failed && door.SuccessfulDefenses == saved + 1, "door: back in bed during the knocking = no fail, the listening defense works");
        yield return Quiet(); yield return BackToBedIfUp();
    }
    IEnumerator BackToBedIfUp() { if (p.NightStanding) yield return BackToBed(); }

    IEnumerator DoorCaught()
    {
        yield return StandUp(); int failed = door.FailedDefenses; Check(door.ForceStartEncounter(), "door starts while standing");
        yield return null; Check(door.HintCue == GameText.Cue("cue.getBackToBed"), "door hint while standing: \"" + door.HintCue + "\"");
        yield return Wait(() => !DoorWarning, 25);
        Check(door.State == DoorMonsterState.Attack && door.FailedDefenses == failed + 1 && p.State == BedroomPhase.NightGameplay && p.NightStanding, "door: standing when DoorOpening begins = instant fail (" + door.State + ", " + Standing.ToString("F1") + " s standing)");
        Check(door.visual.gameObject.activeSelf && door.Bangs > 0, "the door is thrown open (bang) and it comes from the doorway");
        Check(!p.movement.enabled, "the player is frozen while it attacks");
        float attackAt = Time.time, ahead = -9;
        foreach (float k in new[] { .2f, .45f, .7f, .9f })
        {
            yield return new WaitForSeconds(Mathf.Max(0, attackAt + door.Config.attackDuration * k - Time.time)); if (p.State != BedroomPhase.NightGameplay) break;
            var local = p.view.transform.InverseTransformPoint(door.head.position); if (k >= .45f) ahead = Mathf.Max(ahead, local.z); report.checks.Add("INFO: door attack " + (k * 100) + "%: head " + local.z.ToString("F2") + " m ahead, " + local.x.ToString("F2") + " right, " + local.y.ToString("F2") + " up");
            yield return Shot("door_caught_standing_" + (int)(k * 100));
        }
        Check(ahead > .2f, "the standing player is turned to face it as it comes (head " + ahead.ToString("F2") + " m ahead)");
        yield return Wait(() => p.State == BedroomPhase.NightLost, 5);
        Check(p.LastLoseCause == LoseCause.Door && p.PlayerState == NightPlayerState.InBed && !p.IsTransitioning, "lost to the door; bed state restored");
    }

    // T16: caught standing, the under-bed monster bursts out and attacks where the player stands (Mouth_AttackStanding), then
    // the lose screen at about 0.875 s. Screenshots of frames 1, 8, 12 and 15 in Development/Monsters/standing/.
    IEnumerator UnderBedCaught(string place, Vector3 stand, float yaw)
    {
        yield return Night(1); yield return StandUp(); Place(stand, yaw); yield return null; int failed = under.FailedDefenses;
        Check(under.ForceStartEncounter(), "under-bed starts while standing (" + place + ")"); yield return null;
        Check(under.Cue == GameText.Cue("cue.getBackToBed"), "under-bed hint while standing: \"" + under.Cue + "\"");
        yield return Wait(() => under.State != UnderBedState.Scratching || p.State != BedroomPhase.NightGameplay, 10);
        Check(under.FailedDefenses == failed + 1 && under.CatchingStanding && p.State == BedroomPhase.NightGameplay && under.anim.Current == UnderBedMonsterAI.StandingClip, "under-bed (" + place + "): standing when it would come out = Mouth_AttackStanding at once");
        Check(!p.movement.enabled && p.TrackingCamera, "the player is frozen and the camera tracks its head");
        Vector3 eye = p.view.transform.position, root = under.visualRoot.position, bed = under.bedFootprint.bounds.ClosestPoint(new Vector3(eye.x, under.bedFootprint.bounds.center.y, eye.z));
        var toBed = new Vector3(bed.x - eye.x, 0, bed.z - eye.z);
        Check(new Vector2(root.x - eye.x, root.z - eye.z).magnitude < .01f && Mathf.Abs(root.y - (under.floorHeight + Mathf.Clamp(eye.y - under.floorHeight - 1.65f, -.15f, .15f))) < .01f, "root on the floor under the eye (eye height " + (eye.y - under.floorHeight).ToString("F2") + " m)");
        Check(Vector3.Dot(-under.visualRoot.forward, toBed.normalized) > .99f, "root faces away from the bed (" + toBed.magnitude.ToString("F2") + " m to its footprint)");
        float ahead15 = -9, view15 = 9;
        foreach (int f in new[] { 1, 8, 12, 15 })
        {
            yield return Wait(() => under.StateElapsed >= (f - 1) / 24f || p.State != BedroomPhase.NightGameplay, 3); if (p.State != BedroomPhase.NightGameplay) break;
            yield return StandingShot("standing_" + place + "_f" + f.ToString("00"));
            var local = p.view.transform.InverseTransformPoint(under.head.position); var vp = p.view.WorldToViewportPoint(under.head.position);
            report.checks.Add("INFO: " + place + " f" + f + " (" + under.StateElapsed.ToString("F3") + " s): head " + local.z.ToString("F2") + " m ahead, " + local.x.ToString("F2") + " right, " + local.y.ToString("F2") + " up; " + Vector3.Distance(eye, under.head.position).ToString("F2") + " m from the eye; viewport (" + vp.x.ToString("F2") + ", " + vp.y.ToString("F2") + ")");
            if (f == 1) Check(Vector3.Dot(under.head.position - eye, toBed) > 0 && Vector3.Distance(eye, under.head.position) > 1.2f, "frame 1: it starts between the player and the bed");
            if (f >= 8) Check(vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1, "frame " + f + ": the head is on screen (the camera keeps up with the leap)");
            if (f == 15) { ahead15 = local.z; view15 = Mathf.Max(Mathf.Abs(vp.x - .5f), Mathf.Abs(vp.y - .5f)); }
        }
        Check(ahead15 > .15f && ahead15 < .8f && view15 < .3f, "frame 15 (bite): the head is " + ahead15.ToString("F2") + " m ahead, near the centre of the view");
        float caught = Time.time - under.StateElapsed; yield return Wait(() => p.State == BedroomPhase.NightLost, 5); float lostAfter = Time.time - caught;
        Check(lostAfter > .8f && lostAfter < 1f, "the lose screen comes at " + lostAfter.ToString("F3") + " s (frame 21 = 0.875 s)");
        Check(p.LastLoseCause == LoseCause.UnderBed && p.PlayerState == NightPlayerState.InBed && !p.TrackingCamera, "lost to the under-bed monster; bed state restored");
    }
    void Place(Vector3 position, float yaw)
    {
        p.capsule.enabled = false; p.movement.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0)); Physics.SyncTransforms(); p.capsule.enabled = true;
    }
    IEnumerator StandingShot(string name) { yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture(); Directory.CreateDirectory("Development/Monsters/standing/"); File.WriteAllBytes("Development/Monsters/standing/" + name + ".png", image.EncodeToPNG()); Destroy(image); }

    IEnumerator UnderBedBackInTime()
    {
        yield return Night(1); yield return StandUp(); int failed = under.FailedDefenses, saved = under.SuccessfulDefenses;
        Check(under.ForceStartEncounter(), "under-bed starts while standing"); yield return BackToBed();
        Check(under.State == UnderBedState.Scratching, "back in bed during the scratching");
        yield return DefendUnderBed();
        Check(p.State == BedroomPhase.NightGameplay && under.FailedDefenses == failed && under.SuccessfulDefenses == saved + 1, "under-bed: back in bed during the scratching = normal encounter, defended");
        yield return Quiet();
    }

    IEnumerator ReturningWhenItAppears()
    {
        yield return StandUp(); int failed = door.FailedDefenses, saved = door.SuccessfulDefenses; Check(door.ForceStartEncounter(), "door starts while standing");
        float opensAt = door.Config.aggressiveDuration + door.Config.silenceAfterBanging;
        yield return Wait(() => door.State == DoorMonsterState.AggressiveKnocking && door.StateElapsed >= opensAt - .35f, 25);
        Check(exit.TryReturnToBed(), "the player starts back to bed just before the door opens");
        yield return Wait(() => !DoorWarning, 5); var player = p.PlayerState;
        Check(door.State == DoorMonsterState.DoorOpening && player == NightPlayerState.ReturningToBed && door.FailedDefenses == failed, "ReturningToBed when the door opens = no fail (" + player + ", " + door.State + ")");
        yield return DefendDoor();
        Check(p.State == BedroomPhase.NightGameplay && door.SuccessfulDefenses == saved + 1 && door.FailedDefenses == failed, "and the listening defense works once in bed");
        yield return Quiet();
    }

    IEnumerator WindowAndCorpse()
    {
        yield return StandUp(); win.SetEncountersEnabled(true);
        Check(d.SelectionBlockedReason(win) == "window requires InBed" && !d.RequestScheduled(win) && !d.HasPending(win), "window cannot start while standing (" + d.SelectionBlockedReason(win) + ")");
        win.SetEncountersEnabled(false); yield return BackToBed();
        yield return Night(3); c.encountersEnabled = true; yield return StandUp();
        Check(d.SelectionBlockedReason(c) == "corpse requires InBed" && !d.RequestScheduled(c) && !d.HasPending(c), "corpse cannot start while standing (" + d.SelectionBlockedReason(c) + ")");
        yield return BackToBed();
    }
}
#endif
