#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Explicitly added only to a temporary Play-mode object by the Editor validation command.
// This component is never saved to the bedroom scene and is excluded from builds.
public class BedroomFlowPlayModeChecks : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    public bool controlsOnly;
    BedroomPhaseController phase;
    Keyboard keyboard;
    Mouse mouse;
    InputSettings originalInputSettings, testInputSettings;
    float duration;
    protected IEnumerator Start()
    {var opening=FindAnyObjectByType<MorningOpeningController>();if(opening)opening.DebugSkipOpening();
        phase = FindAnyObjectByType<BedroomPhaseController>(); duration = phase.night.nightDurationSeconds;
        originalInputSettings = InputSystem.settings;
        testInputSettings = Instantiate(originalInputSettings);
        testInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInputSettings;
        keyboard = InputSystem.AddDevice<Keyboard>("BedroomFlowVerification");
        var runner = controlsOnly ? Controls() : Run();
        while (true)
        {
            bool more = false; object current = null;
            try { more = runner.MoveNext(); if (more) current = runner.Current; }
            catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) break;
            yield return current;
        }
        InputSystem.RemoveDevice(keyboard); phase.night.nightDurationSeconds = duration;
        if (mouse != null) InputSystem.RemoveDevice(mouse);
        RestoreInputSettings();
        report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
        Directory.CreateDirectory("Temp/BedroomPrototype");
        File.WriteAllText("Temp/BedroomPrototype/" + (controlsOnly ? "DeskControlChecks" : "MorningNightPlayModeChecks") + ".json", JsonUtility.ToJson(report, true));
        Debug.Log("Bedroom flow verification: " + (report.passed ? "PASS" : "FAIL - " + report.error));
    }
    void RestoreInputSettings() { if (originalInputSettings != null && InputSystem.settings == testInputSettings) InputSystem.settings = originalInputSettings; if (testInputSettings != null) Destroy(testInputSettings); }
    void OnDestroy() { RestoreInputSettings(); }
    void Check(bool condition, string label)
    {
        report.checks.Add((condition ? "PASS: " : "FAIL: ") + label);
        if (!condition) throw new Exception(label);
    }
    void Key(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
    IEnumerator Wait(Func<bool> condition, float seconds = 5)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
    }
    // Plays the night introduction like a player: Enter completes a typed line, Enter again advances it.
    IEnumerator FinishIntroductionDialogue(float seconds = 90)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (phase.State == BedroomPhase.NightIntroduction && phase.ui.DialogueActive && Time.realtimeSinceStartup < end)
        {
            if (phase.ui.DialogueBusy) { yield return null; continue; }
            yield return new WaitForSecondsRealtime(.12f);
            Key(UnityEngine.InputSystem.Key.Enter); yield return null; yield return null; Key(); yield return null;
        }
    }
    void ReplyButton()
    {
        var button = phase.ui.ActiveButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.gameObject.activeSelf && b != phase.ui.buttonTemplate);
        button.onClick.Invoke();
    }
    void Use(string name) { GameObject.Find(name).GetComponent<BedroomInteractable>().Interact(phase.interactor); }
    void RayUse(string name, Vector3 target) { phase.view.transform.LookAt(target); phase.interactor.RefreshTarget(); Check(phase.interactor.CurrentTarget == (IInteractable)GameObject.Find(name).GetComponent<BedroomInteractable>(), "actual raycast reaches " + name); phase.interactor.CurrentTarget.Interact(phase.interactor); }
    IEnumerator Controls()
    {
        yield return null;
        phase.SitAtDesk(); yield return Wait(() => phase.State == BedroomPhase.MorningDesk && !phase.IsTransitioning);
        Check(phase.State == BedroomPhase.MorningDesk, "seated control check starts at morning anchor");
        mouse = InputSystem.AddDevice<Mouse>("BedroomControlVerification");
        phase.CaptureCursor(); InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(200, 100));
        yield return null; yield return null;
        Check(Quaternion.Angle(phase.view.transform.rotation, phase.morningCameraAnchor.rotation) > 1, "new Input System seated mouse-look rotates camera");
        InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(100000, 100000)); yield return null; yield return null;
        var relative = Quaternion.Inverse(phase.morningCameraAnchor.rotation) * phase.view.transform.rotation;
        Check(Mathf.Abs(Mathf.DeltaAngle(0, relative.eulerAngles.y)) <= phase.deskYawLimit + .1f && Mathf.Abs(Mathf.DeltaAngle(0, relative.eulerAngles.x)) <= phase.deskPitchLimit + .1f, "seated look clamps pitch and yaw");
        var seatedPosition = phase.movement.transform.position;
        Key(UnityEngine.InputSystem.Key.W); yield return new WaitForSeconds(.15f); Key(); yield return null;
        Check(Vector3.Distance(seatedPosition, phase.movement.transform.position) < .001f, "W does not move seated player");
        phase.ui.OpenLaptop(); phase.ui.laptop.SelectContact("mom"); yield return new WaitForSeconds(phase.laptopFrameSeconds + .1f); yield return new WaitForEndOfFrame();
        var screenshot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes("Temp/BedroomPrototype/LaptopUI.png", screenshot.EncodeToPNG()); Destroy(screenshot);
        Check(phase.ui.ModalOpen && Cursor.lockState == CursorLockMode.None, "laptop releases cursor for reply buttons");
        var first = phase.ui.ActiveButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.gameObject.activeSelf && b != phase.ui.buttonTemplate);
        var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        pointer.position = phase.ui.laptop.DisplayPointOf(first.GetComponent<RectTransform>());
        var results = new List<UnityEngine.EventSystems.RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, results);
        Check(results.Any(r => r.gameObject == first.gameObject || r.gameObject.transform.IsChildOf(first.transform)), "UI graphic raycaster reaches visible reply button");
        Key(UnityEngine.InputSystem.Key.Escape); yield return null; yield return null; Key(); yield return null;
        Check(!phase.ui.ModalOpen && phase.State == BedroomPhase.MorningDesk, "Escape closes laptop without leaving desk");
        Check(Cursor.lockState == CursorLockMode.Locked, "closing laptop recaptures cursor");
        Key(UnityEngine.InputSystem.Key.Escape); yield return null; yield return null; Key();
        yield return Wait(() => phase.State == BedroomPhase.MorningExploration && !phase.IsTransitioning);
        Check(phase.State == BedroomPhase.MorningExploration && phase.movement.enabled && phase.capsule.enabled, "Escape outside dialogue safely stands up");
        var zones = ZoneChecks(); while (zones.MoveNext()) yield return zones.Current; // inline, so a failed check reaches the runner's catch
    }
    // T19: the seat only reacts to the chair seat and the desk's front edge within 0.9 m; pick-ups win; the laptop is Day 1 only.
    void Stand(Vector3 at) { phase.capsule.enabled = false; phase.movement.transform.position = at; phase.capsule.enabled = true; Physics.SyncTransforms(); }
    IInteractable Aim(Vector3 target) { phase.view.transform.LookAt(target); Physics.SyncTransforms(); phase.interactor.RefreshTarget(); return phase.interactor.CurrentTarget; }
    string Why() { var i = phase.interactor; return " (target " + i.ResolvedTargetName + ", collider " + (i.CurrentCollider ? i.CurrentCollider.name : "none") + " at " + i.TargetDistance.ToString("F2") + " m, reason '" + i.BlockedReason + "', eye " + phase.view.transform.position.ToString("F2") + ")"; }
    IEnumerator ClearDialogue(float seconds = 30)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (phase.ui.DialogueActive && Time.realtimeSinceStartup < end)
        {
            if (phase.ui.DialogueBusy) { yield return null; continue; }
            yield return new WaitForSecondsRealtime(.12f);
            Key(UnityEngine.InputSystem.Key.Enter); yield return null; yield return null; Key(); yield return null;
        }
        yield return null; yield return null;
    }
    IEnumerator ZoneChecks()
    {
        var seats = FindObjectsByType<BedroomInteractable>(FindObjectsInactive.Exclude).Where(b => b.action == BedroomInteractable.Action.SitAtDesk).ToArray();
        var chair = seats.First(b => b.name == "Chair"); var desk = seats.First(b => b.name == "Study desk");
        var seat = GameObject.Find("Seat").GetComponent<Collider>().bounds; var back = GameObject.Find("Chair back").GetComponent<Collider>().bounds;
        var top = GameObject.Find("Desktop").GetComponent<Collider>().bounds; var edge = desk.onlyColliders.Length > 0 && desk.onlyColliders[0] ? desk.onlyColliders[0].bounds : top;
        Check(chair.maxDistance > 0 && chair.maxDistance <= 1 && desk.onlyColliders.Length == 1 && edge.size.z < .15f, "desk seat zone is the chair seat and a thin front-edge trigger, reach " + chair.maxDistance + " m");
        phase.ReleaseCursor();
        Stand(new Vector3(.55f, .03f, 1.45f)); // beside the chair, 0.65 m from the seat
        Check(ReferenceEquals(Aim(seat.center), chair), "close to the chair, aiming at the seat offers Sit at desk" + Why());
        Stand(new Vector3(.80f, .03f, .95f)); // behind the chair
        Check(!ReferenceEquals(Aim(back.center), chair), "the chair back does not sit down" + Why());
        Check(Aim(new Vector3(1.75f, top.max.y, 2.45f)) == null, "the desktop surface does not sit down");
        Stand(new Vector3(.75f, .03f, 1.50f));
        Check(ReferenceEquals(Aim(edge.center), desk), "close to the desk, aiming at its front edge offers Sit at desk" + Why());
        Stand(new Vector3(-.10f, .03f, .30f));
        Check(Aim(seat.center) == null, "from about 1.7 m away the seat does not offer sitting");
        // Day 2: every scrap near the desk is picked up, never a sit-down.
        phase.DebugBeginMorning(2); yield return null; yield return null; var puzzle = phase.tornDrawing; puzzle.PickUp(0); yield return null;
        var scraps = FindObjectsByType<TornPaperScrap>(FindObjectsInactive.Exclude).Where(sc => { var c = sc.GetComponent<Collider>(); var d = c.bounds.center - top.center; d.y = 0; return c.enabled && d.magnitude < 1.2f; }).ToArray();
        Check(scraps.Length >= 2, "Day 2 has scraps near the desk (" + scraps.Length + ")");
        foreach (var scrap in scraps)
        {
            yield return ClearDialogue(); // a pick-up can start a thought line
            Stand(new Vector3(.75f, .03f, 1.45f)); var target = Aim(scrap.GetComponent<Collider>().bounds.center);
            Check(ReferenceEquals(target, scrap), "aiming at " + scrap.name + " near the desk targets the scrap (target " + (target as Component ? ((Component)target).name : "none") + ") at " + scrap.GetComponent<Collider>().bounds.center.ToString("F2") + Why());
            if (target != null) target.Interact(phase.interactor); yield return null;
            Check(phase.State == BedroomPhase.MorningExploration && !scrap.GetComponent<Collider>().enabled, scrap.name + " is picked up and the player stays standing");
        }
        // Days 2 and 3: sitting still works (The Truth, the drawing), the laptop does nothing.
        for (int day = 2; day <= 3; day++)
        {
            if (day == 3) { phase.DebugBeginMorning(3); yield return null; yield return null; }
            yield return ClearDialogue();
            chair.Interact(phase.interactor); yield return Wait(() => phase.State == BedroomPhase.MorningDesk && !phase.IsTransitioning);
            Check(phase.State == BedroomPhase.MorningDesk, "day " + day + ": sitting at the desk still works");
            var laptop = GameObject.Find("Laptop").GetComponent<BedroomInteractable>(); var aimed = Aim(GameObject.Find("Laptop lit screen").transform.position);
            Check(!ReferenceEquals(aimed, laptop) && laptop.GetPrompt(phase.interactor) == "" && !laptop.CanInteract(phase.interactor), "day " + day + ": the laptop has no prompt and E does nothing");
            phase.ui.OpenLaptop(); yield return null;
            Check(!phase.ui.LaptopOpen, "day " + day + ": the laptop cannot be opened");
            phase.StandUp(); yield return Wait(() => phase.State == BedroomPhase.MorningExploration && !phase.IsTransitioning);
        }
    }
    IEnumerator Run()
    {
        yield return null;
        Check(phase.State == BedroomPhase.MorningExploration, "starts in morning exploration");
        Check(!phase.GoToBed(), "bed rejects incomplete objectives");
        Check(phase.movement.enabled && phase.capsule.enabled, "original controller and collision enabled in morning");
        var original = phase.movement.transform.position;
        phase.CaptureCursor(); Key(UnityEngine.InputSystem.Key.W); yield return new WaitForSeconds(.25f); Key(); yield return null;
        Check(Vector3.Distance(original, phase.movement.transform.position) > .1f, "new Input System W moves existing player");
        // Place the capsule in a clear aisle and look at the actual chair collider to exercise E + raycast.
        phase.capsule.enabled = false; phase.movement.transform.position = new Vector3(.55f, .03f, 1.45f); phase.capsule.enabled = true; // beside the chair, within the seat's 0.9 m reach (T19)
        phase.ReleaseCursor(); var seat = GameObject.Find("Seat").GetComponent<Collider>().bounds.center;
        phase.view.transform.LookAt(seat); Physics.SyncTransforms(); phase.interactor.RefreshTarget();
        Check(phase.interactor.CurrentPrompt == "[E] Sit at desk", "chair raycast gives sit prompt within 0.9 m");
        Key(UnityEngine.InputSystem.Key.E); yield return null; yield return null; Key();
        yield return Wait(() => phase.State == BedroomPhase.MorningDesk && !phase.IsTransitioning);
        Check(phase.State == BedroomPhase.MorningDesk, "E at actual raycast target sits at desk");
        Check(!phase.movement.enabled && !phase.capsule.enabled, "sitting suspends WASD and capsule motion");
        Check(Vector3.Distance(phase.view.transform.position, phase.morningCameraAnchor.position) < .01f, "same camera reaches morning anchor");
        Check(!phase.tasks.BedUnlocked && phase.tasks.Current.completedObjectives.Count == 0, "sitting does not complete objectives");
        RayUse("Laptop", GameObject.Find("Laptop lit screen").transform.position); yield return null;
        Check(phase.ui.LaptopOpen, "laptop chat opens"); phase.ui.laptop.SelectContact("mom");
        ReplyButton(); yield return null;
        Check(phase.tasks.Choices.Count(c => c.source == "laptop") == 1 && !phase.tasks.IsComplete("laptop"), "one actual reply preserves partial laptop progress");
        phase.ui.CloseModal(); var returnPosition = new Vector3(.55f, .03f, 1.45f);
        Check(phase.StandUp(), "can stand before finishing objectives");
        yield return Wait(() => phase.State == BedroomPhase.MorningExploration && !phase.IsTransitioning);
        Check(phase.movement.enabled && phase.capsule.enabled && Vector3.Distance(returnPosition, phase.movement.transform.position) < .1f, "standing restores saved safe position/controller");
        Check(phase.tasks.Choices.Count(c => c.source == "laptop") == 1, "standing preserves task progress");
        for (int day = 1; day <= 3; day++)
        {
            Use("Chair"); yield return Wait(() => phase.State == BedroomPhase.MorningDesk && !phase.IsTransitioning);
            Check(phase.State == BedroomPhase.MorningDesk, "day " + day + " desk available");
            if (day == 1) { RayUse("Laptop", GameObject.Find("Laptop lit screen").transform.position); yield return null; }
            else Check(GameObject.Find("Laptop").GetComponent<BedroomInteractable>().GetPrompt(phase.interactor) == "", "day " + day + " laptop is off (T19)");
            phase.tasks.DebugFinishMorningTasks(); yield return null;
            Check(phase.tasks.TruthUnlocked && !phase.tasks.BedUnlocked, "day " + day + " morning tasks complete but bed still locked");
            phase.ui.CloseModal(); RayUse("TheTruth", GameObject.Find("TruthInteractionVolume").transform.position); yield return null;
            for (int i = 0; i < phase.tasks.Definition.conversation.Length; i++) { ReplyButton(); yield return null; }
            // Day 3 (T5): prying the face glass comes after The Truth, so it is finished here as the activity would.
            foreach (var o in phase.tasks.Definition.objectives.SkipWhile(o => o.id != phase.tasks.Definition.truthObjectiveId).Skip(1)) if (o.required) phase.tasks.CompleteObjective(o.id);
            Check(phase.tasks.IsComplete("truth") && phase.tasks.BedUnlocked, "day " + day + " conversation replies (and the Day 3 pry) unlock bed");
            Check(phase.State == BedroomPhase.MorningDesk, "objectives never start night automatically");
            phase.ui.CloseModal(); phase.StandUp(); yield return Wait(() => phase.State == BedroomPhase.MorningExploration && !phase.IsTransitioning);
            Check(phase.ceilingSwitch.IsOn && !phase.CanStartNight, "late evening requires turning the ceiling light off");
            Check(!phase.GoToBed(), "night entry cannot bypass the ceiling-light gate");
            phase.ceilingSwitch.Interact(phase.interactor);
            Check(!phase.ceilingSwitch.IsOn && phase.CanStartNight, "manual switch interaction permits bed use");
            phase.night.nightDurationSeconds = 2f; Use("Bed");
            yield return Wait(() => phase.State == BedroomPhase.NightIntroduction && !phase.IsTransitioning && phase.ui.DialogueActive, 10);
            Check(phase.State == BedroomPhase.NightIntroduction && phase.ui.DialogueActive, "day " + day + " bed interaction starts the night introduction");
            yield return FinishIntroductionDialogue();
            Check(!phase.ui.DialogueActive, "day " + day + " night introduction dialogue finishes");
            yield return Wait(() => phase.State == BedroomPhase.NightGameplay && !phase.IsTransitioning);
            Check(phase.State == BedroomPhase.NightGameplay, "day " + day + " finished introduction reaches night gameplay");
            Check(Vector3.Distance(phase.view.transform.position, phase.nightCameraAnchor.position) < .01f, "night camera remains at head anchor");
            Check(!phase.movement.enabled && !phase.capsule.enabled && !phase.StandUp(), "night cannot stand or freely walk");
            var fixedPosition = phase.movement.transform.position;
            Key(UnityEngine.InputSystem.Key.W); yield return new WaitForSeconds(.15f); Key(); yield return null;
            Check(Vector3.Distance(fixedPosition, phase.movement.transform.position) < .001f, "night W cannot move player");
            Check(FindObjectsByType<Camera>().Count(c => c.isActiveAndEnabled) == 1 && FindObjectsByType<AudioListener>().Count(a => a.isActiveAndEnabled) == 1, "one camera/listener throughout transitions");
            if (day == 2)
            {
                phase.LoseNight(); Check(phase.State == BedroomPhase.NightLost && phase.ui.ModalOpen, "temporary night-loss result supported");
                ReplyButton(); yield return null;
                if (phase.State == BedroomPhase.NightIntroduction) yield return FinishIntroductionDialogue();
                yield return Wait(() => phase.State == BedroomPhase.NightGameplay && !phase.IsTransitioning);
                Check(phase.State == BedroomPhase.NightGameplay && !phase.ui.ModalOpen, "retry restarts night in same scene");
            }
            yield return Wait(() => phase.State == BedroomPhase.NightWon);
            Check(phase.State == BedroomPhase.NightWon && phase.night.Clock == "6 AM", "day " + day + " prototype clock reaches 6 AM/victory");
            if (day < 3)
            {
                int previousChoices = phase.tasks.Choices.Count; ReplyButton(); yield return Wait(() => phase.State == BedroomPhase.MorningOpening || phase.State == BedroomPhase.MorningExploration); if (phase.opening.IsRunning) phase.opening.DebugSkipOpening();
                yield return Wait(() => phase.State == BedroomPhase.MorningExploration && !phase.IsTransitioning);
                Check(phase.tasks.CurrentDay == day + 1 && !phase.tasks.BedUnlocked && phase.tasks.Current.completedObjectives.Count == 0, "next morning resets only new-day objectives");
                Check(phase.tasks.Choices.Count == previousChoices, "dialogue history persists across days");
                Check(phase.timeOfDayLighting.CurrentStage == StoryTimeOfDay.Morning && !phase.ceilingSwitch.IsOn && phase.timeOfDayLighting.MilestoneCount == 0, "new day resets lighting and lamp without old milestones");
            }
        }
        Check(phase.tasks.CurrentDay == 3 && phase.tasks.Choices.Count == phase.tasks.content.days.Take(3).Sum(d => d.ChatStepCount + d.conversation.Length), "three-day sequence ends with separate choice history");
        Check(phase.ui.ActiveButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().All(b => !b.gameObject.activeSelf || b == phase.ui.buttonTemplate), "third night ends without creating a fourth day");
    }
}
#endif


