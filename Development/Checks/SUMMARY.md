# Play-mode check results (2026-12-03, after the pixel UI restyle)

All 12 existing suites, plus the new `PixelUiPlayModeChecks`, were run with `PlayModeCheckRunner.RunAll(...)`, one fresh Play session per suite.

| Suite | Result |
|---|---|
| StoryLighting | 37/37 |
| Door | 29/29 |
| MonsterAudio | 60/60 |
| DefenseResource | 52/52 |
| SilentScheduling | 33/33 |
| BedroomFlow | 76/76 |
| UnderBed | 42/42 |
| NightStateRepair | 103/103 |
| Window | 48/48 |
| Narrative | 61/61 |
| CorpseCoordination | 14/14 on rerun. In the batch it failed once at 6/14: the night was lost before "Q successfully counters corpse". That run took 16 s instead of the usual 6–7 s. Three reruns in a row passed; the step uses no UI. |
| DefenseOverlap | 25/25 |
| PixelUi (new) | 409/409 checks plus 32 screenshots |

No existing suite needed changes. Dialogue replies, pause options and result options are still real `Button`s under `ui.ActiveButtonRoot`, in the same order.

`PixelUiPlayModeChecks` covers 1920x1080 and 1280x720 (Game view), in EN and VI. For each, it checks:
- Truth line, reply choice, inner thought, morning objectives, pause menu and its settings page, game over, 6 AM screen;
- every visible non-laptop text is Tiny5 at 8/16/24 and has a glyph for every character and a drop shadow;
- the canvases use a whole-number scale (x4 at 1080p, x2 at 720p);
- the "> " selection moves with W/S/arrows and E.

Its report is in `Development/UIRestyle/verify.txt`, and the screenshots are in `Development/UIRestyle/`.

---

# Earlier round (2026-12-02, after the pause / game over / night survived UI)

All 12 suites were run with `PlayModeCheckRunner.RunAll(...)`, one fresh Play session per suite. **All passed**:

| Suite | Result |
|---|---|
| StoryLighting | 37/37 |
| Door | 29/29 |
| MonsterAudio | 60/60 |
| DefenseResource | 52/52 |
| SilentScheduling | 33/33 |
| BedroomFlow | 76/76 |
| UnderBed | 42/42 |
| NightStateRepair | 103/103 |
| Window | 48/48 |
| Narrative | 61/61 |
| CorpseCoordination | 14/14 (now sets `disableFakeOuts` during the run and restores it and the intro-skip flag afterwards) |
| DefenseOverlap | 25/25 |

No suite needed changes for the new `LoseNight(LoseCause)` and result screens:
- the screens' buttons exist from the start but stay invisible and unclickable until revealed;
- `ui.ActiveButtonRoot` points at them, so the suites' "press the result button" steps still work.

The UI's own Play-mode verification is in `Development/PauseGameOver/`:
- `verify.txt`: pause, morning and night, EN and VI;
- `verify_night.txt`: the pause freeze, losing to each monster, and the night survived screens;
- `Screens/`.

The night sections of `verify.txt` failed because of harness mistakes; `verify_night.txt` reruns them correctly, all passing.

---

# Earlier round ("Night 3: only compatible defenses may overlap")

Each suite ran in a fresh Play session through `Assets/BedroomPrototype/Editor/PlayModeCheckRunner.cs`.
The runner only starts a suite and records its result. It never touches `debugAutoSkipAllIntroductions`: it refuses to start if the flag is already on, and it records the flag's value afterwards.
Per-suite output is in `<Suite>.txt`. The previous rounds' files are in `previous/`.

| Suite | Result |
|---|---|
| **DefenseOverlap (new)** | **25/25 PASS** |
| StoryLighting | **37/37 PASS** |
| Door | **29/29 PASS** on rerun. The first run failed once mid-listening (Night 1, where the new rule is inactive), see `DoorPlayModeChecks.run1.txt` |
| MonsterAudio | **60/60 PASS** |
| DefenseResource | **52/52 PASS** |
| SilentScheduling | **33/33 PASS** |
| NightStateRepair | **103/103 PASS** |
| Window | **48/48 PASS** |
| UnderBed | **42/42 PASS** |
| BedroomFlow | **76/76 PASS** |
| Narrative | **61/61 PASS** |
| CorpseCoordination (unchanged) | **14/14 PASS in 1 of 3 runs.** The other 2 failed before the overlap check; see "CorpseCoordination" below |

## The rule

- Concurrent defense (Night 3) now only applies to the pairs in `NightEncounterSchedule.compatibleDefensePairs`. The list is saved in all three schedule assets and editable in the inspector; the default is Door+Window and Door+UnderBed.
- Any other pair waits:
  - the later threat stays in its warning stage, holding before its defense stage;
  - it waits until the earlier defender's encounter is over (it has released its slot, the same point Nights 1-2 already use);
  - then it waits the director's quiet gap (`quietInterval`, 3 s in the scene).
- Waiting costs the player nothing. Every threat's reaction timer only starts when it enters its defense stage, so a held threat keeps its full time. The new checks verify this for each pair.
- Warnings still overlap on Nights 2-3. Only defense stages are kept apart.
- Code: `BedroomEncounterDirector.TryBeginDefense` / `CompatibleDefenseClear` / `IsDefenseHeld`, and `NightEncounterSchedule.DefensesCompatible`.

## Pair tests (`investigate_pairs.txt`)

Setup:
- Real Night 3 defense values.
- Only warning stages and the corpse's start delay are shortened, so the second threat's defense starts about 0.5 s after the first.
- Real keyboard and mouse input with 0.25 s reactions.
- Each pair was run in both orders, holding both inputs together and handling them one after the other.

| Pair | Verdict | Why |
|---|---|---|
| Door + Window | **possible** | R and the flashlight (F + aim) work at the same time; survived holding both, in both orders |
| Door + UnderBed | **possible** | R and Space work at the same time; survived holding both with the door first. With the under-bed first, the existing rule that nothing else may start a defense while the blanket is raised already makes the door wait |
| Door + Corpse | **impossible** | Q resistance turns night defenses off (`BlocksOtherDefenses` and `ClearHeldDefenses`), so held breath stops counting and the door attacks |
| Window + Corpse | **impossible** | Q resistance switches the flashlight off in the same frame. The window face is at yaw −176° and the corpse at +85° from the bed camera: 261° apart the long way, outside both the 7° face tolerance and the 35° gaze |
| UnderBed + Corpse | **impossible** | Q resistance disables the blanket, and a raised blanket stops the corpse from starting its defense. The one "together" run that survived worked only because the blanket covered after the 1.75 s resistance had ended, i.e. one after the other |
| Window + UnderBed | **impossible** | A raised blanket switches the flashlight off; with the window first, holding both always lost |

The harness's aiming in the Window/Corpse runs took the short way and hit the ±180° yaw clamp (see "Test-side fix" below). The Window/Corpse verdict comes from the window-first run, where the flashlight switched off the moment Q resistance started. That does not depend on aiming.

## New checks (`DefenseOverlapChecks`)

| Check | What it proves |
|---|---|
| door defense waits while corpse owns its defense | Door+Corpse (reverse order of CorpseCoordination's existing check) |
| under-bed defense waits while window owns its defense | Window+UnderBed |
| corpse defense waits while window owns its defense | Window+Corpse |
| under-bed defense waits while corpse owns its defense | UnderBed+Corpse |
| … starts only after the … encounter ends plus the quiet gap, with its full reaction time | for each pair above: no early start, and no reaction time used up while waiting |
| player survives … then … one after the other | for each pair above: the enforced order is winnable with real input |
| door and window defenses still overlap on Night 3 (window gets the concurrent grace) | a compatible pair still overlaps |
| holding R while lighting the window survives both at once | the overlap is playable |

Test-side fix found while writing the suite:
- The bed camera's yaw is clamped to ±180° around its anchor.
- Turning from the window (−176°) to the corpse (+85°) therefore means swinging 261° the long way.
- The aim helper now steers in the anchor's yaw range, as a player has to. This is not a game bug.

## CorpseCoordination - unchanged, intermittent (not caused by the new rule)

The overlap logic now does what this check expects:
- In the traced passing run (`investigate_corpse_coordination.txt`), the corpse stays in Beckoning while the door listens.
- It reaches only after the door's encounter is over plus the gap.
- All 14 checks pass, including "corpse mandatory pull waits while door owns listening defense".

The failures (`CorpseCoordinationChecks.fakeout-run.txt` and the latest `CorpseCoordinationChecks.txt`) stop earlier, while the suite waits for the door to reach Listening:
- The traced failing run (`investigate_corpse_coordination_run2.txt`) shows the door rolled a **fake-out** (`FakeRetreat`). The Night 3 door fake-out chance is 0.33, and this suite does not set `disableFakeOuts`.
- So the door never opens, and the corpse's pull ends the night.
- The other failure has the same signature but was not traced.
- The same failure happened in the previous round, before this change.

Proposed fix (not applied; waiting for approval): add `d.disableFakeOuts = true;` (restored afterwards) to the suite's setup, as the suites using `SchedulingTestOverride` already do.

## Previous round: checks changed (kept for reference)

| Suite / check | Old expectation | New expectation | Why |
|---|---|---|---|
| BedroomFlow / "day N bed interaction starts night" | the bed goes straight to NightGameplay | "bed interaction starts the night introduction", "night introduction dialogue finishes", "finished introduction reaches night gameplay" | the bed now always starts the night introduction |
| BedroomFlow / "retry restarts night in same scene" | NightGameplay one frame after Retry | Retry → the introduction is played if shown → NightGameplay with no modal | retry replays the introduction |
| UnderBed / "three separate configs retain requested forgiving Night 1 defaults" | N1 initialDelay == 15, reactionWindow == 1.75, requiredHidingDuration == 3 | valid timings, and N1 >= N2 >= N3 for windows and cooldowns, fake-outs ascending | no fixed numbers |
| UnderBed / "new attempt begins only after cooldown" | unchanged | door and window disabled in setup | isolation |
| Narrative / corpse cooldown and initial delay | 19 < remaining <= 30 s; remaining > 19 s | within `config.cooldown`; within `config.initialDelay` | read from the config |
| Door / "cooldown schedules new encounter" | unchanged | window disabled in setup; wait = cooldown max + 12 s | isolation |
| 8 mechanic suites (setup only) | night intro not handled | skip intros in their own setup and restore the flag afterwards | they test mechanics, not the introduction |
