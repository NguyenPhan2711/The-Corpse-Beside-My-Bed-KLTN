#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
// Night 3 defense compatibility: incompatible defenses never overlap (the later one waits, timer not running);
// a compatible pair (Door + Window) still overlaps. Uses the saved Night 3 schedule, including compatibleDefensePairs,
// and the saved defense timings. Only warning stages and start delays are shortened so the overlap can be placed.
public sealed class DefenseOverlapChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();
    BedroomPhaseController p; BedroomEncounterDirector d; CorpseEncounterController c; DoorMonsterEncounter door; WindowMonsterEncounter win; UnderBedMonsterAI under; NightFlashlightController flash;
    NightEncounterSchedule[] oldSchedules; DoorEncounterConfig[] oldDoor; WindowEncounterConfig[] oldWin; UnderBedEncounterConfig[] oldUnder; CorpseEncounterConfig oldCorpse; float oldQuiet; bool oldNoFakeOuts, oldAutomatic;
    InputSettings oldInput, testInput; Keyboard keyboard; Mouse mouse; readonly List<Key> held = new List<Key>();
    // Mechanic suite: night introductions are skipped for the run and the previous setting is restored afterwards.
    NightIntroductionController skipIntro; bool skipIntroWas;
    const float QuietGap = .5f;
    string aimNote = "";

    void Check(bool value, string label) { report.checks.Add((value ? "PASS: " : "FAIL: ") + label); if (!value) throw new Exception(label); }
    IEnumerator Wait(Func<bool> done, float timeout = 12) { float end = Time.realtimeSinceStartup + timeout; while (!done() && Time.realtimeSinceStartup < end) yield return null; if (!done()) throw new Exception("Timed out: door=" + door.State + " window=" + win.State + " underBed=" + under.State + " corpse=" + c.State + " phase=" + p.State); }
    void Apply() { InputSystem.QueueStateEvent(keyboard, new KeyboardState(held.ToArray())); }
    void Hold(Key key) { if (!held.Contains(key)) held.Add(key); Apply(); }
    void Release(Key key) { held.Remove(key); Apply(); }

    IEnumerator Start()
    {
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        p = FindAnyObjectByType<BedroomPhaseController>(); d = p.corpse.director; c = p.corpse; door = d.door; win = d.window; under = d.underBed; flash = win.flashlight;
        skipIntro = p.introductions; skipIntroWas = skipIntro.debugAutoSkipAllIntroductions; skipIntro.debugAutoSkipAllIntroductions = true;
        oldSchedules = d.nightSchedules; d.nightSchedules = oldSchedules.Select(Instantiate).ToArray();
        foreach (var s in d.nightSchedules) { s.initialDelay = .05f; s.opportunityInterval = new Vector2(.1f, .1f); s.recoveryInterval = Vector2.zero; s.forceFirstEncounter = BedroomEncounterKind.None; s.useShuffleBag = false; }
        oldQuiet = d.quietInterval; d.quietInterval = QuietGap; oldNoFakeOuts = d.disableFakeOuts; d.disableFakeOuts = true; oldAutomatic = d.automaticScheduling; d.automaticScheduling = false;
        oldDoor = door.nightConfigs; door.nightConfigs = oldDoor.Select(Instantiate).ToArray();
        foreach (var x in door.nightConfigs) { x.footstepsDuration = x.approachSilence = x.gentleDuration = x.aggressiveDuration = x.silenceAfterBanging = x.handleDuration = x.openingDuration = .1f; x.cooldown = Vector2.zero; }
        oldWin = win.nightConfigs; win.nightConfigs = oldWin.Select(Instantiate).ToArray();
        foreach (var x in win.nightConfigs) { x.knockingDuration = .2f; x.minimumKnocking = .15f; x.openingDuration = .2f; x.emergingDuration = .3f; x.minimumEmerging = .25f; }
        oldUnder = under.nightConfigs; under.nightConfigs = oldUnder.Select(Instantiate).ToArray();
        foreach (var x in under.nightConfigs) { x.scratchingDuration = .2f; x.emergingDuration = .5f; x.fakeOutChance = 0; }
        oldCorpse = c.config; c.config = Instantiate(oldCorpse); c.config.beckoningSeconds = .7f; c.config.initialDelay = 0; c.config.cooldown = Vector2.zero;
        oldInput = InputSystem.settings; testInput = Instantiate(oldInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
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
        Debug.Log("Defense overlap checks: " + report.passed + " " + report.error);
    }
    void Restore()
    {
        held.Clear(); if (keyboard != null && keyboard.added) { Apply(); InputSystem.RemoveDevice(keyboard); } if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        if (oldInput) InputSystem.settings = oldInput; if (testInput) Destroy(testInput); testInput = null;
        if (oldSchedules != null) { foreach (var s in d.nightSchedules) Destroy(s); d.nightSchedules = oldSchedules; oldSchedules = null; }
        if (oldDoor != null) { foreach (var x in door.nightConfigs) Destroy(x); door.nightConfigs = oldDoor; oldDoor = null; }
        if (oldWin != null) { foreach (var x in win.nightConfigs) Destroy(x); win.nightConfigs = oldWin; oldWin = null; }
        if (oldUnder != null) { foreach (var x in under.nightConfigs) Destroy(x); under.nightConfigs = oldUnder; oldUnder = null; }
        if (oldCorpse) { Destroy(c.config); c.config = oldCorpse; oldCorpse = null; }
        if (d) { d.quietInterval = oldQuiet; d.disableFakeOuts = oldNoFakeOuts; d.automaticScheduling = oldAutomatic; }
        if (skipIntro) skipIntro.debugAutoSkipAllIntroductions = skipIntroWas; skipIntro = null;
    }
    void OnDestroy() { Restore(); }

    // ---------- the four threats ----------
    UnityEngine.Object Of(BedroomEncounterKind k) => k == BedroomEncounterKind.Door ? door : k == BedroomEncounterKind.Window ? win : k == BedroomEncounterKind.UnderBed ? (UnityEngine.Object)under : c;
    string Name(BedroomEncounterKind k) => k == BedroomEncounterKind.UnderBed ? "under-bed" : k.ToString().ToLowerInvariant();
    bool InDefense(BedroomEncounterKind k) => k == BedroomEncounterKind.Door ? door.State == DoorMonsterState.Listening : k == BedroomEncounterKind.Window ? win.State == WindowMonsterState.AttackWarning : k == BedroomEncounterKind.UnderBed ? (under.State == UnderBedState.FullyExposed || under.State == UnderBedState.PlayerHiding || under.State == UnderBedState.Retreat) : (c.State == CorpseEncounterState.Reaching || c.State == CorpseEncounterState.Resisting);
    bool Dormant(BedroomEncounterKind k) => k == BedroomEncounterKind.Door ? door.State == DoorMonsterState.Dormant : k == BedroomEncounterKind.Window ? win.State == WindowMonsterState.Dormant : k == BedroomEncounterKind.UnderBed ? under.State == UnderBedState.Dormant : c.State == CorpseEncounterState.Dormant;
    bool Force(BedroomEncounterKind k) => k == BedroomEncounterKind.Door ? door.ForceStartEncounter() : k == BedroomEncounterKind.Window ? win.ForceStartEncounter() : k == BedroomEncounterKind.UnderBed ? under.ForceStartEncounter() : c.ForceStartEncounter();
    // Remaining reaction time compared with the full, configured time at the moment a defense begins.
    bool FullReactionTime(BedroomEncounterKind k) => k == BedroomEncounterKind.Door ? door.RemainingListening >= door.Config.reactionGrace + door.Config.listeningDuration - .15f
        : k == BedroomEncounterKind.Window ? win.RemainingReaction >= win.ReactionWindow - .15f && win.ReactionWindow < win.Config.reactionWindow + .01f
        : k == BedroomEncounterKind.UnderBed ? under.RemainingReaction >= under.CurrentConfig.reactionWindow - .15f
        : c.PullProgress < .05f;
    void Enable(BedroomEncounterKind k, bool on) { if (k == BedroomEncounterKind.Door) door.SetEncountersEnabled(on); else if (k == BedroomEncounterKind.Window) win.SetEncountersEnabled(on); else if (k == BedroomEncounterKind.UnderBed) under.SetEncountersEnabled(on); else { c.encountersEnabled = on; if (!on) c.ResetEncounter(); } }
    void OnlyWeight(BedroomEncounterKind k) { foreach (var s in d.nightSchedules) { s.doorWeight = k == BedroomEncounterKind.Door ? 1 : 0; s.windowWeight = k == BedroomEncounterKind.Window ? 1 : 0; s.underBedWeight = k == BedroomEncounterKind.UnderBed ? 1 : 0; s.corpseWeight = k == BedroomEncounterKind.Corpse ? 1 : 0; } }
    // Turns the camera like a player does: within the bed camera's clamped yaw range (±nightYawLimit around the
    // night anchor), so a target "behind" is reached the long way round instead of pushing against the clamp.
    static Vector2 AnchorAngles(Transform anchor, Vector3 direction)
    {
        var local = anchor.InverseTransformDirection(direction.normalized);
        return new Vector2(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg);
    }
    IEnumerator Aim(Vector3 target)
    {
        p.CaptureCursor();
        for (int i = 0; i < 40; i++)
        {
            var delta = target - p.view.transform.position; if (Vector3.Angle(p.view.transform.forward, delta) < .7f) break;
            Vector2 want = AnchorAngles(p.nightCameraAnchor, delta), now = AnchorAngles(p.nightCameraAnchor, p.view.transform.forward);
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(want.x - now.x, -(want.y - now.y)) / p.movement.mouseSensitivity);
            yield return null; yield return null;
        }
    }
    // The player's real input for each defense.
    IEnumerator Defend(BedroomEncounterKind k)
    {
        if (k == BedroomEncounterKind.Door) Hold(Key.R);
        else if (k == BedroomEncounterKind.UnderBed) Hold(Key.Space);
        else if (k == BedroomEncounterKind.Corpse)
        {
            for (int i = 0; i < 4 && !c.FacingCorpse; i++) { yield return Aim(c.head.position); yield return null; }
            aimNote = "at Q: facing=" + c.FacingCorpse + " angle=" + Vector3.Angle(p.view.transform.forward, c.head.position - p.view.transform.position).ToString("F0") + " state=" + c.State + " pull=" + c.PullProgress.ToString("F2") + " requireRelease=" + c.RequiresRelease + " observationLocked=" + p.IsObservationLocked;
            Hold(Key.Q);
        }
        else
        {
            for (int i = 0; i < 3 && !flash.SwitchedOn; i++) { Hold(Key.F); yield return null; yield return null; Release(Key.F); yield return null; }
            yield return Aim(win.faceTarget.bounds.center);
        }
    }
    void StopDefending(BedroomEncounterKind k) { if (k == BedroomEncounterKind.Door) Release(Key.R); else if (k == BedroomEncounterKind.UnderBed) Release(Key.Space); else if (k == BedroomEncounterKind.Corpse) Release(Key.Q); }

    IEnumerator FreshNight(BedroomEncounterKind a, BedroomEncounterKind b)
    {
        held.Clear(); Apply(); d.automaticScheduling = false;
        p.introductions.DebugStartNight(3); p.night.nightDurationSeconds = 600;
        yield return Wait(() => p.State == BedroomPhase.NightGameplay && p.night.Running && c.reveal.Finished && p.CanUseNightDefenses);
        foreach (BedroomEncounterKind k in new[] { BedroomEncounterKind.Door, BedroomEncounterKind.Window, BedroomEncounterKind.UnderBed, BedroomEncounterKind.Corpse }) Enable(k, k == a || k == b);
        door.ResetEncounter(); win.ResetEncounter(); c.ResetEncounter(); win.panel.SetOpenAmount(0); flash.ResetLight();
        yield return new WaitForSeconds(QuietGap + .1f);
    }
    // First threat starts; the second is scheduled by the director ~0.5 s later while the first is still in its warning.
    IEnumerator StartPair(BedroomEncounterKind first, BedroomEncounterKind second)
    {
        Check(Force(first), "Night 3 " + Name(first) + " test encounter starts");
        yield return new WaitForSeconds(.4f);
        OnlyWeight(second); d.automaticScheduling = true; d.RestartAutomaticScheduling();
        yield return Wait(() => !Dormant(second), 3); d.automaticScheduling = false;
    }

    // "X defense waits while Y owns its defense": Y defends first; X reaches its defense stage ~0.5 s later.
    IEnumerator IncompatiblePair(BedroomEncounterKind owner, BedroomEncounterKind waiting)
    {
        yield return FreshNight(owner, waiting);
        Check(!d.CurrentSchedule.DefensesCompatible(owner, waiting), "Night 3 schedule lists " + Name(owner) + " + " + Name(waiting) + " as incompatible");
        yield return StartPair(owner, waiting);
        yield return Wait(() => InDefense(owner));
        yield return new WaitForSeconds(.25f); yield return Defend(owner);
        yield return Wait(() => d.IsDefenseHeld(Of(waiting)) || InDefense(waiting) || p.State != BedroomPhase.NightGameplay);
        Check(InDefense(owner) && !InDefense(waiting) && d.IsDefenseHeld(Of(waiting)), Name(waiting) + " defense waits while " + Name(owner) + " owns its defense");
        float ownerReleasedAt = -1, waitingStartedAt = -1; bool ownerFailed = false, waitingWasHeldUntilRelease = true;
        float end = Time.time + 20;
        while (Time.time < end && p.State == BedroomPhase.NightGameplay && waitingStartedAt < 0)
        {
            if (InDefense(owner)) { if (InDefense(waiting)) waitingWasHeldUntilRelease = false; }
            else if (held.Count > 0 && ownerReleasedAt < 0 && !Dormant(owner)) StopDefending(owner);
            if (ownerReleasedAt < 0 && Dormant(owner)) ownerReleasedAt = Time.time;
            if (InDefense(waiting)) waitingStartedAt = Time.time;
            ownerFailed |= door.State == DoorMonsterState.Attack || win.State == WindowMonsterState.Attack || under.State == UnderBedState.Attack || c.State == CorpseEncounterState.Surrender;
            yield return null;
        }
        Check(!ownerFailed && ownerReleasedAt > 0 && waitingStartedAt >= ownerReleasedAt + QuietGap - .05f && waitingWasHeldUntilRelease && FullReactionTime(waiting),
            Name(waiting) + " starts only after the " + Name(owner) + " encounter ends plus the quiet gap, with its full reaction time (gap " + (waitingStartedAt - ownerReleasedAt).ToString("F2") + " s)");
        StopDefending(owner);
        yield return new WaitForSeconds(.25f); yield return Defend(waiting);
        yield return Wait(() => Dormant(waiting) || p.State != BedroomPhase.NightGameplay, 15);
        Check(p.State == BedroomPhase.NightGameplay && Dormant(waiting), "player survives " + Name(owner) + " then " + Name(waiting) + " one after the other" + (p.State == BedroomPhase.NightGameplay ? "" : " (phase " + p.State + ", corpse failures " + c.FailedDefenses + ", facing corpse " + c.FacingCorpse + ", pull " + c.PullProgress.ToString("F2") + ", window failures " + win.FailedDefenses + "; " + aimNote + ")"));
        held.Clear(); Apply();
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        var night3 = oldSchedules[Mathf.Min(2, oldSchedules.Length - 1)];
        Check(night3.allowConcurrentDefense && night3.allowOverlappingWarnings, "saved Night 3 schedule allows overlapping warnings and concurrent defense");
        yield return IncompatiblePair(BedroomEncounterKind.Corpse, BedroomEncounterKind.Door);
        yield return IncompatiblePair(BedroomEncounterKind.Window, BedroomEncounterKind.UnderBed);
        yield return IncompatiblePair(BedroomEncounterKind.Window, BedroomEncounterKind.Corpse);
        yield return IncompatiblePair(BedroomEncounterKind.Corpse, BedroomEncounterKind.UnderBed);

        // A compatible pair still overlaps: door listening, then the window's attack warning ~0.5 s later.
        yield return FreshNight(BedroomEncounterKind.Door, BedroomEncounterKind.Window);
        Check(d.CurrentSchedule.DefensesCompatible(BedroomEncounterKind.Door, BedroomEncounterKind.Window), "Night 3 schedule lists door + window as compatible");
        yield return StartPair(BedroomEncounterKind.Door, BedroomEncounterKind.Window);
        yield return Wait(() => InDefense(BedroomEncounterKind.Door));
        yield return new WaitForSeconds(.25f); yield return Defend(BedroomEncounterKind.Door);
        yield return Wait(() => InDefense(BedroomEncounterKind.Window) || !InDefense(BedroomEncounterKind.Door));
        Check(InDefense(BedroomEncounterKind.Door) && InDefense(BedroomEncounterKind.Window) && !d.IsDefenseHeld(win) && win.ReactionWindow > win.Config.reactionWindow, "door and window defenses still overlap on Night 3 (window gets the concurrent grace)");
        yield return new WaitForSeconds(.25f); yield return Defend(BedroomEncounterKind.Window);
        yield return Wait(() => (Dormant(BedroomEncounterKind.Door) || door.State == DoorMonsterState.Retreat) && (Dormant(BedroomEncounterKind.Window) || win.State == WindowMonsterState.Retreat) || p.State != BedroomPhase.NightGameplay, 15);
        Check(p.State == BedroomPhase.NightGameplay && door.FailedDefenses == 0 && win.FailedDefenses == 0, "holding R while lighting the window survives both at once");
        held.Clear(); Apply();
    }
}
#endif
