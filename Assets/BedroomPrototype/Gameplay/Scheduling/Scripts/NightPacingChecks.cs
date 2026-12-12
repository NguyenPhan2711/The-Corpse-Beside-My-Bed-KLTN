#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
// Plays Nights 1-3 from 12 AM to 6 AM with the saved configs and a fixed seed, defending with real key and mouse input at
// a higher time scale, and counts the encounters. At Night length Normal (5 minutes) it checks the encounter count per
// night, the gaps between threats, that every threat can be survived, and that the Night 3 introduction does not use night
// time. Then (T21) the same nights at Short and Medium: the length, the scaled first delay, and a table of first threat,
// threats per night and monsters seen (Development/Checks/NightLengths.txt); at Medium the first threat comes within 10 s and
// every monster of the night shows up. Then the torch case: on Night 3 the window has to wait for an under-bed attack while
// the player already lights the face. The Night length setting is put back afterwards.
public sealed class NightPacingChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();
    public int[] seeds = { 12345 };
    [Tooltip("Only record the counts (for trying other schedules).")] public bool measureOnly;
    public float speed = 5;
    [Tooltip("Skip to this night (for a closer look at one night).")] [Range(1, 3)] public int firstNight = 1;
    [Tooltip("Skip the full nights and only play the early-torch case.")] public bool torchCaseOnly;
    // Encounters per night at Normal (the corpse is counted separately on Night 3), and the shortest fair gaps in seconds.
    // T21 (shorter waits): seed 12345 gives 7 / 13 / 11 (+ corpse x3) and quiet gaps of 25 / 25 / 21 s
    // (was 4-5 / 5-9 / 6-10 encounters and 40 / 40 / 20 s; the recovery minimum divided by the 1.3 hourly ramp is 23 / 21.5 / 17 s).
    static readonly Vector2Int[] Expected = { new Vector2Int(6, 9), new Vector2Int(10, 16), new Vector2Int(9, 15) };
    static readonly float[] MinimumQuiet = { 22, 20, 16 }; const float MinimumBetweenStarts = 4.5f / 1.3f;

    BedroomPhaseController p; BedroomEncounterDirector d; CorpseEncounterController c; DoorMonsterEncounter door; WindowMonsterEncounter win; UnderBedMonsterAI under; NightFlashlightController flash;
    InputSettings oldInput, testInput; Keyboard keyboard; Mouse mouse; bool oldFixed; int oldSeed; float oldScale; bool lightKey, inputTaken; string lastThreat = "";
    GameSettings.NightLengthOption oldLength; readonly List<string> table = new List<string>();
    [Tooltip("Also play every night at Short and Medium for the length table.")] public bool lengthTable = true;
    void Check(bool value, string label) { report.checks.Add((value || measureOnly ? "PASS: " : "FAIL: ") + label); if (!value && !measureOnly) throw new Exception(label); }
    IEnumerator Wait(Func<bool> done, float timeout = 20) { float end = Time.realtimeSinceStartup + timeout; while (!done() && Time.realtimeSinceStartup < end) yield return null; if (!done()) throw new Exception("Timed out: phase=" + p.State + " line=" + p.ui.DialogueLineIndex); }

    IEnumerator Start()
    {
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        p = FindAnyObjectByType<BedroomPhaseController>(); c = p.corpse; d = c.director; door = d.door; win = d.window; under = d.underBed; flash = win.flashlight;
        oldFixed = d.useFixedSeed; oldSeed = d.fixedSeed; oldScale = Time.timeScale; d.useFixedSeed = true; oldLength = GameSettings.NightLength;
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
        GameSettings.SetNightLength(oldLength);
    }
    void OnDestroy() { Restore(); }

    IEnumerator Run()
    {
        yield return null; yield return null;
        GameSettings.SetNightLength(GameSettings.NightLengthOption.Normal);
        if (!torchCaseOnly) foreach (int seed in seeds) for (int night = firstNight; night <= 3; night++) yield return Night(night, seed);
        if (!torchCaseOnly && lengthTable)
            foreach (var length in new[] { GameSettings.NightLengthOption.Short, GameSettings.NightLengthOption.Medium })
            { GameSettings.SetNightLength(length); for (int night = firstNight; night <= 3; night++) yield return Night(night, seeds[0]); }
        if (table.Count > 0)
        {
            var text = "Night length table (seed " + seeds[0] + ", bot defending at x" + speed + "; times in night seconds)\nlength | night | length s | first threat | threats | monsters seen | all seen | result\n" + string.Join("\n", table) + "\n";
            System.IO.Directory.CreateDirectory("Development/Checks"); System.IO.File.WriteAllText("Development/Checks/NightLengths.txt", text); Debug.Log("[Pacing] " + text);
        }
        GameSettings.SetNightLength(GameSettings.NightLengthOption.Normal);
        yield return EarlyTorch(true); yield return EarlyTorch(false);
    }

    IEnumerator Night(int night, int seed)
    {
        Time.timeScale = 1; d.fixedSeed = seed; p.introductions.DebugStartNight(night); yield return Wait(() => p.ui.DialogueActive);
        var length = GameSettings.NightLength; bool normal = length == GameSettings.NightLengthOption.Normal; float seconds = length == GameSettings.NightLengthOption.Short ? 120 : length == GameSettings.NightLengthOption.Medium ? 180 : 300;
        Check(Mathf.Approximately(p.night.nightDurationSeconds, seconds) && Mathf.Approximately(d.Pace, seconds / d.nightSchedules[night - 1].nightSeconds), "Night " + night + " at " + length + " lasts " + seconds + " s (" + seconds / 6 + " s per hour), pace x" + d.Pace.ToString("F2"));
        // The introduction (Night 3: the glass breaking too) comes before the clock.
        float introStart = Time.realtimeSinceStartup; bool clockStood = true;
        while (p.State == BedroomPhase.NightIntroduction) { clockStood &= !p.night.Running && p.night.Elapsed == 0; if (!p.ui.DialogueBusy) p.ui.AdvanceDialogue(); yield return null; }
        if (night == 3 && normal) Check(clockStood && c.reveal.Finished && p.night.Elapsed < .5f, "the Night 3 introduction and fracture (" + (Time.realtimeSinceStartup - introStart).ToString("F0") + " s here) leave the full 5 minutes");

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
        // The length table: first threat (the director's first pick), threats, and which monsters showed up.
        var schedule = d.nightSchedules[night - 1]; var possible = new[] { BedroomEncounterKind.UnderBed, BedroomEncounterKind.Door, BedroomEncounterKind.Window, BedroomEncounterKind.Corpse }.Where(k => schedule.Weight(k) > 0).ToArray();
        var seenKinds = possible.Where(k => starts.Any(s => s.kind == k)).ToArray(); bool allSeen = seenKinds.Length == possible.Length; float first = d.FirstPickAt;
        string result = p.State == BedroomPhase.NightWon ? "survived" : "lost to " + p.LastLoseCause + " at " + (int)elapsed + " s";
        table.Add(length + " | " + night + " | " + seconds + " | " + first.ToString("F1") + " s | " + starts.Count + " | " + string.Join(",", seenKinds) + " | " + (allSeen ? "yes" : "NO (" + string.Join(",", possible.Except(seenKinds)) + " missing)") + " | " + result);
        Check(first > 0 && first <= d.ScaleDelay(schedule.initialDelay) + 1.5f, "Night " + night + " at " + length + ": the first pick at " + first.ToString("F1") + " s uses the scaled first delay " + d.ScaleDelay(schedule.initialDelay).ToString("F1") + " s (" + schedule.initialDelay + " s at Normal)");
        Check(Mathf.Abs(hourOne - p.night.nightDurationSeconds / 6) < .5f, "Night " + night + " at " + length + ": 1 AM after " + hourOne.ToString("F0") + " s");
        if (length == GameSettings.NightLengthOption.Medium) Check(first <= 10 && allSeen, "Night " + night + " at Medium: first threat within 10 s (" + first.ToString("F1") + " s) and every monster of the night shows up (" + string.Join(",", seenKinds) + ")");
        if (!normal) yield break;
        Check(p.State == BedroomPhase.NightWon, summary + " -> " + (p.State == BedroomPhase.NightWon ? "survived" : "lost to " + p.LastLoseCause + " at " + (int)elapsed + " s, " + lastThreat));
        var range = Expected[night - 1]; Check(others >= range.x && others <= range.y && (night != 3 || corpse >= 1), "Night " + night + ": " + range.x + "-" + range.y + " encounters" + (night == 3 ? ", and the corpse at least once" : ""));
        if (night > 1) Check(starts.Any(s => s.overlap), "Night " + night + " has overlapping cues"); else Check(!starts.Any(s => s.overlap), "Night 1 threats never overlap");
        Check(shortest >= MinimumQuiet[night - 1] && closest >= MinimumBetweenStarts, "Night " + night + ": at least " + MinimumQuiet[night - 1] + " s to recover once everything is quiet, and never two starts at once");
    }

    // Under-bed attack first, the window 4 s later (the sequence that used to empty the battery), saved Night 3 timings.
    // The player puts the torch on the face as soon as it shows and keeps it there, also under the blanket.
    IEnumerator EarlyTorch(bool openWindow)
    {
        string name = openWindow ? "open window" : "closed window"; var saved = d.nightSchedules; bool auto = d.automaticScheduling, noFakes = d.disableFakeOuts, skip = p.introductions.debugAutoSkipAllIntroductions;
        var night3 = Instantiate(saved[2]); night3.underBedWeight = night3.doorWeight = night3.corpseWeight = 0; night3.windowWeight = 1; night3.initialDelay = 0; night3.useShuffleBag = false;
        try
        {
            Time.timeScale = 1; d.automaticScheduling = false; d.disableFakeOuts = true; p.introductions.debugAutoSkipAllIntroductions = true;
            p.introductions.DebugStartNight(3); yield return Wait(() => p.CanUseNightDefenses && c.reveal.Finished); yield return new WaitForSeconds(d.quietInterval + .5f); // past the quiet gap of whatever ended before
            d.nightSchedules = new[] { saved[0], saved[1], night3 }; flash.ResetLight(); win.panel.SetOpenAmount(openWindow ? 1 : 0); int repelled = win.SuccessfulDefenses, hidden = under.SuccessfulDefenses;
            Check(under.ForceStartEncounter(), "Night 3 " + name + ": under-bed attack starts"); yield return new WaitForSeconds(openWindow ? 4.2f : 1);
            d.automaticScheduling = true; d.RestartAutomaticScheduling(); yield return Wait(() => win.State != WindowMonsterState.Dormant, 3); d.automaticScheduling = false;
            float shone = 0, waited = 0, chargeBefore = -1, chargeAfter = -1, deepest = 0, readyDepth = -1, brightness = 1, readyBrightness = -1; bool counted = false, fullTime = false; bedSince = -1; lightKey = false; float end = Time.time + 40; var block = new MaterialPropertyBlock(); var skin = win.visual.GetComponentInChildren<Renderer>(true); int colour = Shader.PropertyToID("_BaseColor");
            // The root no longer moves (T13): how far back the face is = the head bone's distance from the bed camera.
            float Depth() => Vector3.Distance(win.head.position, p.view.transform.position);
            float Brightness() { skin.GetPropertyBlock(block, 0); return block.isEmpty ? 1 : block.GetColor(colour).maxColorComponent / Mathf.Max(.001f, skin.sharedMaterial.GetColor(colour).maxColorComponent); }
            while (p.State == BedroomPhase.NightGameplay && win.State != WindowMonsterState.Retreat && Time.time < end)
            {
                bool face = win.State == WindowMonsterState.HeadEmerging || win.State == WindowMonsterState.AttackWarning; var keys = new List<Key>();
                if (Reacted(under.State == UnderBedState.FullyExposed || under.State == UnderBedState.PlayerHiding || under.State == UnderBedState.Retreat, ref bedSince)) keys.Add(Key.Space);
                if (face) Aim(win.faceTarget.bounds.center); lightKey = face && !flash.SwitchedOn && !lightKey && !flash.DepletedLockout; if (lightKey) keys.Add(Key.F);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                if (win.State == WindowMonsterState.HeadEmerging)
                {
                    counted |= win.Exposure > 0;
                    if (flash.SwitchedOn && flash.OnUnreadyFace) { if (chargeBefore < 0) chargeBefore = flash.Charge; chargeAfter = flash.Charge; shone += Time.deltaTime; }
                    if (win.IsWaiting) waited += Time.deltaTime; if (d.IsDefenseHeld(win) && waited > win.Config.waitingLeanInSeconds + .1f) { deepest = Mathf.Max(deepest, Depth()); brightness = Brightness(); }
                }
                else if (win.State == WindowMonsterState.AttackWarning && readyDepth < 0) { readyDepth = Depth(); readyBrightness = Brightness(); fullTime = win.RemainingReaction >= win.ReactionWindow - .15f; }
                yield return new WaitForEndOfFrame();
            }
            string result = "waited " + waited.ToString("F1") + " s, face lit for " + shone.ToString("F1") + " s before it was ready, charge " + chargeBefore.ToString("F0") + " -> " + chargeAfter.ToString("F0"); Debug.Log("[Pacing] early torch, " + name + ": " + result + ", head-to-camera " + deepest.ToString("F2") + " m -> " + readyDepth.ToString("F2") + " m" + ", brightness " + brightness.ToString("F2") + " -> " + readyBrightness.ToString("F2") + " | " + p.State + " " + win.State);
            Check(p.State == BedroomPhase.NightGameplay && win.SuccessfulDefenses == repelled + 1 && under.SuccessfulDefenses == hidden + 1, "Night 3 " + name + ": torch on early and kept on, under-bed and window both survived (" + result + ")");
            Check(waited > 3 && shone > 3 && chargeBefore - chargeAfter < 2 && !counted, "Night 3 " + name + ": light on the waiting face costs no battery and does not count as repelling");
            Check(readyDepth > 0 && deepest > readyDepth + .1f && brightness < .5f && readyBrightness > .98f && fullTime, "Night 3 " + name + ": the waiting face is further back and dimmer, then fully in and bright with its full reaction time");
        }
        finally { d.nightSchedules = saved; d.automaticScheduling = auto; d.disableFakeOuts = noFakes; p.introductions.debugAutoSkipAllIntroductions = skip; Destroy(night3); InputSystem.QueueStateEvent(keyboard, new KeyboardState()); lightKey = false; }
    }

    // One frame of a player who answers each threat a human moment after it needs an answer. (The door is heard opening
    // for 2 s, so the breath is held as it starts listening. The torch is saved until the face is fully in: while another
    // defense holds the window back, light does not count yet. EarlyTorch covers the player who does not wait.)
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
