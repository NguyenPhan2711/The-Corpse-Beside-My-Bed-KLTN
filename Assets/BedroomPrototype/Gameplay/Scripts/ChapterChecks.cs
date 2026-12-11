#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
// T21: Main menu > Chapters. Each of the six entries, picked from the real main menu, loads the bedroom at that morning or
// night with the day's glass stage and corpse state and the earlier days done. Night 1 then goes lose -> Try again -> win ->
// next morning; Night 3's corpse is ready and its encounter starts at its normal time. The suite survives the scene loads.
public sealed class ChapterChecks : MonoBehaviour
{
    [Serializable] public class Result { public bool finished, passed; public string error; public List<string> checks = new List<string>(); }
    public Result report = new Result();
    void Check(bool value, string label) { report.checks.Add((value ? "PASS: " : "FAIL: ") + label); if (!value) throw new Exception(label); }
    IEnumerator Wait(Func<bool> done, float timeout = 20, string what = "") { float end = Time.realtimeSinceStartup + timeout; while (!done() && Time.realtimeSinceStartup < end) yield return null; if (!done()) throw new Exception("Timed out " + what + " | " + State()); }
    BedroomPhaseController p;
    string State() { p = FindAnyObjectByType<BedroomPhaseController>(); return p ? "phase=" + p.State + " day=" + p.tasks.CurrentDay + " transitioning=" + p.IsTransitioning : "scene=" + SceneManager.GetActiveScene().name; }

    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            bool more = false; object next = null;
            try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; } catch (Exception ex) { report.error = ex.ToString(); break; }
            if (!more) { stack.Pop(); continue; }
            if (next is IEnumerator nested) { stack.Push(nested); continue; }
            yield return next;
        }
        Time.timeScale = 1; report.finished = true; report.passed = string.IsNullOrEmpty(report.error);
        Debug.Log("Chapter checks: " + report.passed + " " + report.error);
    }

    static readonly (int day, bool night)[] Order = { (1, false), (1, true), (2, false), (2, true), (3, false), (3, true) };
    IEnumerator Run()
    {
        yield return MainMenuRows();
        foreach (var (day, night) in Order) yield return Chapter(day, night);
    }

    // Main menu Settings: the Brightness and Light intensity < > buttons at both limits, and the Night length row.
    IEnumerator MainMenuRows()
    {
        SceneManager.LoadScene("MainMenu"); yield return Wait(() => FindAnyObjectByType<MainMenuController>(), 10, "for the main menu"); yield return null;
        var menu = FindAnyObjectByType<MainMenuController>(); menu.settingsButton.onClick.Invoke(); yield return null;
        float brightness = GameSettings.Brightness, light = GameSettings.LightIntensity; var length = GameSettings.NightLength;
        var b = menu.settings.GetComponentInChildren<BrightnessSelector>(); var l = menu.settings.GetComponentInChildren<LightIntensitySelector>(); var n = menu.settings.GetComponentInChildren<NightLengthSelector>();
        GameSettings.SetBrightness(GameSettings.MaxBrightness); b.brighter.onClick.Invoke(); bool topB = Mathf.Approximately(GameSettings.Brightness, GameSettings.MaxBrightness); b.darker.onClick.Invoke(); bool downB = Mathf.Approximately(GameSettings.Brightness, GameSettings.MaxBrightness - GameSettings.BrightnessStep);
        GameSettings.SetBrightness(GameSettings.MinBrightness); b.darker.onClick.Invoke(); bool lowB = Mathf.Approximately(GameSettings.Brightness, GameSettings.MinBrightness); b.brighter.onClick.Invoke(); bool upB = Mathf.Approximately(GameSettings.Brightness, GameSettings.MinBrightness + GameSettings.BrightnessStep);
        Check(topB && downB && lowB && upB, "main menu: Brightness < > work at both limits");
        GameSettings.SetLightIntensity(GameSettings.MaxLightIntensity); l.higher.onClick.Invoke(); bool topL = Mathf.Approximately(GameSettings.LightIntensity, GameSettings.MaxLightIntensity); l.lower.onClick.Invoke(); bool downL = Mathf.Approximately(GameSettings.LightIntensity, GameSettings.MaxLightIntensity - GameSettings.LightIntensityStep);
        GameSettings.SetLightIntensity(GameSettings.MinLightIntensity); l.lower.onClick.Invoke(); bool lowL = Mathf.Approximately(GameSettings.LightIntensity, GameSettings.MinLightIntensity); l.higher.onClick.Invoke(); bool upL = Mathf.Approximately(GameSettings.LightIntensity, GameSettings.MinLightIntensity + GameSettings.LightIntensityStep);
        Check(topL && downL && lowL && upL, "main menu: Light intensity < > work at both limits");
        bool all = true; string names = "";
        for (int i = 2; i >= 0; i--) { n.buttons[i].onClick.Invoke(); yield return null; all &= (int)GameSettings.NightLength == i && PlayerPrefs.GetInt(GameSettings.NightLengthKey) == i; names = n.labels[i].text + (names.Length > 0 ? " / " : "") + names; }
        Check(all && n.rowLabel.text == GameText.UI("settings.nightLength"), "main menu: the Night length row picks and saves each of " + names);
        GameSettings.SetBrightness(brightness); GameSettings.SetLightIntensity(light); GameSettings.SetNightLength(length); menu.settings.Close();
    }

    IEnumerator Chapter(int day, bool night)
    {
        string name = (night ? "Night " : "Day ") + day;
        SceneManager.LoadScene("MainMenu"); yield return Wait(() => FindAnyObjectByType<MainMenuController>(), 10, "for the main menu"); yield return null; yield return null;
        var menu = FindAnyObjectByType<MainMenuController>();
        Check(menu.chaptersButton && menu.chapters && menu.chaptersButton.transform.GetSiblingIndex() == menu.playButton.transform.GetSiblingIndex() + 1, name + ": the main menu has Chapters right under Play");
        menu.chaptersButton.onClick.Invoke(); yield return null;
        var panel = menu.chapters; var labels = panel.entries.Select(e => e.label.text).ToArray();
        Check(panel.IsOpen && panel.entries.Length == 6 && panel.entries.All(e => e.label.text == GameText.UI(ChaptersPanel.Key(e.day, e.night)) && e.label.text.Length > 0), name + ": Chapters lists " + string.Join(", ", labels));
        var entry = panel.entries.First(e => e.day == day && e.night == night);
        entry.button.onClick.Invoke();
        Func<bool> arrived = () => { p = FindAnyObjectByType<BedroomPhaseController>(); return p && p.tasks.CurrentDay == day && !p.IsTransitioning && (night ? p.State == BedroomPhase.NightGameplay && p.night.Running : p.State == BedroomPhase.MorningExploration || p.State == BedroomPhase.MorningOpening); };
        yield return Wait(arrived, 15, "for " + name); yield return null; yield return null;
        p = FindAnyObjectByType<BedroomPhaseController>(); var reveal = p.corpse.reveal; var tasks = p.tasks;
        bool day1Glass = reveal.day1Glass.Where(r => r).All(r => r.enabled), day2Glass = reveal.day2Glass.Where(r => r).All(r => r.enabled);
        bool noDay1 = reveal.day1Glass.Where(r => r).All(r => !r.enabled), noDay2 = reveal.day2Glass.Where(r => r).All(r => !r.enabled);
        Check(day == 1 ? day1Glass && day2Glass : day == 2 ? noDay1 && day2Glass : noDay1 && noDay2, name + ": the body glass is the day " + day + " stage");
        Check(p.State == (night ? BedroomPhase.NightGameplay : day == 1 ? BedroomPhase.MorningOpening : p.State), name + ": starts in " + p.State + (night ? " (right after the introduction, clock " + p.night.Clock + ")" : ""));
        if (day > 1 || night) Check(tasks.GetStoryValue("D1_MOM").Length > 0 && tasks.GetStoryValue("D1_KHOA").Length > 0 && tasks.GetStoryValue("D1_VY").Length > 0, name + ": the Day 1 messages are answered (first replies, as skipped)");
        Check(night ? tasks.BedUnlocked : !tasks.BedUnlocked, name + (night ? ": that day's morning is done" : ": that morning starts fresh"));
        if (day == 3 && !night) Check(!reveal.FaceBare && reveal.PiecesLeft > 0 && !reveal.Finished, name + ": the face glass is still on (" + reveal.PiecesLeft + " pieces) for the pry");
        if (day == 3 && night) Check(reveal.Finished && reveal.FaceBare && p.corpse.NightActive, name + ": the corpse is ready (reveal finished, face bare)");
        if (night && day == 1) yield return LoseRetryWin();
        if (night && day == 2) yield return KeepHour();
        if (night && day == 3) yield return CorpseStarts();
    }

    // Night length changed mid-night (pause menu): the in-game hour stays, the clock carries on at the new length.
    IEnumerator KeepHour()
    {
        var was = GameSettings.NightLength; var d = p.corpse.director;
        d.door.SetEncountersEnabled(false); d.window.SetEncountersEnabled(false); d.underBed.SetEncountersEnabled(false);
        GameSettings.SetNightLength(GameSettings.NightLengthOption.Medium); Time.timeScale = 10;
        yield return Wait(() => p.night.Hour >= 2, 20, "for 2 AM"); Time.timeScale = 1;
        int hour = p.night.Hour; float part = p.night.Elapsed / p.night.nightDurationSeconds;
        GameSettings.SetNightLength(GameSettings.NightLengthOption.Normal);
        Check(Mathf.Approximately(p.night.nightDurationSeconds, 300) && p.night.Hour == hour && Mathf.Abs(p.night.Elapsed / 300 - part) < .01f && p.night.Running, "Night 2: Night length Medium -> Normal at " + hour + " AM keeps the hour (" + (part * 100).ToString("F0") + "% of the night, now " + p.night.Elapsed.ToString("F0") + " s of 300)");
        GameSettings.SetNightLength(was);
    }

    // Chapters > Night 1 -> lose -> Try again -> win -> the next morning, all on the normal path.
    IEnumerator LoseRetryWin()
    {
        p.LoseNight(LoseCause.Other); yield return Wait(() => p.State == BedroomPhase.NightLost && p.ui.nightScreens.IsShowing && !p.ui.nightScreens.InBlackHold, 10, "for the lose screen");
        var retry = p.ui.nightScreens.ButtonRoot.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b => b.name == "Try again");
        Check(retry, "Night 1 from Chapters: the lose screen has Try again"); retry.onClick.Invoke();
        yield return Wait(() => p.State == BedroomPhase.NightIntroduction || p.State == BedroomPhase.NightGameplay, 5, "for the retry");
        if (p.State == BedroomPhase.NightIntroduction) { yield return null; p.introductions.SkipIntroduction(); }
        yield return Wait(() => p.State == BedroomPhase.NightGameplay && p.night.Running, 10, "for the retried night");
        Check(p.tasks.CurrentDay == 1, "Night 1 from Chapters: Try again restarts Night 1");
        p.night.CompleteNow(); yield return Wait(() => p.State == BedroomPhase.NightWon, 5, "for the win");
        p.NextMorning(); yield return Wait(() => p.tasks.CurrentDay == 2 && !p.IsTransitioning && (p.State == BedroomPhase.MorningExploration || p.State == BedroomPhase.MorningOpening), 15, "for the Day 2 morning");
        var reveal = p.corpse.reveal; yield return null;
        Check(reveal.day1Glass.Where(r => r).All(r => !r.enabled) && reveal.day2Glass.Where(r => r).All(r => r.enabled), "Night 1 from Chapters: lose, Try again, win, then the Day 2 morning (" + p.State + ") with the Day 2 glass");
    }

    // Night 3 from Chapters: with the other monsters off, the director picks the corpse at its normal (scaled) time.
    IEnumerator CorpseStarts()
    {
        var d = p.corpse.director; var c = p.corpse;
        d.door.SetEncountersEnabled(false); d.window.SetEncountersEnabled(false); d.underBed.SetEncountersEnabled(false);
        float started = p.night.Elapsed; Time.timeScale = 4;
        yield return Wait(() => c.State == CorpseEncounterState.Beckoning, 30, "for the corpse");
        Time.timeScale = 1;
        float expected = Mathf.Max(d.ScaleDelay(d.CurrentSchedule.initialDelay), d.ScaleDelay(c.config.initialDelay));
        Check(d.LastSelected == BedroomEncounterKind.Corpse && p.night.Elapsed - started <= expected + 3, "Night 3 from Chapters: the corpse encounter starts at " + p.night.Elapsed.ToString("F1") + " s of night (its scaled first delay " + expected.ToString("F1") + " s, pace x" + d.Pace.ToString("F2") + ")");
        c.ResetEncounter();
    }
}
#endif
