#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

// Editor-only probe for the T12 feel pass (run like a check suite: PlayModeCheckRunner.RunAll("FeelShotsProbe")).
// Night 1 from the bed camera, retro as saved: frame strips of the door opening / slamming and the window being thrown
// open / slammed shut (2x centre crop, left to right, top to bottom; the notes list each frame's time and angle),
// an R-spam breath test, and Light intensity 50 / 100 / 200 % screenshots. Files go to Development/Feel/.
public sealed class FeelShotsProbe : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    const string Folder = "Development/Feel/";
    const int FrameW = 480, FrameH = 270, Columns = 5, Gap = 4;
    BedroomPhaseController phase; BedroomEncounterDirector director; NightIntroductionController intro; SchedulingTestOverride scheduling;
    Quaternion anchorRotation; bool skipWas; float lightWas = 1;
    InputSettings originalInput, testInput; Keyboard keyboard;
    Camera overrideCamera; Vector3 overridePos, savedPos; Quaternion overrideRot, savedRot; bool overriding;
    readonly List<Texture2D> frames = new List<Texture2D>(); readonly List<string> notes = new List<string>();

    IEnumerator Start()
    {
        phase = FindAnyObjectByType<BedroomPhaseController>(); director = phase.corpse.director; intro = phase.introductions;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true; anchorRotation = phase.nightCameraAnchor.rotation;
        lightWas = GameSettings.LightIntensity;
        originalInput = InputSystem.settings; testInput = Instantiate(originalInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; keyboard = InputSystem.AddDevice<Keyboard>();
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
        StopOverride();
        if (intro) intro.debugAutoSkipAllIntroductions = skipWas;
        if (phase) phase.nightCameraAnchor.rotation = anchorRotation;
        if (scheduling) Destroy(scheduling.gameObject); scheduling = null;
        if (keyboard != null) { Key(); InputSystem.RemoveDevice(keyboard); keyboard = null; }
        if (originalInput) { InputSystem.settings = originalInput; originalInput = null; }
        if (testInput) Destroy(testInput);
        GameSettings.SetLightIntensity(lightWas);
        foreach (var f in frames) if (f) Destroy(f); frames.Clear();
    }

    void Key(params Key[] keys) { if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
    void Check(bool ok, string label) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + label); if (!ok && string.IsNullOrEmpty(report.error)) report.error = "Failed: " + label; }
    void Note(string line) => report.checks.Add("NOTE: " + line);
    IEnumerator Night(params MonoBehaviour[] only)
    {
        director.door.SetEncountersEnabled(false); director.window.SetEncountersEnabled(false); director.underBed.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(1);
        yield return Wait(() => phase.State == BedroomPhase.NightGameplay, 10);
        director.window.panel.SetOpenAmount(0);
        foreach (var m in only) { if (m is DoorMonsterEncounter d) d.SetEncountersEnabled(true); if (m is WindowMonsterEncounter w) w.SetEncountersEnabled(true); }
    }
    void Aim(Vector3 target) { var a = phase.nightCameraAnchor; a.rotation = Quaternion.LookRotation(target - a.position); }
    IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }

    // Grabs the frame being shown (2x centre crop, scaled to FrameW x FrameH).
    IEnumerator Grab(string label)
    {
        yield return new WaitForEndOfFrame();
        var full = ScreenCapture.CaptureScreenshotAsTexture(); var rt = RenderTexture.GetTemporary(FrameW, FrameH, 0);
        Graphics.Blit(full, rt, new Vector2(.5f, .5f), new Vector2(.25f, .25f)); Destroy(full);
        var previous = RenderTexture.active; RenderTexture.active = rt;
        var frame = new Texture2D(FrameW, FrameH, TextureFormat.RGB24, false); frame.ReadPixels(new Rect(0, 0, FrameW, FrameH), 0, 0); frame.Apply();
        RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt);
        frames.Add(frame); notes.Add((frames.Count).ToString("00") + " " + label);
    }
    void WriteStrip(string name)
    {
        int rows = Mathf.CeilToInt(frames.Count / (float)Columns), w = Columns * FrameW + (Columns + 1) * Gap, h = rows * FrameH + (rows + 1) * Gap;
        var strip = new Texture2D(w, h, TextureFormat.RGB24, false); var fill = Enumerable.Repeat(new Color32(40, 40, 40, 255), w * h).ToArray(); strip.SetPixels32(fill);
        for (int i = 0; i < frames.Count; i++) { int c = i % Columns, r = i / Columns; strip.SetPixels(Gap + c * (FrameW + Gap), h - (r + 1) * (FrameH + Gap), FrameW, FrameH, frames[i].GetPixels()); }
        strip.Apply(); File.WriteAllBytes(Folder + name + ".png", strip.EncodeToPNG()); Destroy(strip);
        report.checks.Add("STRIP: " + name + ".png (" + frames.Count + " frames) | " + string.Join(" | ", notes));
        foreach (var f in frames) Destroy(f); frames.Clear(); notes.Clear();
    }
    // Grabs one frame as soon as the clock passes each sample time (clock in seconds since the motion's zero).
    IEnumerator Strip(Func<float> clock, float[] samples, Func<string> state)
    {
        foreach (var s in samples)
        {
            while (clock() < s) yield return null;
            string label = "t " + clock().ToString("F2") + " " + state();
            yield return Grab(label);
        }
    }

    void BeginOverride(Camera cam, Vector3 pos, Quaternion rot)
    {
        overrideCamera = cam; overridePos = pos; overrideRot = rot;
        if (!overriding) { RenderPipelineManager.beginCameraRendering += BeforeCamera; RenderPipelineManager.endCameraRendering += AfterCamera; overriding = true; }
    }
    void StopOverride() { if (!overriding) return; RenderPipelineManager.beginCameraRendering -= BeforeCamera; RenderPipelineManager.endCameraRendering -= AfterCamera; overriding = false; }
    void BeforeCamera(ScriptableRenderContext context, Camera cam) { if (cam != overrideCamera) return; savedPos = cam.transform.position; savedRot = cam.transform.rotation; cam.transform.SetPositionAndRotation(overridePos, overrideRot); }
    void AfterCamera(ScriptableRenderContext context, Camera cam) { if (cam != overrideCamera) return; cam.transform.SetPositionAndRotation(savedPos, savedRot); }

    IEnumerator Run()
    {
        yield return null; yield return null;
        var door = director.door; var win = director.window; var panel = win.panel;

        // Door: open (handle, crack, hold, bang, bounce), then hold R through listening so it retreats and slams.
        yield return Night(door); yield return Seconds(1);
        Aim(new Vector3(.05f, 1.15f, -2.6f));
        yield return Wait(() => door.State == DoorMonsterState.DoorOpening, 60);
        var cfg = door.Config; float total = cfg.handleDuration + cfg.openingDuration, crack = cfg.crackAt * total, bang = cfg.bangAt * total; float t0 = Time.time;
        Note("door timing: total " + total.ToString("F2") + " s, crack " + crack.ToString("F2") + " s, bang " + bang.ToString("F2") + " s, openingAngle " + cfg.openingAngle);
        Func<string> doorState = () => door.State + " angle " + DoorAngle(door).ToString("F1") + " bangs " + door.Bangs;
        var timeline = new List<string>(); float widest = 0; bool sampling = true;
        StartCoroutine(Sample(() => sampling, () => { float a = DoorAngle(door); widest = Mathf.Max(widest, a); timeline.Add((Time.time - t0).ToString("F2") + ":" + a.ToString("F0")); }));
        yield return Strip(() => Time.time - t0, new[] { 0, .06f, .12f, crack - .04f, crack + .02f, crack + .08f, crack + .3f, (crack + bang) * .5f, bang - .04f, bang + .03f, bang + .07f, bang + .12f, bang + .18f, bang + .24f, bang + .32f, bang + .42f, bang + .55f, total - .1f }, doorState);
        Key(UnityEngine.InputSystem.Key.R); // held from just before listening (pressing later than the reaction grace fails)
        yield return Strip(() => Time.time - t0, new[] { total + .3f, total + .6f }, doorState);
        sampling = false; WriteStrip("door_open_strip");
        Note("door open angle timeline (s:deg): " + string.Join(" ", timeline));
        Check(widest > Mathf.Abs(cfg.openingAngle) + 2, "door overshoots past full open (widest " + widest.ToString("F1") + ")");
        Check(door.Bangs >= 1, "door bang plays when it is thrown open");
        yield return Wait(() => door.State == DoorMonsterState.Retreat, cfg.listeningDuration + 5);
        Key(); Check(door.State == DoorMonsterState.Retreat, "holding R through listening makes the door monster retreat (state " + door.State + ", defenses " + door.SuccessfulDefenses + ")");
        float slamStart = cfg.slamAt * cfg.retreatDuration; t0 = Time.time; timeline.Clear(); sampling = true; int slamsBefore = door.Slams;
        StartCoroutine(Sample(() => sampling, () => timeline.Add((Time.time - t0 - slamStart).ToString("F2") + ":" + DoorAngle(door).ToString("F0"))));
        yield return Strip(() => Time.time - t0 - slamStart, new[] { -.25f, 0, .05f, .1f, .14f, .17f, .21f, .27f, .34f, .45f }, doorState);
        sampling = false; WriteStrip("door_close_strip");
        Note("door slam angle timeline (s from slam start:deg): " + string.Join(" ", timeline));
        Check(door.Slams == slamsBefore + 1, "door slam plays Door_Slam");

        // Window: latch rattle, thrown open, hands appear; then out of bed and slammed shut (rendered from the bed camera).
        yield return Night(win); yield return Seconds(1);
        var shut = panel.hinge.localRotation; var panelBounds = panel.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        Aim(panelBounds.center + Vector3.down * .1f);
        yield return Wait(() => win.State == WindowMonsterState.Opening, 60); t0 = Time.time;
        float throwAt = win.Config.openingDuration - panel.throwSeconds; timeline.Clear(); sampling = true; widest = 0; float emergeAt = -1;
        Func<float> winAngle = () => Quaternion.Angle(panel.hinge.localRotation, shut);
        StartCoroutine(Sample(() => sampling, () => { float a = winAngle(); widest = Mathf.Max(widest, a); if (emergeAt < 0 && win.State == WindowMonsterState.HeadEmerging) emergeAt = Time.time - t0; timeline.Add((Time.time - t0).ToString("F2") + ":" + a.ToString("F0")); }));
        Func<string> winState = () => win.State + " angle " + winAngle().ToString("F1");
        yield return Strip(() => Time.time - t0, new[] { .2f, .9f, throwAt - .04f, throwAt + .03f, throwAt + .06f, throwAt + .1f, throwAt + .15f, throwAt + .2f, throwAt + .27f, throwAt + .35f, throwAt + .45f, throwAt + .55f, throwAt + .7f, throwAt + .9f, throwAt + 1.1f }, winState);
        sampling = false; WriteStrip("window_open_strip");
        Note("window throw at " + throwAt.ToString("F2") + " s, HeadEmerging at " + emergeAt.ToString("F2") + " s; angle timeline (s:deg): " + string.Join(" ", timeline));
        Check(widest > Mathf.Abs(panel.openingAngle) + 2, "window overshoots past full open (widest " + widest.ToString("F1") + ")");
        win.SetEncountersEnabled(false); panel.SetOpenAmount(1); yield return null;
        var excursion = FindAnyObjectByType<WindowNightExcursion>();
        Check(excursion && excursion.TryLeaveBed(), "player leaves the bed to close the window");
        yield return Wait(() => phase.PlayerState == NightPlayerState.OutOfBed && !phase.IsTransitioning, 10); yield return Seconds(.3f);
        BeginOverride(phase.view, phase.nightCameraAnchor.position, phase.nightCameraAnchor.rotation);
        yield return Seconds(.2f); int clicksBefore = panel.LatchClicks;
        Check(panel.TryClose(), "window closes when the player slams it"); t0 = Time.time; timeline.Clear(); sampling = true;
        StartCoroutine(Sample(() => sampling, () => timeline.Add((Time.time - t0).ToString("F2") + ":" + winAngle().ToString("F0"))));
        yield return Strip(() => Time.time - t0, new[] { 0, .04f, .08f, .11f, .14f, .17f, .21f, .26f, .33f, .45f }, () => "closing " + panel.IsAnimating + " angle " + winAngle().ToString("F1") + " clicks " + panel.LatchClicks);
        sampling = false; WriteStrip("window_close_strip"); StopOverride();
        Note("window slam angle timeline (s:deg): " + string.Join(" ", timeline));
        Check(panel.LatchClicks == clicksBefore + 1, "latch clicks after the slam");
        if (excursion) excursion.TryReturnToBed(); yield return Wait(() => phase.PlayerState == NightPlayerState.InBed && !phase.IsTransitioning, 10);

        // Breath: spam R; one dedicated source, the repeat guard swallows most presses.
        yield return Night(); yield return Seconds(1);
        var breath = FindAnyObjectByType<BreathFeedback>(); int soundsBefore = breath.BreathSoundsPlayed, inhalesBefore = breath.Inhales, maxPlaying = 0;
        for (int i = 0; i < 10; i++)
        {
            Key(UnityEngine.InputSystem.Key.R); yield return Seconds(.05f); maxPlaying = Mathf.Max(maxPlaying, PlayingBreaths(breath));
            Key(); yield return Seconds(.05f); maxPlaying = Mathf.Max(maxPlaying, PlayingBreaths(breath));
        }
        yield return Seconds(.8f);
        int sounds = breath.BreathSoundsPlayed - soundsBefore;
        Note("R spam: 10 presses 0.1 s apart -> " + (breath.Inhales - inhalesBefore) + " inhales counted, " + sounds + " breath sounds, at most " + maxPlaying + " breath source(s) playing");
        Check(sounds >= 1 && sounds < 10, "spamming R plays fewer breath sounds than presses");
        Check(maxPlaying <= 1, "breath sounds never overlap");

        // Light intensity on Night 1 (default bed view).
        phase.nightCameraAnchor.rotation = anchorRotation;
        foreach (var level in new[] { .5f, 1f, 2f })
        {
            GameSettings.SetLightIntensity(level); yield return Seconds(.4f); yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Folder + "light_" + Mathf.RoundToInt(level * 100) + ".png", image.EncodeToPNG());
            Note("light_" + Mathf.RoundToInt(level * 100) + ".png: mean luminance " + MeanLuminance(image).ToString("F3") + ", applied " + SceneLightIntensity.LastApplied.ToString("F2")); Destroy(image);
        }
        GameSettings.SetLightIntensity(lightWas);
    }

    static float DoorAngle(DoorMonsterEncounter door) => Quaternion.Angle(door.hinge.localRotation, Quaternion.identity);
    static int PlayingBreaths(BreathFeedback b) => FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(s => s.isPlaying && s.clip && (s.clip == b.inhale || s.clip == b.exhale));
    static float MeanLuminance(Texture2D t) { var p = t.GetPixels32(); double sum = 0; for (int i = 0; i < p.Length; i += 7) sum += (.2126 * p[i].r + .7152 * p[i].g + .0722 * p[i].b) / 255.0; return (float)(sum / Math.Ceiling(p.Length / 7.0)); }
    IEnumerator Sample(Func<bool> running, Action sample) { while (running()) { sample(); yield return null; } }
}
#endif
