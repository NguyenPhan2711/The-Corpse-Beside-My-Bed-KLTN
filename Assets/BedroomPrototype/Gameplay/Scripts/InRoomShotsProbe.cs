#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Editor-only screenshot probe for the T13 in-room clips (run like a check suite: PlayModeCheckRunner.RunAll("InRoomShotsProbe")).
// Night 1 from the bed camera turned toward the monster, retro as saved. Window: Emerge end, Stare, Attack frame 8.
// Under bed: 60 % of Emerging, Exposed, Attack frame 11. Files go to Development/Monsters/v2/; the notes list clip, frame,
// root and head positions, and whether the moonlight reaches the Mouth's face.
public sealed class InRoomShotsProbe : MonoBehaviour
{
    [Serializable] public class Report { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Report report = new Report();
    const string Folder = "Development/Monsters/v2/";
    BedroomPhaseController phase; BedroomEncounterDirector director; NightIntroductionController intro; SchedulingTestOverride scheduling;
    Quaternion anchorRotation; bool skipWas;

    IEnumerator Start()
    {
        phase = FindAnyObjectByType<BedroomPhaseController>(); director = phase.corpse.director; intro = phase.introductions;
        var opening = FindAnyObjectByType<MorningOpeningController>(); if (opening) opening.DebugSkipOpening();
        skipWas = intro.debugAutoSkipAllIntroductions; intro.debugAutoSkipAllIntroductions = true; anchorRotation = phase.nightCameraAnchor.rotation;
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
        if (intro) intro.debugAutoSkipAllIntroductions = skipWas;
        if (phase) phase.nightCameraAnchor.rotation = anchorRotation;
        if (scheduling) Destroy(scheduling.gameObject); scheduling = null;
    }

    IEnumerator Night(params MonoBehaviour[] only)
    {
        director.door.SetEncountersEnabled(false); director.window.SetEncountersEnabled(false); director.underBed.SetEncountersEnabled(false);
        phase.nightCameraAnchor.rotation = anchorRotation; intro.DebugStartNight(1);
        yield return Wait(() => phase.State == BedroomPhase.NightGameplay, 10);
        director.window.panel.SetOpenAmount(0);
        foreach (var m in only) { if (m is WindowMonsterEncounter w) w.SetEncountersEnabled(true); if (m is UnderBedMonsterAI u) u.SetEncountersEnabled(true); }
    }
    void Aim(Vector3 target) { var a = phase.nightCameraAnchor; a.rotation = Quaternion.LookRotation(target - a.position); }
    IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Wait(Func<bool> condition, float timeout) { float end = Time.realtimeSinceStartup + timeout; while (!condition() && Time.realtimeSinceStartup < end) yield return null; }
    IEnumerator Shot(string name, bool reached, MonsterAnimation anim, Transform root, Transform head, string state)
    {
        yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Folder + name + ".png", image.EncodeToPNG()); Destroy(image);
        var a = anim ? anim.animator : null; var info = a ? a.GetCurrentAnimatorStateInfo(0) : default;
        float frames = a && a.GetCurrentAnimatorClipInfo(0).Length > 0 ? a.GetCurrentAnimatorClipInfo(0)[0].clip.length * 24 : 0;
        string clip = anim ? anim.Current + " frame " + (1 + (info.loop ? info.normalizedTime % 1 : Mathf.Min(1, info.normalizedTime)) * (frames - 1)).ToString("F1") + "/" + frames.ToString("F0") : "-";
        report.checks.Add((reached ? "SHOT: " : "SHOT (state not reached): ") + name + " | " + state + " | " + clip + " | root " + root.position.ToString("F2") + " yaw " + root.eulerAngles.y.ToString("F0") + " | head " + head.position.ToString("F2") + " | head-camera " + Vector3.Distance(head.position, phase.view.transform.position).ToString("F2") + " m");
        if (!reached && string.IsNullOrEmpty(report.error)) report.error = "state not reached for " + name;
    }
    // Moonlight on the Mouth's face: inside a moon spot's cone and range with nothing in between.
    string Moonlight(Transform head)
    {
        var moons = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.name.IndexOf("moon", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        if (moons.Length == 0) return "no light named *moon* found";
        return string.Join("; ", moons.Select(l =>
        {
            var to = head.position - l.transform.position; float angle = Vector3.Angle(l.transform.forward, to);
            bool inCone = l.type != LightType.Spot || angle <= l.spotAngle * .5f; bool inRange = l.type == LightType.Directional || to.magnitude <= l.range;
            var hits = Physics.RaycastAll(l.transform.position, to.normalized, to.magnitude - .15f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(director.underBed.visualRoot) && !(h.collider.TryGetComponent<Renderer>(out var r) && (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off))).Select(h => h.collider.name).ToArray();
            return l.name + " (" + l.type + "): angle " + angle.ToString("F0") + " of " + (l.spotAngle * .5f).ToString("F0") + ", distance " + to.magnitude.ToString("F2") + "/" + l.range.ToString("F1") + ", shadow casters in the way [" + string.Join(",", hits) + "] -> " + (inCone && inRange && hits.Length == 0 ? "LIT" : "not lit");
        }));
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        var win = director.window; var bed = director.underBed;
        var stareHead = new Vector3(-.24f, 1.35f, 2.06f);

        // Window: Emerge end (peeking), Stare, Attack frame 8 of 15 (torch never used).
        yield return Night(win); yield return Seconds(1);
        yield return Wait(() => win.State == WindowMonsterState.HeadEmerging && win.anim.Current == "Eyes_Emerge" && win.StateElapsed >= win.Config.emergingDuration - .03f, 60);
        Aim(win.head.position); yield return null;
        yield return Shot("window_emerge_end", win.State == WindowMonsterState.HeadEmerging, win.anim, win.visual, win.head, "window " + win.State + " " + win.StateElapsed.ToString("F2") + " s");
        yield return Wait(() => win.State == WindowMonsterState.AttackWarning, 10); Aim(stareHead); yield return null; yield return null;
        yield return Shot("window_stare", win.State == WindowMonsterState.AttackWarning, win.anim, win.visual, win.head, "window " + win.State + " " + win.StateElapsed.ToString("F2") + " s | face target " + win.faceTarget.bounds.center.ToString("F2"));
        yield return Wait(() => win.State == WindowMonsterState.Attack, 15); float attack8 = 8f / 15f * win.Config.attackDuration;
        yield return Wait(() => win.State != WindowMonsterState.Attack || win.StateElapsed >= attack8, 5);
        yield return Shot("window_attack_f8", win.State == WindowMonsterState.Attack, win.anim, win.visual, win.head, "window " + win.State + " " + win.StateElapsed.ToString("F2") + " s");

        // Under the bed: 60 % of Emerging, Exposed, Attack frame 11 (blanket never used).
        yield return Night(bed); yield return Seconds(.5f); bed.ForceStartEncounter();
        yield return Wait(() => bed.State == UnderBedState.Emerging && bed.StateElapsed >= bed.CurrentConfig.emergingDuration * .6f, 30);
        Aim(bed.head.position); yield return null;
        yield return Shot("underbed_emerge_60", bed.State == UnderBedState.Emerging, bed.anim, bed.visualRoot, bed.head, "under bed " + bed.State + " " + bed.StateElapsed.ToString("F2") + " s");
        yield return Wait(() => bed.State == UnderBedState.FullyExposed, 30); yield return null;
        Aim(bed.head.position); yield return null; yield return null;
        report.checks.Add("MOONLIGHT on the exposed Mouth head " + bed.head.position.ToString("F2") + ": " + Moonlight(bed.head));
        yield return Shot("underbed_exposed", bed.State == UnderBedState.FullyExposed, bed.anim, bed.visualRoot, bed.head, "under bed " + bed.State);
        yield return Wait(() => bed.State == UnderBedState.Attack, 30);
        yield return Wait(() => bed.State != UnderBedState.Attack || bed.StateElapsed >= bed.biteSeconds, 5);
        yield return Shot("underbed_attack_f11", bed.State == UnderBedState.Attack, bed.anim, bed.visualRoot, bed.head, "under bed " + bed.State + " " + bed.StateElapsed.ToString("F2") + " s");
        phase.nightCameraAnchor.rotation = anchorRotation;
    }
}
#endif
