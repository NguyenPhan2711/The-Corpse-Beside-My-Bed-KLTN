#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Play-mode check for the T19 Day 3 glass mini-game (PlayModeCheckRunner.RunAll("FacePryChecks")).
// Day 3 morning after The Truth: take the ruler, [E] at the corpse (fade to the head of the bed), then a virtual mouse drags
// the pieces outward. A short drag (< 50 %) never pops and keeps half its progress; full drags take all 12 off and the
// reveal plays. Screenshots in Development/Day3/pry/: the start view, mid-drag on one piece and the bare face.
public sealed class FacePryChecks : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    const string Folder = "Development/Day3/pry/";
    BedroomPhaseController p; FacePryActivity pry; Mouse mouse; InputSettings originalInput, testInput; bool skipWas, stirsWas; NightIntroductionController intro;

    IEnumerator Start()
    {
        p = FindAnyObjectByType<BedroomPhaseController>(); pry = p.facePry; intro = p.introductions;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true;
        stirsWas = pry.stirs; pry.stirs = false; // random stirs off; the stir section below drives them itself
        originalInput = InputSystem.settings; testInput = Instantiate(originalInput);
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testInput; mouse = InputSystem.AddDevice<Mouse>("FacePryVerification"); Directory.CreateDirectory(Folder);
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
        if (mouse != null) { InputSystem.RemoveDevice(mouse); mouse = null; }
        if (originalInput) { InputSystem.settings = originalInput; originalInput = null; }
        if (testInput) Destroy(testInput);
        if (intro) intro.debugAutoSkipAllIntroductions = skipWas;
        if (pry) pry.stirs = stirsWas;
    }
    void Check(bool ok, string label) { report.checks.Add((ok ? "PASS: " : "FAIL: ") + label); if (!ok && string.IsNullOrEmpty(report.error)) report.error = "Failed: " + label; }
    void Note(string line) => report.checks.Add("NOTE: " + line);
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }
    void Mouse(Vector2 position, bool down) { mouse.MakeCurrent(); var state = new MouseState { position = position }; if (down) state = state.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(mouse, state); }
    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Folder + name + ".png", image.EncodeToPNG()); Destroy(image);
        report.checks.Add("SHOT: " + Folder + name + ".png");
    }
    static float Luminance(Texture2D t) { var px = t.GetPixels32(); double sum = 0; for (int i = 0; i < px.Length; i += 9) sum += (.2126 * px[i].r + .7152 * px[i].g + .0722 * px[i].b) / 255.0; return (float)(sum / Math.Ceiling(px.Length / 9.0)); }
    IEnumerator ScreenLuminance(Action<float> result) { yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture(); result(Luminance(image)); Destroy(image); }
    // Holds the left button on piece i and drags outward by `share` of the pop distance over `frames` frames.
    IEnumerator Drag(int i, float share, int frames, bool release, Func<int, IEnumerator> each = null)
    {
        var from = pry.PieceScreenPoint(i); var dir = pry.OutwardScreenDirection(i); if (dir == Vector2.zero) dir = Vector2.right;
        Mouse(from, false); yield return null; Mouse(from, true); yield return null; yield return null;
        // Pieces overlap on screen, so the centre of one may belong to the piece in front: that piece is the one the player sees and grabs.
        Check(pry.Active >= 0, "pressing on piece " + i + " grabs a piece (active " + pry.Active + ", hovered " + pry.Hovered + ")");
        if (pry.Active >= 0 && pry.Active != i) Note("the centre of piece " + i + " is covered by piece " + pry.Active + " in front");
        for (int f = 1; f <= frames; f++) { Mouse(from + dir * pry.DragPixels * share * f / frames, true); yield return null; if (each != null) yield return each(f); }
        if (release) { Mouse(from + dir * pry.DragPixels * share, false); yield return null; yield return null; }
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        // Day 3, The Truth done: the intro thoughts, then the ruler.
        p.DebugBeginMorning(3); yield return null;
        p.tasks.CompleteObjective(p.tasks.Definition.truthObjectiveId);
        yield return Wait(() => pry.CurrentStep == FacePryActivity.Step.FindTool && !p.ui.DialogueActive, 20);
        Check(pry.CurrentStep == FacePryActivity.Step.FindTool, "after The Truth the activity asks for a tool");
        pry.TakeRuler(); yield return Wait(() => !p.ui.DialogueActive && !p.ui.ModalOpen && !p.ui.GameplayInputSuppressed, 15);
        Check(pry.CurrentStep == FacePryActivity.Step.HaveTool, "the ruler is taken");

        // [E] at the corpse: aim at the spot from the free side of the bed.
        var spot = FindObjectsByType<FacePryInteractable>(FindObjectsInactive.Exclude).First(i => i.kind == FacePryInteractable.Kind.Bed);
        p.capsule.enabled = false; p.movement.transform.position = new Vector3(-.05f, .03f, .35f); p.capsule.enabled = true; p.ReleaseCursor();
        p.view.transform.LookAt(spot.GetComponent<Collider>().bounds.center); Physics.SyncTransforms(); p.interactor.RefreshTarget();
        Check(ReferenceEquals(p.interactor.CurrentTarget, spot) && p.interactor.CurrentPrompt == GameText.UI("prompt.leanOver"), "aiming at the corpse offers " + GameText.UI("prompt.leanOver") + " (prompt '" + p.interactor.CurrentPrompt + "', target " + p.interactor.ResolvedTargetName + ", collider " + (p.interactor.CurrentCollider ? p.interactor.CurrentCollider.name : "none") + " at " + p.interactor.TargetDistance.ToString("F2") + " m, reason '" + p.interactor.BlockedReason + "', reach " + p.interactor.interactionDistance + ")");
        if (p.interactor.CurrentTarget == null) yield break;
        float before = 0, fovBefore = p.view.fieldOfView; yield return ScreenLuminance(l => before = l);
        p.interactor.CurrentTarget.Interact(p.interactor); yield return new WaitForSecondsRealtime(.3f);
        float mid = 0; yield return ScreenLuminance(l => mid = l);
        Note("fade: screen luminance " + before.ToString("F3") + " before, " + mid.ToString("F3") + " 0.3 s into the fade");
        Check(mid < before * .5f, "the move to the head of the bed fades the screen");
        yield return Wait(() => p.State == BedroomPhase.MorningPry && !p.IsTransitioning, 5);
        Check(p.State == BedroomPhase.MorningPry && pry.CurrentStep == FacePryActivity.Step.Prying && Cursor.lockState != CursorLockMode.Locked, "the player stands at the head of the bed with the cursor visible");
        Mouse(new Vector2(Screen.width * .5f, Screen.height * .5f), false); yield return new WaitForSecondsRealtime(.5f);

        // Framing: angle, every piece on screen, size.
        var cam = p.view.transform; var face = pry.glass.fragments.Select(f => f.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        var down = face.center - cam.position; float angle = Vector3.Angle(down, Vector3.ProjectOnPlane(down, Vector3.up));
        var vps = pry.glass.fragments.SelectMany(f => Corners(f.bounds)).Select(c => p.view.WorldToViewportPoint(c)).ToArray();
        float minX = vps.Min(v => v.x), maxX = vps.Max(v => v.x), minY = vps.Min(v => v.y), maxY = vps.Max(v => v.y);
        Note("close-up camera " + cam.position.ToString("F2") + ", " + angle.ToString("F0") + " deg below horizontal, fov " + p.view.fieldOfView + ", face " + down.magnitude.ToString("F2") + " m away, face glass spans viewport x " + minX.ToString("F2") + "-" + maxX.ToString("F2") + ", y " + minY.ToString("F2") + "-" + maxY.ToString("F2"));
        Check(angle >= 55 && angle <= 65, "the view looks down at the face at 55-65 deg (" + angle.ToString("F0") + ")");
        Check(minX > .05f && maxX < .95f && minY > .05f && maxY < .95f, "all 12 pieces are in view");
        Check(maxY - minY > .4f, "the face is comfortably large (glass spans " + ((maxY - minY) * 100).ToString("F0") + " % of the screen height)");
        yield return Shot("pry_start");

        // A short drag (40 %) does not pop, and keeps half of it on release.
        int removed = pry.Removed; int first = Enumerable.Range(0, 12).First(i => pry.glass.fragments[i].enabled);
        yield return Drag(first, .4f, 8, true);
        Check(pry.Removed == removed && pry.glass.fragments[first].enabled, "a 40 % drag does not pop the piece");
        Check(Mathf.Abs(pry.Progress(first) - .2f) < .05f, "letting go keeps half the progress (" + pry.Progress(first).ToString("F2") + ")");

        // Stirs: a piece held when the corpse stirs snaps back to nothing (a thought explains it the first time);
        // a piece let go before the stir keeps its progress.
        pry.stirs = true; int caught = pry.Caught, stirred = pry.StirCount;
        yield return Drag(first, .4f, 8, false);
        int held = pry.Active; float heldProgress = held >= 0 ? pry.Progress(held) : 0;
        pry.DebugStir(); yield return null;
        Check(pry.StirWarning, "a stir starts with its warning (he breathes in, the glass trembles)");
        yield return Wait(() => pry.Stirring, 3); yield return null; yield return null;
        Check(held >= 0 && pry.Caught == caught + 1 && pry.Active < 0 && pry.Progress(held) < .001f, "holding a piece when he stirs snaps it back to nothing (was " + heldProgress.ToString("F2") + ", now " + (held >= 0 ? pry.Progress(held).ToString("F2") : "-") + ")");
        Check(p.ui.DialogueActive, "the first time, a thought says to stay still");
        Mouse(pry.PieceScreenPoint(first), false); yield return null;
        yield return Wait(() => !pry.Stirring && !pry.StirWarning && !p.ui.DialogueActive, 15);
        yield return Drag(first, .4f, 8, false); int grabbed = pry.Active;
        Mouse(pry.PieceScreenPoint(first), false); yield return null; yield return null; float kept = grabbed >= 0 ? pry.Progress(grabbed) : -1;
        pry.DebugStir(); yield return Wait(() => pry.Stirring, 3); yield return Wait(() => !pry.Stirring, 3);
        Check(grabbed >= 0 && kept > 0 && pry.Caught == caught + 1 && Mathf.Abs(pry.Progress(grabbed) - kept) < .01f && pry.StirCount == stirred + 2, "letting go before he stirs keeps the progress (" + kept.ToString("F2") + ")");
        pry.stirs = false;

        // Every piece: drag outward past the pop distance (mid-drag screenshot on the first one).
        int ticksBefore = pry.Ticks; bool shotTaken = false; var lifted = new List<string>();
        for (int n = 0; n < 12; n++)
        {
            yield return Wait(() => !p.ui.DialogueActive && pry.Active < 0 && pry.CurrentStep == FacePryActivity.Step.Prying, 15);
            int i = Enumerable.Range(0, 12).FirstOrDefault(k => pry.glass.fragments[k].enabled && pry.glass.fragments[k].GetComponent<Collider>().enabled);
            if (!pry.glass.fragments[i].enabled) break;
            var home = pry.glass.fragments[i].transform.position;
            yield return Drag(i, 1.25f, 12, true, f =>
            {
                if (f == 7) lifted.Add(i + ":" + (Vector3.Distance(home, pry.glass.fragments[i].transform.position) * 1000).ToString("F0") + "mm");
                return !shotTaken && f == 7 ? MidShot() : null;
            });
            IEnumerator MidShot() { shotTaken = true; yield return Shot("pry_mid_drag"); }
            yield return Wait(() => !pry.glass.fragments[i].enabled || pry.CurrentStep != FacePryActivity.Step.Prying, 5);
        }
        Note("piece lift at 7/12 of the drag (about 70 %): " + string.Join(" ", lifted));
        Check(pry.Ticks > ticksBefore, "creak ticks play while a piece comes loose (" + (pry.Ticks - ticksBefore) + ")");
        yield return Wait(() => pry.Removed >= 12, 20);
        Check(pry.Removed == 12, "dragging each piece outward removes all 12 (" + pry.Removed + ")");
        yield return Wait(() => pry.CurrentStep == FacePryActivity.Step.Reveal, 10); yield return new WaitForSecondsRealtime(.6f);
        yield return Shot("pry_bare_face");
        yield return Wait(() => pry.CurrentStep == FacePryActivity.Step.Done && !p.IsTransitioning, 30);
        Check(pry.CurrentStep == FacePryActivity.Step.Done && p.tasks.IsComplete(pry.objectiveId) && p.State == BedroomPhase.MorningExploration, "the reveal plays and the morning carries on");
        Check(Mathf.Abs(p.view.fieldOfView - fovBefore) < .01f, "the close-up lens is put back (fov " + p.view.fieldOfView + ", was " + fovBefore + ")");
    }
    static IEnumerable<Vector3> Corners(Bounds b) { for (int i = 0; i < 8; i++) yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); }
}
#endif
