#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Explicitly spawned for Editor validation only; never saved to the scene or included in a build.
public sealed class StoryLightingPlayModeChecks : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    BedroomPhaseController phase;
    TimeOfDayLightingController lighting;
    Keyboard keyboard;
    InputSettings originalInputSettings, testInputSettings;
    float originalBlend, originalNight;
 // Mechanic suite: night introductions are skipped for the run and the previous setting is restored afterwards.
 NightIntroductionController skipIntro;bool skipIntroWas;
 void SkipIntroductions(){skipIntro=FindAnyObjectByType<NightIntroductionController>();if(skipIntro){skipIntroWas=skipIntro.debugAutoSkipAllIntroductions;skipIntro.debugAutoSkipAllIntroductions=true;}}
 void RestoreIntroductions(){if(skipIntro)skipIntro.debugAutoSkipAllIntroductions=skipIntroWas;skipIntro=null;}
    IEnumerator Start()
    {var opening=FindAnyObjectByType<MorningOpeningController>();if(opening)opening.DebugSkipOpening();SkipIntroductions();
        phase = FindAnyObjectByType<BedroomPhaseController>(); lighting = phase.timeOfDayLighting;
        originalBlend = lighting.transitionSeconds; originalNight = phase.night.nightDurationSeconds;
        originalInputSettings = InputSystem.settings;
        testInputSettings = Instantiate(originalInputSettings);
        testInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInputSettings;
        lighting.transitionSeconds = .12f; phase.night.nightDurationSeconds = 1.5f;
        keyboard = InputSystem.AddDevice<Keyboard>("StoryLightingVerification");
        var runner = Run();
        while (true)
        {
            bool more = false; object current = null;
            try { more = runner.MoveNext(); if (more) current = runner.Current; }
            catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) break;
            yield return current;
        }
        InputSystem.RemoveDevice(keyboard); lighting.transitionSeconds = originalBlend; phase.night.nightDurationSeconds = originalNight;
        RestoreInputSettings();
        RestoreIntroductions(); report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
        File.WriteAllText("Temp/BedroomPrototype/StoryLightingChecks.json", JsonUtility.ToJson(report, true));
        Debug.Log("Story lighting verification: " + (report.passed ? "PASS" : "FAIL - " + report.error));
    }
    void RestoreInputSettings() { if (originalInputSettings != null && InputSystem.settings == testInputSettings) InputSystem.settings = originalInputSettings; if (testInputSettings != null) Destroy(testInputSettings); }
    void OnDestroy() { RestoreIntroductions(); RestoreInputSettings(); }
    void Check(bool condition, string name) { report.checks.Add((condition ? "PASS: " : "FAIL: ") + name); if (!condition) throw new Exception(name); }
    IEnumerator Wait(Func<bool> condition, float seconds = 5) { float end = Time.realtimeSinceStartup + seconds; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator PressE()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); yield return null; yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
    }
    void AimSwitch()
    {
        phase.capsule.enabled = false; phase.movement.transform.position = new Vector3(.9f, .03f, -1.4f); phase.capsule.enabled = true;
        phase.ReleaseCursor(); phase.view.transform.LookAt(phase.ceilingSwitch.transform.position); Physics.SyncTransforms(); phase.interactor.RefreshTarget();
    }
    void Reply()
    {
        phase.ui.ActiveButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.gameObject.activeSelf && b != phase.ui.buttonTemplate).onClick.Invoke();
    }
    // Waits until the Truth's reply buttons are on screen, then picks the first one.
    IEnumerator ReplyToTruth()
    {
        yield return Wait(() => phase.ui.DialogueActive && phase.ui.ActiveButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b => b.gameObject.activeSelf && b != phase.ui.buttonTemplate));
        Reply(); yield return null;
    }
    IEnumerator Picture(string name)
    {
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes("Temp/BedroomPrototype/" + name + ".png", image.EncodeToPNG()); Destroy(image);
    }
    IEnumerator Run()
    {
        yield return null;
        var bed = GameObject.Find("Bed").GetComponent<BedroomInteractable>();
        Check(lighting.CurrentStage == StoryTimeOfDay.Morning && !phase.ceilingSwitch.IsOn, "day starts with daylight and ceiling off");
        var threatLights = phase.GetComponent<NightThreatLights>(); var moon = threatLights.moonlight.light;
        Check(moon && !moon.enabled && threatLights.MoonAmount == 0, "window moonlight is off in the morning");
        Check(!GameObject.Find("Under bed: low light at the bed edge") && moon.type == LightType.Spot && moon.shadows == LightShadows.Soft, "one soft-shadowed moonlight spot replaces the under-bed light");
        Check(lighting.windowDaylight.lightmapBakeType == LightmapBakeType.Realtime && phase.ceilingSwitch.ceilingLight.lightmapBakeType == LightmapBakeType.Realtime, "dynamic sources are realtime");
        Check(bed.GetPrompt(phase.interactor) == "I'm not sleepy yet." && !phase.GoToBed(), "incomplete narrative gives natural thought and blocks bed");
        AimSwitch(); Check(phase.interactor.CurrentPrompt == "[E] Turn on light", "physical switch is raycastable within interaction range");
        yield return PressE(); Check(phase.ceilingSwitch.IsOn && phase.ceilingSwitch.ceilingLight.enabled, "E turns ceiling light on");
        yield return PressE(); Check(!phase.ceilingSwitch.IsOn && !phase.ceilingSwitch.ceilingLight.enabled, "E turns ceiling light back off");
        Check(lighting.CurrentStage == StoryTimeOfDay.Morning && lighting.MilestoneCount == 0, "manual lamp toggles do not advance time");
        phase.SitAtDesk(); yield return Wait(() => phase.State == BedroomPhase.MorningDesk && !phase.IsTransitioning);
        for (int i = 0; i < 3; i++) { phase.ui.OpenLaptop(); yield return null; phase.ui.CloseModal(); yield return null; }
        Check(lighting.MilestoneCount == 0 && lighting.CurrentStage == StoryTimeOfDay.Morning, "opening and closing laptop earns no time progress");
        yield return Picture("StoryMorning");
        phase.ui.OpenLaptop(); while (phase.tasks.PendingStep("mom") != null) phase.tasks.ChooseChatReply("mom", 0); yield return null;
        Check(lighting.CurrentStage == StoryTimeOfDay.Afternoon && lighting.MilestoneCount == 1, "finishing the first chat advances toward afternoon");
        int choices = phase.tasks.Choices.Count;
        Check(!phase.tasks.ChooseChatReply("mom", 0) && !phase.tasks.LeaveChatOnRead("mom"), "finished chat rejects further replies");
        lighting.ReevaluateMilestones(); lighting.ReevaluateMilestones();
        Check(lighting.MilestoneCount == 1 && phase.tasks.Choices.Count == choices, "duplicate progress notifications count each milestone once");
        phase.ui.CloseModal(); yield return Wait(() => !lighting.IsBlending); yield return Picture("StoryAfternoon");
        // The Truth only talks once every chat is finished (final dialogue flow): finish the chats, then reply.
        phase.ui.OpenLaptop(); phase.tasks.DebugFinishMorningTasks(); yield return null; phase.ui.CloseModal(); yield return null;
        Check(phase.tasks.IsComplete(phase.tasks.Definition.laptopObjectiveId) && lighting.CurrentStage == StoryTimeOfDay.Afternoon && !phase.tasks.BedUnlocked, "all chats finished keeps afternoon while the conversation is still required");
        int talks = phase.tasks.Definition.conversation.Length;
        Check(talks == 7, "Morning 1 has seven Truth talks");
        phase.ui.OpenTruth(); yield return ReplyToTruth();
        Check(lighting.CurrentStage == StoryTimeOfDay.Evening && !phase.tasks.BedUnlocked, "conversation replies reach evening before all objectives complete");
        Check(phase.ceilingSwitch.IsOn, "ceiling becomes the evening interior light");
        yield return ReplyToTruth();
        Check(!phase.tasks.BedUnlocked && lighting.CurrentStage == StoryTimeOfDay.Evening, "remaining Truth talks still required before late evening");
        yield return Wait(() => !lighting.IsBlending); yield return Picture("StoryEvening");
        phase.ceilingSwitch.SetLight(false);
        for (int i = 2; i < talks; i++) yield return ReplyToTruth();
        yield return Wait(() => !phase.ui.DialogueActive);
        Check(phase.tasks.BedUnlocked && lighting.CurrentStage == StoryTimeOfDay.LateEvening, "all required objectives reach late evening regardless of event order");
        Check(phase.ceilingSwitch.IsOn, "late evening forces lamp on even if switched off earlier");
        int day1Choices = phase.tasks.Choices.Count;
        yield return Wait(() => !lighting.IsBlending);
        Check(lighting.windowDaylight.intensity < .2f && RenderSettings.ambientLight.maxColorComponent > 0, "late exterior is dark while ambient stays readable");
        phase.StandUp(); yield return Wait(() => phase.State == BedroomPhase.MorningExploration && !phase.IsTransitioning);
        Check(bed.GetPrompt(phase.interactor) == "I should turn off the light first." && !phase.GoToBed(), "finished story plus lamp on gives reminder and blocks direct night entry");
        AimSwitch(); Check(phase.interactor.CurrentPrompt == "[E] Turn off light", "late evening switch offers turn-off prompt");
        yield return PressE();
        Check(!phase.ceilingSwitch.IsOn && !phase.ceilingSwitch.ceilingLight.enabled, "physical E switches main ceiling source off");
        lighting.ReevaluateMilestones(); lighting.ReevaluateMilestones();
        Check(!phase.ceilingSwitch.IsOn, "repeated story notifications never turn manually extinguished lamp back on");
        Check(phase.State == BedroomPhase.MorningExploration && !phase.night.Running, "turning off lamp never starts night automatically");
        Check(bed.GetPrompt(phase.interactor) == "[E] Go to bed" && phase.CanStartNight, "bed prompt immediately reflects both completed conditions");
        Check(lighting.windowDaylight.enabled && RenderSettings.ambientLight.maxColorComponent > 0 && GameObject.Find("Laptop subtle glow").GetComponent<Light>().enabled, "ceiling off preserves moonlight ambient and laptop source");
        yield return PressE(); Check(phase.ceilingSwitch.IsOn && !phase.CanStartNight, "turning lamp back on immediately re-locks bed");
        yield return PressE();
        phase.capsule.enabled = false; phase.movement.transform.position = new Vector3(.45f, .03f, .25f); phase.capsule.enabled = true;
        phase.ReleaseCursor(); phase.view.transform.LookAt(new Vector3(-.4f, .64f, -.35f)); Physics.SyncTransforms(); phase.interactor.RefreshTarget();
        Check(phase.interactor.CurrentPrompt == "[E] Go to bed", "actual bed raycast offers sleep after switching off");
        yield return PressE(); yield return Wait(() => phase.State == BedroomPhase.NightGameplay && !phase.IsTransitioning);
        Check(phase.State == BedroomPhase.NightGameplay && phase.night.Running && lighting.IsNight, "explicit E at bed starts existing night and clock");
        Check(!phase.movement.enabled && !phase.capsule.enabled && !phase.ceilingSwitch.IsOn, "night remains stationary with lamp off");
        Check(Vector3.Distance(phase.view.transform.position, phase.nightCameraAnchor.position) < .01f, "night uses existing head anchor and camera");
        yield return Wait(() => threatLights.MoonAmount >= 1, 4);
        Check(moon.enabled && Mathf.Approximately(moon.intensity, threatLights.moonlight.intensity), "moonlight is fully on at night, with or without a monster");
        yield return Picture("StoryNight");
        yield return Wait(() => phase.State == BedroomPhase.NightWon); Check(moon.enabled && threatLights.MoonAmount >= 1, "moonlight stays on after the night is won"); phase.NextMorning(); yield return Wait(() => phase.State == BedroomPhase.MorningOpening || phase.State == BedroomPhase.MorningExploration); if (phase.opening.IsRunning) phase.opening.DebugSkipOpening();
        yield return Wait(() => phase.State == BedroomPhase.MorningExploration && !phase.IsTransitioning);
        Check(phase.tasks.CurrentDay == 2 && lighting.CurrentStage == StoryTimeOfDay.Morning && lighting.MilestoneCount == 0 && !phase.ceilingSwitch.IsOn, "next day resets narrative lighting and initial lamp state");
        yield return Wait(() => threatLights.MoonAmount <= 0, 4); Check(!moon.enabled, "moonlight fades out for the next morning");
        Check(phase.tasks.Choices.Count == day1Choices && !phase.tasks.BedUnlocked, "previous choices survive but new-day objectives reset");
        phase.SitAtDesk(); yield return Wait(() => phase.State == BedroomPhase.MorningDesk && !phase.IsTransitioning);
        lighting.enabled = false; lighting.enabled = true; lighting.enabled = false; lighting.enabled = true;
        // Before the Day 2 drawing is whole The Truth does not answer, so trying earns nothing.
        phase.ui.OpenTruth(); yield return null;
        Check(phase.tasks.Current.conversationStep == 0 && lighting.MilestoneCount == 0 && lighting.CurrentStage == StoryTimeOfDay.Morning, "conversation-first attempt earns no progress before the drawing");
        phase.ui.CancelDialogue(); yield return null;
        phase.ui.OpenLaptop(); phase.tasks.DebugFinishMorningTasks(); yield return null; phase.ui.CloseModal(); yield return null;
        Check(lighting.CurrentStage == StoryTimeOfDay.Afternoon && lighting.MilestoneCount == 1, "re-subscribed controller counts the drawing milestone once");
        Check(phase.tasks.Definition.conversation.Length == 8, "Morning 2 has eight Truth talks (three about the drawing, then talk2-6)");
        phase.ui.OpenTruth(); for (int i = 0; i < phase.tasks.Definition.conversation.Length; i++) yield return ReplyToTruth();
        yield return Wait(() => !phase.ui.DialogueActive);
        Check(lighting.CurrentStage == StoryTimeOfDay.LateEvening && lighting.MilestoneCount == 4 && phase.ceilingSwitch.IsOn, "drawing-then-conversation order reaches the same late-evening gate");
    }
}
#endif

