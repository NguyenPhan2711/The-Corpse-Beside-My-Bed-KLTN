#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Checks for the 2026-12-13 changes:
// - a jump straight into a night (Main menu > Chapters, developer jump) has the ceiling lamp off and the night light at once;
// - wrong defense: during the door monster's listening, another monster's key is forgiven once on Night 1 (a jolt and a cue)
//   and is an instant loss on Night 2; switching the torch OFF never counts; the right key still works.
// The door is the test subject (its timings are shortened); the other monsters are switched off for the run.
public sealed class WrongDefenseChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); public List<string> diagnostics = new List<string>(); }
    public Result report = new Result();
    BedroomPhaseController p; BedroomEncounterDirector d; DoorMonsterEncounter door; Keyboard keyboard; InputSettings original, test; DoorEncounterConfig[] originals;
    NightIntroductionController intro; bool introWas; CorpseEncounterController corpse; bool corpseWas; SchedulingTestOverride scope;

    void Check(bool ok, string label) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + label); if (!ok) throw new Exception(label); }
    void Key(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
    IEnumerator Frames(int n = 3) { for (int i = 0; i < n; i++) yield return null; }
    IEnumerator Wait(Func<bool> condition, string what, float seconds = 10)
    {
        float end = Time.realtimeSinceStartup + seconds; while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        if (!condition()) throw new Exception("Timed out waiting for " + what + " (door " + door.State + ", phase " + p.State + ")");
    }
    IEnumerator NightGameplay(int day)
    {
        Key(); yield return Frames(2); p.BeginIntroductionAt(day);
        yield return Wait(() => p.State == BedroomPhase.NightGameplay && door.NightActive && !p.IsTransitioning, "night " + day + " gameplay");
        yield return Frames(2);
    }
    IEnumerator Listening()
    {
        bool started = false; float until = Time.realtimeSinceStartup + 4;
        while (!started && Time.realtimeSinceStartup < until) { started = door.ForceStartEncounter(); if (!started) yield return null; } // the director may need a moment after a retry
        Check(started, "the door encounter starts (night " + p.tasks.CurrentDay + ")");
        yield return Wait(() => door.State == DoorMonsterState.Listening, "listening");
        Key(UnityEngine.InputSystem.Key.R); yield return Frames(); // the right defense, pressed in its moment
    }

    IEnumerator Start()
    {
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        intro = FindAnyObjectByType<NightIntroductionController>(); if (intro) { introWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true; }
        door = FindAnyObjectByType<DoorMonsterEncounter>(); p = door.phases; d = door.director;
        scope = SchedulingTestOverride.Configure(d, 1000); d.automaticScheduling = false;
        original = InputSystem.settings; test = Instantiate(original);
        test.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; test.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = test; keyboard = InputSystem.AddDevice<Keyboard>("WrongDefenseKeyboard");
        originals = door.nightConfigs; door.nightConfigs = originals.Select(Instantiate).ToArray();
        foreach (var c in door.nightConfigs) { c.initialDelay = 1000; c.footstepsDuration = .25f; c.approachSilence = .1f; c.gentleDuration = .25f; c.aggressiveDuration = .3f; c.silenceAfterBanging = .2f; c.handleDuration = .15f; c.openingDuration = .4f; c.retreatDuration = .5f; c.cooldown = new Vector2(1000, 1000); c.attackDuration = .2f; }
        FindAnyObjectByType<UnderBedMonsterAI>().SetEncountersEnabled(false); FindAnyObjectByType<WindowMonsterEncounter>().SetEncountersEnabled(false);
        corpse = FindAnyObjectByType<CorpseEncounterController>(); if (corpse) { corpseWas = corpse.encountersEnabled; corpse.encountersEnabled = false; }
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            object next = null; bool more = false;
            try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; } catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) { stack.Pop(); continue; }
            if (next is IEnumerator nested) { stack.Push(nested); continue; }
            yield return next;
        }
        Key(); InputSystem.RemoveDevice(keyboard); InputSystem.settings = original; Destroy(test);
        foreach (var c in door.nightConfigs) Destroy(c); door.nightConfigs = originals;
        if (scope) Destroy(scope.gameObject); if (intro) intro.debugAutoSkipAllIntroductions = introWas; if (corpse) corpse.encountersEnabled = corpseWas;
        report.finished = true; report.passed = report.error == null;
        Debug.Log("Wrong defense checks: " + report.passed + " " + report.error);
    }

    IEnumerator Run()
    {
        yield return null;
        // ---- Chapters: a night jump with the evening lamp on
        p.ceilingSwitch.SetLight(true);
        yield return NightGameplay(1);
        Check(!p.ceilingSwitch.IsOn, "a jump straight into a night switches the ceiling lamp off");
        Check(p.timeOfDayLighting.IsNight && !p.timeOfDayLighting.IsBlending, "a jump straight into a night has the night light at once (no 3 s fade from the day)");

        // ---- Night 1: one warning, then a loss
        int warnings = d.WrongDefenseWarnings, losses = d.WrongDefenseLosses;
        yield return Listening();
        Check(door.State == DoorMonsterState.Listening && d.WrongDefenseWarnings == warnings, "holding R at the door is not a wrong defense");
        Key(UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.Space); yield return Frames();
        Check(d.WrongDefenseWarnings == warnings + 1 && d.WrongDefenseLosses == losses && door.State == DoorMonsterState.Listening, "Night 1: Space at the door is forgiven once (warning " + d.WrongDefenseWarnings + ", door " + door.State + ")");
        Check(d.WrongDefenseCue.Length > 0 && d.LastWrongDefense == BedroomEncounterDirector.DefenseKey.Blanket, "the warning has its cue line ('" + d.WrongDefenseCue + "')");
        Key(UnityEngine.InputSystem.Key.R); yield return Frames(2);
        Key(UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.Space); yield return Frames();
        Check(d.WrongDefenseLosses == losses + 1 && door.State == DoorMonsterState.Attack, "Night 1: a second wrong defense the same night makes the door attack (" + door.State + ")");
        yield return Wait(() => p.State == BedroomPhase.NightLost, "the night is lost");

        // ---- Night 1 again (Try again): the warning is back
        Key(); yield return Frames(2); p.RetryNight();
        yield return Wait(() => p.State == BedroomPhase.NightGameplay && door.NightActive && !p.IsTransitioning, "the retried night");
        warnings = d.WrongDefenseWarnings; losses = d.WrongDefenseLosses;
        yield return Listening();
        Key(UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.Q); yield return Frames();
        Check(d.WrongDefenseWarnings == warnings + 1 && d.WrongDefenseLosses == losses && door.State == DoorMonsterState.Listening, "a retried Night 1 gets its warning back (Q at the door)");
        Key(UnityEngine.InputSystem.Key.R);
        yield return Wait(() => door.State == DoorMonsterState.Retreat, "the door retreats");
        Check(door.SuccessfulDefenses > 0, "after the warning the right defense still wins");

        // ---- Night 2: an instant loss
        yield return NightGameplay(2);
        losses = d.WrongDefenseLosses; warnings = d.WrongDefenseWarnings;
        yield return Listening();
        Key(UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.F); yield return Frames();
        Check(d.WrongDefenseLosses == losses + 1 && d.WrongDefenseWarnings == warnings && door.State == DoorMonsterState.Attack, "Night 2: switching the torch on at the door is an instant loss (" + door.State + ")");
        yield return Wait(() => p.State == BedroomPhase.NightLost, "the night is lost");

        // ---- Night 2: switching the torch OFF is not a defense, and the right key wins
        yield return NightGameplay(2);
        var torch = d.window.flashlight;
        Key(UnityEngine.InputSystem.Key.F); yield return Frames(); Key(); yield return Frames();
        Check(torch.SwitchedOn, "with no monster in its moment, the torch switches on freely");
        losses = d.WrongDefenseLosses; int wins = door.SuccessfulDefenses;
        yield return Listening();
        Key(UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.F); yield return Frames();
        Check(!torch.SwitchedOn && d.WrongDefenseLosses == losses && door.State == DoorMonsterState.Listening, "switching the torch off at the door is not a wrong defense");
        Key(UnityEngine.InputSystem.Key.R);
        yield return Wait(() => door.State == DoorMonsterState.Retreat, "the door retreats");
        Check(door.SuccessfulDefenses == wins + 1, "Night 2: the right defense (R) still wins");
        Key(); yield return Frames(2);
    }
}
#endif
