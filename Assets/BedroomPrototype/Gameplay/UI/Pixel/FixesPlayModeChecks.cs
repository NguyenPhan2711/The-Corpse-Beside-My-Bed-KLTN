#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Light checks for "faster play mode, readable text, breath feedback". Meant to be queued twice in a row
// (PlayModeCheckRunner.RunAll("FixesPlayModeChecks,FixesPlayModeChecks")): with domain reload off, the second Play session
// proves that no static state leaks from the first. Every run: clean statics, morning -> Night 1 -> lose -> retry.
// First run only: Vietnamese text at 1920x1080 and 1280x720 (glyphs, overflow, 70% line width), and holding R until the gasp.
public sealed class FixesPlayModeChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();
    const string RunKey = "FixesPlayModeChecks.Run", Folder = "Development/Fixes/";

    BedroomPhaseController p; BedroomGameUI ui; Keyboard keyboard; InputSettings oldInput, testInput; TMP_FontAsset font;
    string label = "setup"; int originalSize = -1; float oldSpeed; string oldLanguage; bool oldHints;

    void Check(bool ok, string what) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + label + ": " + what); if (!ok) throw new Exception(label + ": " + what); }
    IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    IEnumerator Wait(Func<bool> condition, float timeout = 20, string what = "")
    {
        float until = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        if (!condition()) throw new Exception(label + ": timed out waiting for " + what + " (phase " + p.State + ")");
    }
    void Reply() { ui.ActiveButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.gameObject.activeSelf && b != ui.buttonTemplate).onClick.Invoke(); }

    IEnumerator Start()
    {
        int run = UnityEditor.SessionState.GetInt(RunKey, 0) + 1; UnityEditor.SessionState.SetInt(RunKey, run);
        p = FindAnyObjectByType<BedroomPhaseController>(); ui = p.ui;
        font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/BedroomPrototype/Fonts/Tiny5/Tiny5-Regular Pixel.asset");
        oldSpeed = ui.defaultCharactersPerSecond; oldLanguage = GameSettings.CurrentLanguage; oldHints = GameSettings.HintsOn;
        oldInput = InputSystem.settings; testInput = Instantiate(oldInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; keyboard = InputSystem.AddDevice<Keyboard>();
        var pointers = InputSystem.devices.OfType<UnityEngine.InputSystem.Pointer>().Where(d => d.enabled).ToList(); foreach (var d in pointers) InputSystem.DisableDevice(d);
        var stack = new Stack<IEnumerator>(); stack.Push(Run(run));
        while (stack.Count > 0)
        {
            object next = null; bool more = false;
            try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; }
            catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) { stack.Pop(); continue; }
            if (next is IEnumerator nested) { stack.Push(nested); continue; }
            yield return next;
        }
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
        if (GamePause.IsPaused && ui.pauseMenu) ui.pauseMenu.Resume();
        ui.CancelDialogue(); ui.DismissResult();
        GameSettings.SetLanguage(oldLanguage); GameSettings.SetHints(oldHints); ui.defaultCharactersPerSecond = oldSpeed;
        if (originalSize >= 0) SelectSize(originalSize);
        InputSystem.RemoveDevice(keyboard); foreach (var d in pointers) if (d.added) InputSystem.EnableDevice(d);
        InputSystem.settings = oldInput; Destroy(testInput);
        if (run >= 2) UnityEditor.SessionState.EraseInt(RunKey);
        report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
    }

    IEnumerator Run(int run)
    {
        label = "run " + run + " start";
        Check(UnityEditor.EditorSettings.enterPlayModeOptionsEnabled && (UnityEditor.EditorSettings.enterPlayModeOptions & UnityEditor.EnterPlayModeOptions.DisableDomainReload) != 0, "Enter Play Mode Options: domain reload off");
        Check(!DevMode.Enabled && !GamePause.IsPaused && Mathf.Approximately(Time.timeScale, 1) && AudioListener.volume > 0 && !AudioListener.pause, "statics start clean (developer mode off, not paused, time scale 1, audio on)");
        Check(PixelUi.Scale == Mathf.Max(1, Screen.height / 360), "pixel scale is floor(height / 360)");
        ui.defaultCharactersPerSecond = 1000;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        yield return Wait(() => p.State == BedroomPhase.MorningExploration && !p.IsTransitioning, 20, "morning");
        Check(true, "the game starts in the morning");

        if (run == 1)
        {
            GameSettings.SetLanguage("vi");
            foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) }) { label = w + "x" + h + " vi"; SetGameView(w, h); yield return Frames(6); yield return Texts(w, h); }
            label = "1920x1080 vi"; SetGameView(1920, 1080); yield return Frames(4);
        }

        label = "run " + run + " flow";
        Check(p.SitAtDesk(), "sit at the desk");
        yield return Wait(() => p.State == BedroomPhase.MorningDesk && !p.IsTransitioning, 15, "desk");
        ui.OpenLaptop(); yield return Frames(3); p.tasks.DebugFinishMorningTasks(); yield return null; ui.CloseModal(); ui.OpenTruth();
        for (int i = 0; i < p.tasks.Definition.conversation.Length; i++) { Reply(); yield return null; yield return null; }
        yield return Frames(3); ui.CloseModal();
        Check(p.StandUp(), "stand up");
        yield return Wait(() => p.State == BedroomPhase.MorningExploration && !p.IsTransitioning, 15, "standing");
        p.ceilingSwitch.SetLight(false);
        Check(p.GoToBed(), "go to bed");
        yield return Wait(() => p.State == BedroomPhase.NightIntroduction && ui.DialogueActive && !p.IsTransitioning, 20, "Night 1 introduction");
        int safety = 0;
        while (ui.DialogueActive && safety++ < 400) { if (!ui.DialogueBusy) { yield return new WaitForSecondsRealtime(.12f); ui.AdvanceDialogue(); } yield return null; }
        yield return Wait(() => p.State == BedroomPhase.NightGameplay && !p.IsTransitioning, 40, "Night 1 gameplay");
        Check(true, "Night 1 begins");
        var scheduler = FindAnyObjectByType<BedroomEncounterDirector>(); if (scheduler) scheduler.automaticScheduling = false;
        FindAnyObjectByType<DoorMonsterEncounter>().ResetEncounter(); FindAnyObjectByType<WindowMonsterEncounter>().ResetEncounter(); FindAnyObjectByType<UnderBedMonsterAI>().ResetEncounter();

        if (run == 1) { label = "breath"; yield return Breath(); }

        label = "run " + run + " retry";
        p.LoseNight(LoseCause.Door);
        yield return Wait(() => p.State == BedroomPhase.NightLost && ui.nightScreens.IsShowing && !ui.nightScreens.InBlackHold, 15, "game over");
        p.RetryNight();
        yield return Wait(() => (p.State == BedroomPhase.NightIntroduction || p.State == BedroomPhase.NightGameplay) && !p.IsTransitioning, 20, "the retried night");
        Check(!ui.nightScreens.IsShowing && !GamePause.IsPaused && Mathf.Approximately(Time.timeScale, 1) && AudioListener.volume > 0, "retry restores the night (screen gone, time and audio back)");
    }

    // ---- Vietnamese text at one resolution ----
    IEnumerator Texts(int w, int h)
    {
        Check(Screen.width == w && Screen.height == h, "Game view at " + w + "x" + h);
        Check(ui.prompt.canvas.rootCanvas.scaleFactor == Mathf.Max(1, h / 360), "HUD scale x" + Mathf.Max(1, h / 360));
        // Longest Vietnamese Truth line with replies, then a thought.
        string longest = Enumerable.Range(1, 7).Select(i => GameText.Get(GameText.Morning, "day1.talk" + i + ".line")).OrderByDescending(s => s.Length).First();
        yield return ShowLine("TheTruth", longest, new[] { GameText.Get(GameText.Morning, "day1.talk4.reply1"), GameText.Get(GameText.Morning, "day1.talk4.reply2") });
        var box = (RectTransform)ui.dialoguePanel.transform;
        Check(box.rect.width * ui.prompt.canvas.rootCanvas.scaleFactor <= Screen.width * PixelUi.MaxLineShare + 1, "dialogue lines no wider than 70% of the screen");
        Check(Mathf.Approximately(ui.dialogueText.fontSize, 16) && ui.dialogueText.color == PixelUi.TextColor && Mathf.Abs(ui.dialoguePanel.GetComponent<UnityEngine.UI.Image>().color.a - .85f) < .01f, "dialogue: size 16, #F2EEE4, box black 85%");
        Inspect("dialogue + replies");
        if (h == 1080) yield return Shot("1080p_vi_dialogue");
        ui.CancelDialogue(); yield return Frames(2);
        yield return ShowLine("Thought", GameText.UI("prompt.truthLater"), null); Inspect("thought"); ui.CancelDialogue(); yield return Frames(2);

        Check(ui.pauseMenu.Open(), "pause opens"); yield return Frames(2); Inspect("pause");
        var menu = ui.pauseMenu.ButtonRoot.GetComponent<PixelMenu>();
        menu[1].onClick.Invoke(); yield return Frames(2); Inspect("settings");
        ui.pauseMenu.ButtonRoot.GetComponent<PixelMenu>()[3].onClick.Invoke(); yield return Frames(2);
        ui.pauseMenu.ButtonRoot.GetComponent<PixelMenu>()[2].onClick.Invoke(); yield return Frames(2); Inspect("controls");
        ui.pauseMenu.Resume(); yield return Frames(2);

        ui.ShowGameOver(LoseCause.Door); yield return Wait(() => !ui.nightScreens.InBlackHold, 5, "game over"); yield return Frames(2); Inspect("game over"); ui.DismissResult(); yield return Frames(2);
        ui.ShowNightSurvived(1, false); yield return Wait(() => ui.nightScreens.ButtonRoot.GetComponent<PixelMenu>() && ui.nightScreens.ButtonRoot.GetComponent<PixelMenu>()[0].IsInteractable(), 8, "6 AM"); yield return Frames(2); Inspect("6 AM"); ui.DismissResult(); yield return Frames(2);
    }
    IEnumerator ShowLine(string speaker, string text, string[] choices)
    {
        var sequence = ScriptableObject.CreateInstance<DialogueSequence>(); sequence.hideFlags = HideFlags.DontSave; sequence.sequenceId = "fixes-check"; sequence.blockMovement = true;
        sequence.lines = new[] { new DialogueLine { speaker = speaker, text = text, choices = choices?.Select(c => new DialogueChoice { text = c }).ToArray() } };
        Check(ui.TryShowDialogue(sequence), "dialogue opens (" + speaker + ")");
        yield return Wait(() => !ui.DialogueTyping, 10, "typing"); yield return Frames(2);
    }
    // Every visible non-laptop text: a glyph for every character, the allowed sizes, and it stays inside its box and the screen.
    void Inspect(string what)
    {
        var problems = new List<string>(); int count = 0;
        foreach (var t in FindObjectsByType<TMP_Text>())
        {
            if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.name.EndsWith("(shadow)") || !t.canvas || t.canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay || !t.canvas.rootCanvas.GetComponent<PixelCanvas>()) continue;
            float alpha = t.color.a; foreach (var g in t.GetComponentsInParent<CanvasGroup>()) alpha *= g.alpha; if (alpha < .01f) continue;
            count++;
            string raw = t.richText ? Regex.Replace(t.text, "<[^>]+>", "") : t.text;
            var missing = raw.Where(c => c >= ' ' && !font.HasCharacter(c)).Distinct().ToArray();
            if (missing.Length > 0) problems.Add("'" + t.name + "' missing " + new string(missing));
            if (!(t.fontSize == 8 || t.fontSize == 16 || t.fontSize == 24 || t.fontSize == 32)) problems.Add("'" + t.name + "' size " + t.fontSize);
            if (t.fontSize == 8 && t.text != DevModeSwitch.OnText && t.text != "DEV OFF" && t.name != "Crosshair") problems.Add("'" + t.name + "' body text at size 8");
            t.ForceMeshUpdate();
            var r = t.rectTransform.rect; var b = t.textBounds;
            bool wraps = t.textWrappingMode != TextWrappingModes.NoWrap;
            if (b.size.x > r.width + 1 && t.text.Length > 1) problems.Add("'" + t.name + "' wider than its box (" + b.size.x.ToString("F0") + " > " + r.width.ToString("F0") + ")");
            if (wraps && b.size.y > r.height + 1 && t.name != "DialogueText") problems.Add("'" + t.name + "' taller than its box (" + b.size.y.ToString("F0") + " > " + r.height.ToString("F0") + ")");
            var corners = new Vector3[4]; t.rectTransform.GetWorldCorners(corners);
            float scale = t.canvas.rootCanvas.scaleFactor;
            Vector3 min = t.rectTransform.TransformPoint(new Vector3(b.min.x, b.min.y)), max = t.rectTransform.TransformPoint(new Vector3(b.max.x, b.max.y));
            if (min.x < -1 || min.y < -1 || max.x > Screen.width + 1 || max.y > Screen.height + 1) problems.Add("'" + t.name + "' outside the screen");
        }
        Check(problems.Count == 0 && count > 0, what + ": " + count + " texts, every accent has a glyph, nothing overflows" + (problems.Count > 0 ? " -- " + string.Join(" | ", problems.Take(6)) : ""));
    }

    // ---- holding R until the gasp ----
    IEnumerator Breath()
    {
        var breath = FindAnyObjectByType<HoldBreathController>(); var fb = FindAnyObjectByType<BreathFeedback>();
        Check(fb && breath, "breath feedback is in the scene");
        GameSettings.SetHints(false); // feedback, not a hint: it must work with Hints off
        yield return Wait(() => breath.InputActive && breath.Capacity >= .999f, 10, "breath ready");
        Check(fb.Amount == 0 && fb.BarAlpha == 0 && !fb.PostProcessingOn, "nothing shows before R");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
        yield return Wait(() => breath.IsHolding, 3, "holding");
        yield return new WaitForSecondsRealtime(1.5f);
        Check(fb.Inhales == 1 && fb.Amount > 0 && fb.PostProcessingOn && fb.BarAlpha > .9f && fb.BarFill < .9f && fb.Cutoff < 22000, "holding: vignette closing in (" + fb.Amount.ToString("F2") + "), post-processing on, air bar draining (" + fb.BarFill.ToString("F2") + "), room muffled (" + fb.Cutoff.ToString("F0") + " Hz)");
        yield return Wait(() => breath.Capacity <= .3f, 10, "low air");
        yield return Frames(2);
        Check(fb.BarRed, "air bar turns red in the last 30%");
        yield return Shot("1080p_vi_breath_low");
        int gasps = fb.Gasps;
        yield return Wait(() => fb.Gasps > gasps, 10, "the gasp");
        yield return Frames(2);
        Check(fb.FlashAlpha > 0, "gasp: short screen flash");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Frames(3);
        yield return new WaitForSecondsRealtime(2.5f);
        Check(breath.IsRecovering && fb.BarAlpha > .9f && fb.Amount < .2f, "after release: air refills with the bar showing, the effect lets go");
        Check(p.State == BedroomPhase.NightGameplay, "the night keeps running");
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        System.IO.Directory.CreateDirectory(Folder);
        var texture = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(Folder + name + ".png", texture.EncodeToPNG()); Destroy(texture);
        report.checks.Add("SHOT: " + Folder + name + ".png");
    }

    // Game view fixed resolution (editor internals).
    void SetGameView(int w, int h)
    {
        var asm = typeof(UnityEditor.Editor).Assembly; var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var instance = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)sizesType.GetProperty("currentGroupType").GetValue(instance) }); var groupType = group.GetType();
        int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null), index = -1;
        for (int i = 0; i < total && index < 0; i++) { var s = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i }); var st = s.GetType(); if ((int)st.GetProperty("width").GetValue(s) == w && (int)st.GetProperty("height").GetValue(s) == h && st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") index = i; }
        if (index < 0) { var sizeType = asm.GetType("UnityEditor.GameViewSize"); var kind = asm.GetType("UnityEditor.GameViewSizeType"); groupType.GetMethod("AddCustomSize").Invoke(group, new[] { sizeType.GetConstructor(new[] { kind, typeof(int), typeof(int), typeof(string) }).Invoke(new object[] { Enum.Parse(kind, "FixedResolution"), w, h, w + "x" + h }) }); index = total; }
        if (originalSize < 0) originalSize = (int)SizeIndex.GetValue(GameView);
        SelectSize(index);
    }
    static Type GameViewType => typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
    static UnityEditor.EditorWindow GameView => UnityEditor.EditorWindow.GetWindow(GameViewType, false, null, false);
    static PropertyInfo SizeIndex => GameViewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    static void SelectSize(int index) { SizeIndex.SetValue(GameView, index); GameView.Repaint(); }
}
#endif
