#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

// Editor-only recording probe for the Night 3 corpse encounter (run like a check suite: PlayModeCheckRunner.RunAll("CorpseShotsProbe")).
// Records only, changes no gameplay data: Night 3 from the bed camera at a fixed 24 fps (Time.captureFramerate), Game view 1280x720
// box-scaled to 640x360, Hints off, Light 100 %. Frames + a per-frame CSV go to Temp/CorpseFrames/<clip>/; the GIFs and contact
// sheets are built from them outside Unity. Clips: player (Beckoning -> Reaching -> Surrender -> lose screen, no input),
// resist (Reaching, Q held while facing, Retreat), side (Beckoning + Reaching from a fixed camera at the foot of the bed).
public sealed class CorpseShotsProbe : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    const string Folder = "Temp/CorpseFrames/";
    const int CaptureW = 1280, CaptureH = 720, FrameW = 640, FrameH = 360, Fps = 24;
    const float SideFov = 45, OffAxisDegrees = 20, BeckonTurnSeconds = 1.2f, ReachTurnSeconds = .6f, ResistAfter = 1f;
    BedroomPhaseController phase; BedroomEncounterDirector director; NightIntroductionController intro; CorpseEncounterController corpse;
    Quaternion anchorRotation; bool skipWas, hintsWas; float lightWas = 1; int sizeWas = -1;
    InputSettings originalInput, testInput; Keyboard keyboard;
    Camera overrideCamera; Vector3 overridePos, savedPos; Quaternion overrideRot, savedRot; float overrideFov, savedFov; bool overriding;
    // Scripted look: default -> 20 deg off the head during Beckoning -> on the head from Reaching.
    bool aiming; float beckonAt = -1, reachAt = -1; Quaternion offAxis;
    string clip; int frameIndex; StringBuilder csv; Quaternion lastHead, lastArm; Vector3 lastBody; float lastDrop;
    float maxHeadJump, maxArmJump, maxBodyJump; string headJumpAt, armJumpAt, bodyJumpAt;

    IEnumerator Start()
    {
        phase = FindAnyObjectByType<BedroomPhaseController>(); director = phase.corpse.director; intro = phase.introductions; corpse = phase.corpse;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true; anchorRotation = phase.nightCameraAnchor.rotation;
        hintsWas = GameSettings.HintsOn; lightWas = GameSettings.LightIntensity; GameSettings.SetHints(false); GameSettings.SetLightIntensity(1); GameSettings.SetRetro(true);
        originalInput = InputSystem.settings; testInput = Instantiate(originalInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; keyboard = InputSystem.AddDevice<Keyboard>();
        director.disableFakeOuts = true; director.automaticScheduling = false;
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true); Directory.CreateDirectory(Folder);
        SetGameView(CaptureW, CaptureH);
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
        Time.captureFramerate = 0; aiming = false; StopOverride();
        if (intro) intro.debugAutoSkipAllIntroductions = skipWas;
        if (phase) phase.nightCameraAnchor.rotation = anchorRotation;
        if (keyboard != null) { Key(); InputSystem.RemoveDevice(keyboard); keyboard = null; GameSettings.SetHints(hintsWas); GameSettings.SetLightIntensity(lightWas); }
        if (originalInput) { InputSystem.settings = originalInput; originalInput = null; }
        if (testInput) Destroy(testInput);
        if (sizeWas >= 0) { SelectGameViewSize(sizeWas); sizeWas = -1; }
    }

    void Key(params Key[] keys) { if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
    void Check(bool ok, string label) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + label); if (!ok && string.IsNullOrEmpty(report.error)) report.error = "Failed: " + label; }
    void Note(string line) => report.checks.Add("NOTE: " + line);
    IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }

    void Update()
    {
        if (!aiming || !phase) return;
        var a = phase.nightCameraAnchor; var dir = corpse.head.position - a.position; var onHead = Quaternion.LookRotation(dir);
        if (corpse.State == CorpseEncounterState.Beckoning && beckonAt < 0)
        {
            beckonAt = Time.time; float sign = Mathf.Sign(Vector3.SignedAngle(dir, anchorRotation * Vector3.forward, Vector3.up));
            offAxis = Quaternion.LookRotation(Quaternion.AngleAxis(sign * OffAxisDegrees, Vector3.up) * dir);
        }
        if (corpse.State != CorpseEncounterState.Beckoning && corpse.State != CorpseEncounterState.Dormant && reachAt < 0) reachAt = Time.time;
        if (beckonAt < 0) a.rotation = anchorRotation;
        else if (reachAt < 0) a.rotation = Quaternion.Slerp(anchorRotation, offAxis, Mathf.SmoothStep(0, 1, (Time.time - beckonAt) / BeckonTurnSeconds));
        else a.rotation = Quaternion.Slerp(offAxis, onHead, Mathf.SmoothStep(0, 1, (Time.time - reachAt) / ReachTurnSeconds));
    }

    IEnumerator Night3()
    {
        aiming = false; Time.captureFramerate = 0; Key();
        director.door.SetEncountersEnabled(false); director.window.SetEncountersEnabled(false); director.underBed.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(3);
        yield return Wait(() => phase.State == BedroomPhase.NightGameplay && phase.CanUseNightDefenses && corpse.reveal.Finished, 30);
        director.automaticScheduling = false; director.window.panel.SetOpenAmount(0);
        yield return Seconds(director.quietInterval + .5f);
        Check(phase.State == BedroomPhase.NightGameplay && phase.tasks.CurrentDay == 3 && corpse.NightActive, "Night 3 running with the corpse active (phase " + phase.State + ", day " + phase.tasks.CurrentDay + ")");
    }
    IEnumerator Begin()
    {
        beckonAt = reachAt = -1; aiming = true; Time.captureFramerate = Fps; yield return null;
        bool started = false; float end = Time.realtimeSinceStartup + 5;
        while (!(started = corpse.ForceStartEncounter()) && Time.realtimeSinceStartup < end) yield return null;
        Check(started, "corpse encounter force-started (" + corpse.State + ")");
    }

    void StartClip(string name)
    {
        clip = name; frameIndex = 0; Directory.CreateDirectory(Folder + name);
        csv = new StringBuilder("frame,t,state,stateElapsed,pull,resist,cameraDrop,viewY,viewToHeadDeg,viewRoll,facing,headYaw,headPitch,headJumpDeg,armJumpDeg,bodyJumpM,phase,qHeld\n");
        lastHead = corpse.head.rotation; lastArm = corpse.reachingArm.rotation; lastBody = corpse.bodyRoot.position; lastDrop = corpse.CameraDrop;
        maxHeadJump = maxArmJump = maxBodyJump = 0; headJumpAt = armJumpAt = bodyJumpAt = "-";
    }
    // Captures the frame being shown, then logs the corpse/camera state for it.
    IEnumerator Frame()
    {
        yield return new WaitForEndOfFrame();
        var full = ScreenCapture.CaptureScreenshotAsTexture(); var rt = RenderTexture.GetTemporary(FrameW, FrameH, 0);
        full.filterMode = FilterMode.Bilinear; Graphics.Blit(full, rt); Destroy(full);
        var previous = RenderTexture.active; RenderTexture.active = rt;
        var frame = new Texture2D(FrameW, FrameH, TextureFormat.RGB24, false); frame.ReadPixels(new Rect(0, 0, FrameW, FrameH), 0, 0); frame.Apply();
        RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Folder + clip + "/" + frameIndex.ToString("0000") + ".png", frame.EncodeToPNG()); Destroy(frame);
        var view = phase.view.transform; var h = corpse.head;
        float headJump = Quaternion.Angle(lastHead, h.rotation), armJump = Quaternion.Angle(lastArm, corpse.reachingArm.rotation), bodyJump = Vector3.Distance(lastBody, corpse.bodyRoot.position);
        string at = frameIndex + " (" + corpse.State + " " + corpse.StateElapsed.ToString("F2") + " s)";
        if (headJump > maxHeadJump) { maxHeadJump = headJump; headJumpAt = at; }
        if (armJump > maxArmJump) { maxArmJump = armJump; armJumpAt = at; }
        if (bodyJump > maxBodyJump) { maxBodyJump = bodyJump; bodyJumpAt = at; }
        lastHead = h.rotation; lastArm = corpse.reachingArm.rotation; lastBody = corpse.bodyRoot.position;
        csv.AppendLine(string.Join(",", frameIndex, (frameIndex / (float)Fps).ToString("F3"), corpse.State, corpse.StateElapsed.ToString("F3"), corpse.PullProgress.ToString("F3"), corpse.ResistanceProgress.ToString("F3"),
            corpse.CameraDrop.ToString("F3"), view.position.y.ToString("F3"), Vector3.Angle(view.forward, h.position - view.position).ToString("F1"), Mathf.DeltaAngle(0, view.eulerAngles.z).ToString("F2"),
            corpse.FacingCorpse, h.eulerAngles.y.ToString("F1"), h.eulerAngles.x.ToString("F1"), headJump.ToString("F2"), armJump.ToString("F2"), bodyJump.ToString("F4"), phase.State, keyboard != null && keyboard.qKey.isPressed));
        frameIndex++;
    }
    void EndClip(string summary)
    {
        File.WriteAllText(Folder + clip + "/frames.csv", csv.ToString());
        report.checks.Add("CLIP: " + clip + " | " + frameIndex + " frames (" + (frameIndex / (float)Fps).ToString("F2") + " s) | " + summary
            + " | max per-frame head turn " + maxHeadJump.ToString("F1") + " deg at frame " + headJumpAt + ", arm " + maxArmJump.ToString("F1") + " deg at " + armJumpAt + ", body " + maxBodyJump.ToString("F3") + " m at " + bodyJumpAt);
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        var cfg = corpse.config;
        Note("CorpseNight3: beckoning " + cfg.beckoningSeconds + " s, reaching " + cfg.reachingSeconds + " s, resistance " + cfg.resistanceSeconds + " s, retreat " + cfg.retreatSeconds + " s, surrender " + cfg.surrenderSeconds + " s, initialDelay " + cfg.initialDelay + " s, cooldown " + cfg.cooldown.x + "-" + cfg.cooldown.y + " s, gaze " + cfg.gazeDegrees + " deg, max camera drop " + cfg.maximumCameraDrop + " m, recovery " + cfg.cameraRecoverySpeed + " m/s, warning roll " + cfg.warningRoll + " deg, warning yaw " + cfg.warningYaw + " deg, mattress " + cfg.mattressMotion + " m");
        Note("settings: hints " + GameSettings.HintsOn + ", retro " + GameSettings.RetroOn + ", light " + GameSettings.LightIntensity + ", screen " + Screen.width + "x" + Screen.height + ", devmode " + DevMode.Enabled);

        // 1 + 3: player camera, no input: Beckoning -> Reaching runs out -> Surrender -> black hold -> game over screen (+1 s).
        // The black hold waits in real time (NightScreens.lossBlackHoldSeconds), so its frame count here is not its length:
        // the GIF builder replaces it with lossBlackHoldSeconds of black.
        var screens = phase.ui.nightScreens;
        yield return Night3(); yield return Begin(); StartClip("player");
        int surrenderAt = -1, lostAt = -1, revealAt = -1;
        while (revealAt < 0 || frameIndex < revealAt + Fps)
        {
            yield return Frame();
            if (surrenderAt < 0 && corpse.State == CorpseEncounterState.Surrender) surrenderAt = frameIndex - 1;
            if (lostAt < 0 && phase.State == BedroomPhase.NightLost) lostAt = frameIndex - 1;
            if (lostAt >= 0 && revealAt < 0 && !screens.InBlackHold) revealAt = frameIndex - 1;
            if (frameIndex > Fps * 40) { Check(false, "player clip reached the game over screen"); break; }
        }
        EndClip("Surrender from frame " + surrenderAt + ", loss (black) from frame " + lostAt + ", game over screen from frame " + revealAt + ", black hold " + screens.lossBlackHoldSeconds + " s real time");
        File.WriteAllText(Folder + "player/marks.txt", surrenderAt + "," + lostAt + "," + revealAt + "," + screens.lossBlackHoldSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Check(surrenderAt > 0 && lostAt > surrenderAt && revealAt > lostAt, "player clip covers Beckoning, Reaching, Surrender and the game over screen");

        // 4: the same, from a fixed camera at the foot of the bed (stops when Surrender begins).
        yield return Night3();
        // Foot corner on the player's side of the bed, a 3/4 view along the body (head, arm and the far legs in frame), narrower lens.
        var head = corpse.head.position; var body = corpse.bodyRoot.position; var look = Vector3.Lerp(body, head, .62f) + Vector3.down * .03f;
        var footDir = new Vector3(body.x - head.x, 0, body.z - head.z).normalized; var toPlayer = Vector3.ProjectOnPlane(phase.nightCameraAnchor.position - head, Vector3.up); toPlayer -= Vector3.Project(toPlayer, footDir);
        var sidePos = new Vector3(head.x, 1.55f, head.z) + footDir * (Vector3.Distance(new Vector3(body.x, 0, body.z), new Vector3(head.x, 0, head.z)) + .75f) + toPlayer.normalized * 1.25f;
        Note("side camera at " + sidePos.ToString("F2") + " looking at " + look.ToString("F2") + ", fov " + SideFov + " (head " + head.ToString("F2") + ", body root " + body.ToString("F2") + ")");
        BeginOverride(phase.view, sidePos, Quaternion.LookRotation(look - sidePos), SideFov);
        yield return Begin(); StartClip("side");
        while (corpse.State != CorpseEncounterState.Surrender && frameIndex < Fps * 15) yield return Frame();
        EndClip("stopped at " + corpse.State); StopOverride(); corpse.ResetEncounter();

        // 2: Reaching, Q held while facing the head from 1 s in, until Retreat ends (+0.5 s after RestorePose).
        yield return Night3(); yield return Begin();
        yield return Wait(() => corpse.State == CorpseEncounterState.Reaching, 15); StartClip("resist");
        int pressAt = -1, resistAt = -1, retreatAt = -1, dormantAt = -1;
        while (dormantAt < 0 || frameIndex < dormantAt + Fps / 2)
        {
            if (pressAt < 0 && frameIndex >= ResistAfter * Fps) { Key(UnityEngine.InputSystem.Key.Q); pressAt = frameIndex; }
            yield return Frame();
            if (resistAt < 0 && corpse.State == CorpseEncounterState.Resisting) resistAt = frameIndex - 1;
            if (retreatAt < 0 && corpse.State == CorpseEncounterState.Retreat) retreatAt = frameIndex - 1;
            if (retreatAt >= 0 && dormantAt < 0 && corpse.State == CorpseEncounterState.Dormant) { dormantAt = frameIndex - 1; Key(); }
            if (frameIndex > Fps * 12) { Check(false, "resist clip reached Dormant within 12 s"); break; }
        }
        EndClip("Q pressed at frame " + pressAt + ", Resisting from " + resistAt + ", Retreat from " + retreatAt + ", Dormant (RestorePose) from " + dormantAt);
        File.WriteAllText(Folder + "resist/marks.txt", pressAt + "," + resistAt + "," + retreatAt + "," + dormantAt);
        Check(corpse.SuccessfulDefenses > 0 && dormantAt > retreatAt && retreatAt > resistAt, "resist clip: Q while facing makes the corpse retreat");
        Key(); aiming = false; Time.captureFramerate = 0; corpse.ResetEncounter(); phase.nightCameraAnchor.rotation = anchorRotation;
    }

    void BeginOverride(Camera cam, Vector3 pos, Quaternion rot, float fov)
    {
        overrideCamera = cam; overridePos = pos; overrideRot = rot; overrideFov = fov;
        if (!overriding) { RenderPipelineManager.beginCameraRendering += BeforeCamera; RenderPipelineManager.endCameraRendering += AfterCamera; overriding = true; }
    }
    void StopOverride() { if (!overriding) return; RenderPipelineManager.beginCameraRendering -= BeforeCamera; RenderPipelineManager.endCameraRendering -= AfterCamera; overriding = false; }
    void BeforeCamera(ScriptableRenderContext context, Camera cam) { if (cam != overrideCamera) return; savedPos = cam.transform.position; savedRot = cam.transform.rotation; savedFov = cam.fieldOfView; cam.transform.SetPositionAndRotation(overridePos, overrideRot); cam.fieldOfView = overrideFov; }
    void AfterCamera(ScriptableRenderContext context, Camera cam) { if (cam != overrideCamera) return; cam.transform.SetPositionAndRotation(savedPos, savedRot); cam.fieldOfView = savedFov; }

    // Game view fixed resolution through the editor's internal GameViewSizes (no public API), as PixelUiPlayModeChecks does.
    void SetGameView(int w, int h)
    {
        var asm = typeof(UnityEditor.Editor).Assembly; var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var instance = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)sizesType.GetProperty("currentGroupType").GetValue(instance) });
        var groupType = group.GetType(); int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null), index = -1;
        for (int i = 0; i < total && index < 0; i++)
        {
            var size = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i }); var st = size.GetType();
            if ((int)st.GetProperty("width").GetValue(size) == w && (int)st.GetProperty("height").GetValue(size) == h && st.GetProperty("sizeType").GetValue(size).ToString() == "FixedResolution") index = i;
        }
        if (index < 0)
        {
            var sizeType = asm.GetType("UnityEditor.GameViewSize"); var kind = asm.GetType("UnityEditor.GameViewSizeType");
            var size = sizeType.GetConstructor(new[] { kind, typeof(int), typeof(int), typeof(string) }).Invoke(new object[] { Enum.Parse(kind, "FixedResolution"), w, h, w + "x" + h });
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size }); index = total;
        }
        if (sizeWas < 0) sizeWas = CurrentGameViewSize();
        SelectGameViewSize(index);
    }
    static Type GameViewType => typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
    static UnityEditor.EditorWindow GameView => UnityEditor.EditorWindow.GetWindow(GameViewType, false, null, false);
    static PropertyInfo SizeIndex => GameViewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    static int CurrentGameViewSize() => (int)SizeIndex.GetValue(GameView);
    static void SelectGameViewSize(int index) { SizeIndex.SetValue(GameView, index); GameView.Repaint(); }
}
#endif
