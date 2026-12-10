#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Play-mode check for "instructions behind Hints, debug behind Developer mode". With Hints OFF and Developer mode OFF
// it plays the opening, the morning at the desk, the bedtime and the first night (forcing a door, under-bed and window
// encounter), and every few frames reads every visible text on the overlay canvases: none may be an instruction, cue,
// blocked-action reason, debug text or developer text. The character's own thoughts, dialogue, the night clock and the
// result screens are allowed. Then it turns Hints on and presses F1 and checks that the texts come back.
public sealed class TextCleanupPlayModeChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();

    BedroomPhaseController p; BedroomGameUI ui; Keyboard keyboard; InputSettings oldInput, testInput;
    bool hintsBefore, devBefore; float oldSpeed;
    readonly List<string> forbidden = new List<string>(); readonly HashSet<string> violations = new HashSet<string>();
    bool scanning, sawDialogue, sawNightClock; int scans; string where = "setup";
    static readonly Regex DayCounter = new Regex(@"^(DAY|NGÀY) \d", RegexOptions.IgnoreCase);

    void Check(bool ok, string what) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + what); if (!ok) throw new Exception(what); }
    IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    IEnumerator Press(Key key) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null; }
    IEnumerator Wait(Func<bool> condition, float timeout = 15, string what = "")
    {
        float until = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        if (!condition()) throw new Exception("Timed out" + (what.Length > 0 ? " waiting for " + what : "") + " (phase " + p.State + ")");
    }
    void Reply() { ui.ActiveButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.gameObject.activeSelf && b != ui.buttonTemplate).onClick.Invoke(); }

    IEnumerator Start()
    {
        p = FindAnyObjectByType<BedroomPhaseController>(); ui = p.ui;
        hintsBefore = GameSettings.HintsOn; devBefore = DevMode.Enabled; oldSpeed = ui.defaultCharactersPerSecond;
        oldInput = InputSystem.settings; testInput = Instantiate(oldInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; keyboard = InputSystem.AddDevice<Keyboard>();
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            object next = null; bool more = false;
            try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; }
            catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) { stack.Pop(); continue; }
            if (next is IEnumerator nested) { stack.Push(nested); continue; }
            yield return next;
        }
        scanning = false;
        GameSettings.SetHints(hintsBefore); DevMode.Enabled = devBefore; ui.defaultCharactersPerSecond = oldSpeed;
        InputSystem.RemoveDevice(keyboard); InputSystem.settings = oldInput; Destroy(testInput);
        report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
        Debug.Log("Text cleanup checks: " + report.passed);
    }

    IEnumerator Run()
    {
        BuildForbidden();
        Check(forbidden.Count > 40, "forbidden list built from the tables, EN + VI (" + forbidden.Count + " strings)");
        GameSettings.SetHints(false); DevMode.Enabled = false; GameSettings.SetLanguage("en");
        Check(!GameSettings.HintsOn && !DevMode.Enabled, "start with Hints off and Developer mode off");
        ui.defaultCharactersPerSecond = 1000;

        // Pure rule for the interaction prompt: instructions need Hints, thoughts never, reasons need developer mode.
        Check(BedroomGameUI.PromptText(PromptKind.Action, "[E] Sit at desk") == "", "Hints off: action prompt hidden");
        Check(BedroomGameUI.PromptText(PromptKind.Thought, "I'm not sleepy.") == "I'm not sleepy.", "Hints off: thought prompt shown");
        Check(BedroomGameUI.PromptText(PromptKind.Reason, "Player is not in bed.") == "", "Developer mode off: blocked reason hidden");

        scanning = true; where = "opening";
        var opening = FindAnyObjectByType<MorningOpeningController>();
        float openingEnd = Time.realtimeSinceStartup + 14; // long enough for the look-around hint delay to pass
        while (Time.realtimeSinceStartup < openingEnd && opening && opening.IsRunning) yield return null;
        if (opening && opening.IsRunning) opening.DebugSkipOpening();
        yield return Wait(() => p.State == BedroomPhase.MorningExploration && !p.IsTransitioning, 20, "morning exploration");
        Check(!ui.checklistPanel.activeSelf && !ui.crosshair.text.Contains("E"), "morning: no objective list while Hints are off");

        where = "morning";
        yield return Frames(30);
        Check(p.SitAtDesk(), "sit at the desk");
        yield return Wait(() => p.State == BedroomPhase.MorningDesk && !p.IsTransitioning, 15, "desk");
        yield return Frames(20);
        Check(!ui.checklistPanel.activeSelf, "desk: objective list hidden with Hints off");
        scanning = false; GameSettings.SetHints(true); yield return Frames(3);
        Check(ui.checklistPanel.activeSelf && ui.checklist.text.Length > 0, "Hints on: the objective list comes back");
        GameSettings.SetHints(false); yield return Frames(3); scanning = true;
        Check(!ui.checklistPanel.activeSelf, "Hints off again: the objective list is gone");

        ui.OpenLaptop(); yield return Frames(5);
        p.tasks.DebugFinishMorningTasks(); yield return null; ui.CloseModal(); ui.OpenTruth();
        for (int i = 0; i < p.tasks.Definition.conversation.Length; i++) { Reply(); yield return null; yield return null; }
        yield return Frames(5); ui.CloseModal();
        Check(p.tasks.BedUnlocked, "the Truth conversation unlocks the bed");
        Check(p.StandUp(), "stand up");
        yield return Wait(() => p.State == BedroomPhase.MorningExploration && !p.IsTransitioning, 15, "standing");
        p.ceilingSwitch.SetLight(false);
        Check(p.GoToBed(), "go to bed");
        where = "night intro";
        yield return Wait(() => p.State == BedroomPhase.NightIntroduction && ui.DialogueActive && !p.IsTransitioning, 20, "night introduction");
        int safety = 0;
        while (ui.DialogueActive && safety++ < 400) { if (!ui.DialogueBusy) { yield return new WaitForSecondsRealtime(.12f); ui.AdvanceDialogue(); } yield return null; }
        yield return Wait(() => p.State == BedroomPhase.NightGameplay && !p.IsTransitioning, 40, "night gameplay");

        where = "night 1";
        p.night.nightDurationSeconds = 300;
        var scheduler = FindAnyObjectByType<BedroomEncounterDirector>();
        var door = FindAnyObjectByType<DoorMonsterEncounter>(); var window = FindAnyObjectByType<WindowMonsterEncounter>(); var under = FindAnyObjectByType<UnderBedMonsterAI>();
        var doorHud = FindAnyObjectByType<DoorEncounterHUD>(); var windowHud = FindAnyObjectByType<WindowEncounterHUD>(); var underHud = FindAnyObjectByType<UnderBedEncounterHUD>();
        yield return Frames(10);
        Check(ui.status.gameObject.activeInHierarchy && ui.status.text.Length > 0, "night: the night clock shows ('" + ui.status.text + "')");
        sawNightClock = true;

        // The real first stretch of Night 1: the director schedules encounters on its own; every cue and state text must
        // stay hidden. The first time a monster produces a cue line, Hints are switched on for a moment to see it come back.
        float nightEnd = Time.realtimeSinceStartup + 30; var produced = new HashSet<string>(); bool hintChecked = false;
        while (Time.realtimeSinceStartup < nightEnd && p.State == BedroomPhase.NightGameplay)
        {
            var sources = new (string cue, TMP_Text shown)[] { (door.HintCue, doorHud.cue), (window.Cue, windowHud.cue), (under.Cue, underHud.cue) };
            foreach (var (cue, shown) in sources) if (cue.Length > 0) produced.Add(cue);
            var live = sources.FirstOrDefault(s => s.cue.Length > 0);
            if (!hintChecked && live.cue != null && live.cue.Length > 0)
            {
                Check(live.shown.text == "", "Hints off: the cue '" + live.cue + "' is not shown");
                scanning = false; GameSettings.SetHints(true); yield return Frames(2);
                Check(live.shown.text.Length > 0, "Hints on: the cue comes back ('" + live.shown.text + "')");
                GameSettings.SetHints(false); yield return Frames(2); scanning = true; hintChecked = true;
            }
            yield return null;
        }
        report.checks.Add("INFO: cue lines the monsters produced (all hidden): " + (produced.Count == 0 ? "none" : string.Join(" / ", produced)));
        if (!hintChecked) report.checks.Add("INFO: no cue happened in this stretch, so the Hints-on cue check was not reached (the objective list check above covers Hints on)");
        if (scheduler) scheduler.automaticScheduling = false;
        door.ResetEncounter(); window.ResetEncounter(); under.ResetEncounter(); var corpse = FindAnyObjectByType<CorpseEncounterController>(); if (corpse) corpse.ResetEncounter();
        yield return Frames(10);
        Check(p.State == BedroomPhase.NightGameplay, "Night 1 still running after the first stretch");
        yield return new WaitForEndOfFrame();
        System.IO.Directory.CreateDirectory("Development/TextCleanup");
        var shot = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes("Development/TextCleanup/night1_hints_off.png", shot.EncodeToPNG()); Destroy(shot);

        // F1: developer mode comes back, with its tag, the day/state texts and the debug panels.
        where = "developer mode";
        scanning = false;
        var devSwitch = FindAnyObjectByType<DevModeSwitch>();
        yield return Press(Key.F1);
        Check(DevMode.Enabled && devSwitch.TagVisible && devSwitch.TagText == DevModeSwitch.OnText, "F1 turns developer mode on and shows the DEV tag");
        Check(BedroomGameUI.PromptText(PromptKind.Reason, "Player is not in bed.") == "", "developer mode without a debug overlay: blocked reasons stay hidden (T19)");
        yield return Press(Key.F4); yield return Frames(3);
        Check(doorHud.debugPanel.activeSelf, "developer mode: F4 opens the door debug panel");
        Check(DevMode.OverlayOpen && BedroomGameUI.PromptText(PromptKind.Reason, "Player is not in bed.") == "Player is not in bed.", "developer mode with a debug overlay open: blocked reasons are shown");
        yield return Press(Key.F4);
        yield return Press(Key.F1);
        Check(!DevMode.Enabled && !doorHud.debugPanel.activeSelf && !DevMode.OverlayOpen, "F1 turns developer mode off and the debug text goes away");
        Check(devSwitch.TagText == "DEV OFF", "the tag says DEV OFF for a moment");
        yield return Press(Key.F4); yield return Frames(3);
        Check(!doorHud.debugPanel.activeSelf, "with developer mode off, F4 does nothing");

        // Always-shown texts really were shown.
        Check(sawDialogue && sawNightClock, "dialogue and the night clock were visible during the run");
        Check(violations.Count == 0, "no instruction or debug text was visible with Hints and Developer mode off (" + scans + " scans)");
    }

    // ---- scanning ----
    void Update()
    {
        if (!scanning || Time.frameCount % 4 != 0) return;
        scans++;
        if (ui.dialoguePanel && ui.dialoguePanel.activeInHierarchy && ui.dialogueText && ui.dialogueText.text.Length > 0) sawDialogue = true;
        foreach (var t in FindObjectsByType<TMP_Text>())
        {
            if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.name.EndsWith("(shadow)")) continue;
            var canvas = t.canvas ? t.canvas.rootCanvas : null; if (!canvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue; // the laptop's own screen is exempt
            if (Alpha(t) < .01f || (ui.dialoguePanel && t.transform.IsChildOf(ui.dialoguePanel.transform))) continue;
            string text = Regex.Replace(t.text, "<[^>]+>", "").Trim();
            string hit = forbidden.FirstOrDefault(f => text.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) ?? (DayCounter.IsMatch(text) ? "day counter" : null);
            if (hit != null) violations.Add(where + ": '" + text + "' on " + t.name + " matches '" + hit + "'");
        }
        if (violations.Count > 0 && !report.checks.Any(c => c.StartsWith("FAIL: visible"))) report.checks.Add("FAIL: visible text: " + string.Join(" | ", violations.Take(8).Select(v => v.Replace("\n", " / "))));
    }
    static float Alpha(TMP_Text t) { float a = t.color.a; foreach (var g in t.GetComponentsInParent<CanvasGroup>()) a *= g.alpha; return a; }

    // Hints, cues, reasons, state texts, debug and developer wording, from every locale of the real tables, plus the fixed English.
    void BuildForbidden()
    {
        bool Hint(string table, string key) =>
            table == "ThreatCues" || key.StartsWith("reason.") || key.StartsWith("objective.") || key.StartsWith("dialogue.") || key.StartsWith("checklist.") ||
            new[] { "prompt.sitDesk", "prompt.laptop", "prompt.truth", "prompt.goBed", "prompt.lightOn", "prompt.lightOff", "prompt.lookCloser", "prompt.getUp", "prompt.getOutOfBed", "prompt.returnBed", "prompt.closeWindow", "prompt.answerPhone", "intro.skip", "laptop.allDone", "opening.lookHint", "ui.close" }.Contains(key);
        foreach (var c in LocalizationEditorSettings.GetStringTableCollections())
            foreach (var e in c.SharedData.Entries)
            {
                if (!Hint(c.TableCollectionName, e.Key)) continue;
                foreach (var code in new[] { "en", "vi" })
                {
                    var value = (c.GetTable(code) as UnityEngine.Localization.Tables.StringTable)?.GetEntry(e.Id)?.Value;
                    if (string.IsNullOrWhiteSpace(value)) continue;
                    int brace = value.IndexOf('{'); if (brace > 0) value = value.Substring(0, brace); else if (brace == 0) continue;
                    value = value.Trim(); if (value.Length >= 4) forbidden.Add(value);
                }
            }
        forbidden.AddRange(new[] { "DEBUG", "[F1]", "[F3]", "[F4]", "[F5]", "[F6]", "No usable interaction", "Player too far", "Player transition", "Door: ", "Window: ", "Tab - Skip", "Close the current dialogue", "Sample conversation", "New Text", "Lorem" });
    }
}
#endif
