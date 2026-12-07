#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
// Plays Nights 1-3 from 12 AM to 6 AM with the saved configs and a fixed seed, defending with real key and mouse input at
// a higher time scale, and counts the encounters. Checks the configured length (5 minutes), the encounter count per night,
// the gaps between threats, that every threat can be survived, and that the Night 3 introduction does not use night time.
public sealed class NightPacingChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();
    public int[] seeds = { 12345 };
    [Tooltip("Only record the counts (for trying other schedules).")] public bool measureOnly;
    public float speed = 5;
    [Tooltip("Skip to this night (for a closer look at one night).")] [Range(1, 3)] public int firstNight = 1;
    // Encounters per night (the corpse is counted separately on Night 3), and the shortest fair gaps in seconds.
    static readonly Vector2Int[] Expected = { new Vector2Int(4, 5), new Vector2Int(5, 9), new Vector2Int(6, 10) };
    static readonly float[] MinimumQuiet = { 40, 40, 20 }; const float MinimumBetweenStarts = 4.5f / 1.3f;

    BedroomPhaseController p; BedroomEncounterDirector d; CorpseEncounterController c; DoorMonsterEncounter door; WindowMonsterEncounter win; UnderBedMonsterAI under; NightFlashlightController flash;
    InputSettings oldInput, testInput; Keyboard keyboard; Mouse mouse; bool oldFixed; int oldSeed; float oldScale; bool lightKey, inputTaken; string lastThreat = "";
    void Check(bool value, string label) { report.checks.Add((value || measureOnly ? "PASS: " : "FAIL: ") + label); if (!value && !measureOnly) throw new Exception(label); }
    IEnumerator Wait(Func<bool> done, float timeout = 20) { float end = Time.realtimeSinceStartup + timeout; while (!done() && Time.realtimeSinceStartup < end) yield return null; if (!done()) throw new Exception("Timed out: phase=" + p.State + " line=" + p.ui.DialogueLineIndex); }

    IEnumerator Start()
    {
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        p = FindAnyObjectByType<BedroomPhaseController>(); c = p.corpse; d = c.director; door = d.door; win = d.window; under = d.underBed; flash = win.flashlight;
        oldFixed = d.useFixedSeed; oldSeed = d.fixedSeed; oldScale = Time.timeScale; d.useFixedSeed = true;
        oldInput = InputSystem.settings; testInput = Instantiate(oldInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; inputTaken = true; keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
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
        Debug.Log("Night pacing checks: " + report.passed + " " + report.error);
    }
    void Restore()
    {
        if (!inputTaken) return; inputTaken = false; // a flag: leaving Play mode midway may already have destroyed testInput
        Time.timeScale = oldScale; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
        InputSystem.settings = oldInput; if (testInput) Destroy(testInput); if (d) { d.useFixedSeed = oldFixed; d.fixedSeed = oldSeed; }
    }
    void OnDestroy() { Restore(); }

    IEnumerator Run()
    {
        yield return null; yield return null;
        foreach (int seed in seeds) for (int night = firstNight; night <= 3; night++) yield return Night(night, seed);
    }

    IEnumerator Night(int night, int seed)
    {
        Time.timeScale = 1; d.fixedSeed = seed; p.introductions.DebugStartNight(night); yield return Wait(() => p.ui.DialogueActive);
        Check(Mathf.Approximately(p.night.nightDurationSeconds, d.nightSchedules[night - 1].nightSeconds) && Mathf.Approximately(p.night.nightDurationSeconds, 300), "Night " + night + " lasts 5 minutes, from its schedule asset (50 s per hour)");
        // The introduction (Night 3: the glass breaking too) comes before the clock.
        float introStart = Time.realtimeSinceStartup; bool clockStood = true;
        while (p.State == BedroomPhase.NightIntroduction) { clockStood &= !p.night.Running && p.night.Elapsed == 0; if (!p.ui.DialogueBusy) p.ui.AdvanceDialogue(); yield return null; }
        if (night == 3) Check(clockStood && c.reveal.Finished && p.night.Elapsed < .5f, "the Night 3 introduction and fracture (" + (Time.realtimeSinceStartup - introStart).ToString("F0") + " s here) leave the full 5 minutes");

        Time.timeScale = speed; int seen = d.SelectionCount; var starts = new List<(float at, BedroomEncounterKind kind, bool overlap)>(); var quiet = new List<float>(); float quietSince = -1; int before = 0; float elapsed = 0, hourOne = -1;
        while (p.State == BedroomPhase.NightGameplay)
        {
            elapsed = p.night.Elapsed; if (hourOne < 0 && p.night.Hour >= 1) hourOne = elapsed;
            if (d.SelectionCount != seen)
            {
                seen = d.SelectionCount; starts.Add((elapsed, d.LastSelected, d.ActiveCount > 1));
                if (quietSince >= 0 && d.ActiveCount == 1) quiet.Add(elapsed - quietSince); quietSince = -1;
            }
            if (before > 0 && d.ActiveCount == 0) quietSince = elapsed;
            before = d.ActiveCount; Defend();
            if (c.State == CorpseEncounterState.Reaching) lastThreat = "pull " + c.PullProgress.ToString("F2") + " facing " + c.FacingCorpse + " release needed " + c.RequiresRelease;
            if (win.State == WindowMonsterState.AttackWarning) lastThreat = "torch " + (flash.IsEmitting ? "lit" : "dark") + ", charge " + flash.ChargeFraction.ToString("P0") + (flash.DepletedLockout ? " (empty, locked out)" : "") + ", window reaction left " + win.RemainingReaction.ToString("F1") + " s";
            yield return new WaitForEndOfFrame();
        }
        Time.timeScale = 1; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); lightKey = false;
        int corpse = starts.Count(s => s.kind == BedroomEncounterKind.Corpse), others = starts.Count - corpse; float closest = starts.Zip(starts.Skip(1), (a, b) => b.at - a.at).DefaultIfEmpty(999).Min(), shortest = quiet.DefaultIfEmpty(999).Min();
        string summary = "Night " + night + " (seed " + seed + ", session seed " + (seed + (night - 1) * 7919) + "): " + others + " encounters" + (night == 3 ? " + corpse x" + corpse : "") + ", " + starts.Count(s => s.overlap) + " overlapping; shortest quiet " + shortest.ToString("F0") + " s, closest starts " + closest.ToString("F1") + " s; " + string.Join(", ", starts.Select(s => (s.overlap ? "+" : "") + s.kind + "@" + (int)s.at));
        Debug.Log("[Pacing] " + summary + " | " + p.State + " | " + lastThreat);
        Check(p.State == BedroomPhase.NightWon, summary + " -> " + (p.State == BedroomPhase.NightWon ? "survived" : "lost to " + p.LastLoseCause + " at " + (int)elapsed + " s, " + lastThreat));
        Check(Mathf.Abs(hourOne - p.night.nightDurationSeconds / 6) < .5f, "Night " + night + ": 1 AM after " + hourOne.ToString("F0") + " s");
        var range = Expected[night - 1]; Check(others >= range.x && others <= range.y && (night != 3 || corpse >= 1), "Night " + night + ": " + range.x + "-" + range.y + " encounters" + (night == 3 ? ", and the corpse at least once" : ""));
        if (night > 1) Check(starts.Any(s => s.overlap), "Night " + night + " has overlapping cues"); else Check(!starts.Any(s => s.overlap), "Night 1 threats never overlap");
        Check(shortest >= MinimumQuiet[night - 1] && closest >= MinimumBetweenStarts, "Night " + night + ": at least " + MinimumQuiet[night - 1] + " s to recover once everything is quiet, and never two starts at once");
    }

    // One frame of a player who answers each threat a human moment after it needs an answer. (The door is heard opening
    // for 2 s, so the breath is held as it starts listening. The torch is saved until the face is fully in: while another
    // defense holds the window back, the head can wait ~9 s, light does not count yet, and a full charge lasts 8 s.)
    const float ReactionSeconds = .4f; float bedSince = -1, pullSince = -1, faceSince = -1;
    static bool Reacted(bool needed, ref float since) { if (!needed) { since = -1; return false; } if (since < 0) since = Time.time; return Time.time - since >= ReactionSeconds; }
    void Defend()
    {
        var keys = new List<Key>();
        if (door.State == DoorMonsterState.Listening) keys.Add(Key.R);
        if (Reacted(under.State == UnderBedState.FullyExposed || under.State == UnderBedState.PlayerHiding || under.State == UnderBedState.Retreat, ref bedSince)) keys.Add(Key.Space);
        bool pull = c.State == CorpseEncounterState.Reaching || c.State == CorpseEncounterState.Resisting, light = Reacted(win.State == WindowMonsterState.AttackWarning, ref faceSince);
        bool resist = Reacted(pull, ref pullSince); if (pull) { Aim(c.head.position); if (resist && c.FacingCorpse) keys.Add(Key.Q); } else if (light) Aim(win.faceTarget.bounds.center);
        lightKey = light != flash.SwitchedOn && !lightKey && !flash.DepletedLockout; if (lightKey) keys.Add(Key.F);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
    }
    // Turns within the bed camera's yaw limits, like a player has to.
    void Aim(Vector3 target)
    {
        p.CaptureCursor(); Vector2 want = Angles(target - p.view.transform.position), now = Angles(p.view.transform.forward);
        InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(want.x - now.x, -(want.y - now.y)) / p.movement.mouseSensitivity);
    }
    Vector2 Angles(Vector3 direction) { var local = p.nightCameraAnchor.InverseTransformDirection(direction.normalized); return new Vector2(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg); }
}
#endif
