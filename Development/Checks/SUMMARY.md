# Play-mode check results (2026-12-02, after "Update play-mode checks to night intro and current balance")

Each suite ran in a fresh Play session. The runner only starts the suite and records the result; it does **not** touch
`NightIntroductionController.debugAutoSkipAllIntroductions`. It also checked that the flag was off before each suite and records its value afterwards.
Per-suite output is in `<Suite>.txt`. The previous round's files are in `previous/`.

| Suite | Result | Intro handling | Flag after the suite |
|---|---|---|---|
| StoryLighting | **37/37 PASS** | skips (own setup) | restored (off) |
| Door | **29/29 PASS** | skips (own setup) | restored (off) |
| MonsterAudio | **60/60 PASS** | skips (own setup) | restored (off) |
| DefenseResource | **52/52 PASS** | skips (own setup) | restored (off) |
| SilentScheduling | **33/33 PASS** | skips (own setup) | restored (off) |
| NightStateRepair | **103/103 PASS** | skips (own setup) | restored (off) |
| Window | **48/48 PASS** | skips (own setup) | restored (off) |
| UnderBed | **42/42 PASS** | skips (own setup) | restored (off) |
| BedroomFlow | **76/76 PASS** | plays through all three intros | off (never set) |
| Narrative | **61/61 PASS** | plays intros itself (unchanged) | off |
| CorpseCoordination | **FAIL** (2 pass) - left unchanged, see the gameplay bug below | sets the flag itself and does not restore it (existing behaviour, not changed) | on |

`UnderBedPlayModeChecks.before-isolation.txt` is the first run of this round, before the isolation fix described below.

## Investigation: Door "Timed out at Dormant" after the retreat (`investigate_door.txt`)

Neither of the two suspected cases. The wait was not too short, and the door does come back.
- The suite overrides the door cooldown to 0.4 s. The log shows it counting down to 0 normally.
- During that 0.4 s, the director picked the **window**: Night 1 gives the window weight 1, and the Door suite never disabled it.
- The window encounter then holds the director's single slot, so the door cannot be scheduled before the 12 s wait ends.

This is a test-isolation problem, not a door bug. UnderBed had the same problem at "new attempt begins only after cooldown"
(the director picked the door: `LastSelected=Door`). Both suites now disable the monsters they don't test, the same way the Door suite already disabled the under-bed monster.

## Investigation: CorpseCoordination vs. Night 3 concurrent defense - GAMEPLAY BUG (`investigate_corpse_door*.txt`)

In `investigate_corpse_door.txt`, only case A1 is valid. Its other cases failed to start because of the director's 3 s quiet interval; they were rerun in `investigate_corpse_door_2.txt`.

Setup:
- Night 3 values come from the saved assets:
  - door: reactionGrace 0.55 s, listening 3.5 s
  - corpse: beckoning 5 s, reaching 4 s, resistance 1.75 s, gaze 35°
  - schedule: allowConcurrentDefense on, +0.75 s grace
- Only the door's warning stages (footsteps, knocks, opening) were shortened, to place the overlap exactly.
- The input is real: test keyboard and mouse, with the camera aimed at the corpse's head.

| Case | Strategy | Result |
|---|---|---|
| A1 door listens first, corpse reaches 0.5 s later | hold R, then also hold Q while facing the corpse | **LOST**: the door attacks in the same frame Q starts resisting |
| C3 corpse reaches first, door listens 0.5 s later | hold R, then also hold Q | **LOST** |
| A2 door first, corpse 0.5 s later | R until the door retreats, then Q (0.25 s reaction) | survived; corpse pull at 0.74 when Q starts |
| B1 door first, corpse at the same moment | R until the door retreats, then Q | survived; pull at 0.85 |
| C1 corpse first, door 0.5 s later | Q first, then R | **LOST**: the door attacks at resistance 0.84 |
| C2 corpse first, door 0.5 s later | R first, then Q | **LOST**: the corpse pull reaches 1.0 before the door finishes |

**Conclusion: a player cannot handle both at once, and the "corpse first, door shortly after" ordering cannot be won with any strategy.**

Cause, in `CorpseEncounterController`:
- Entering `Resisting` calls `phases.ClearHeldDefenses()`, which releases the held breath.
- `BlocksOtherDefenses` (true while Resisting) makes `BedroomPhaseController.CanUseNightDefenses` false, so R stops counting as quiet.
- So `allowConcurrentDefense` lets both threats become defenders together, but the input rules make one of the two defenses impossible during the overlap.
- The +0.75 s grace (door 0.55 → 1.30 s, corpse pull +0.75 s) is shorter than the 1.75 s resistance and the 4.05 s listening, so it cannot close the gap.

The CorpseCoordination check "corpse mandatory pull waits while door owns listening defense" was left unchanged, as instructed. It now fails depending on timing:
- in earlier runs, at that check (the corpse doesn't wait anymore);
- in this run, one step earlier: the corpse reached before the director could schedule the door, and its pull lost the night.

It should be rewritten once the intended rule for R+Q overlap is decided.

## Checks changed this round (purpose kept)

| Suite / check | Old expectation | New expectation | Why |
|---|---|---|---|
| BedroomFlow / "day N bed interaction starts night" | the bed goes straight to NightGameplay | three checks: "bed interaction starts the night introduction" (NightIntroduction + dialogue open), "night introduction dialogue finishes" (played with Enter like a player), "finished introduction reaches night gameplay" | the bed now always starts the night introduction; the flow suite should prove the real path |
| BedroomFlow / "retry restarts night in same scene" | NightGameplay one frame after Retry | Retry → the introduction is played if shown → NightGameplay with no modal | retry replays the introduction; the check still proves retry returns to the night in the same scene |
| UnderBed / "three separate configs retain requested forgiving Night 1 defaults" | N1 initialDelay == 15, reactionWindow == 1.75, requiredHidingDuration == 3 | (a) three distinct configs with valid timings (cooldown min <= max, chances in 0-1); (b) reaction window and cooldown min/max N1 >= N2 >= N3, fake-out N1 <= N2 <= N3 | no fixed numbers; proves that Night 1 is the most forgiving and the nights get harder |
| UnderBed / "new attempt begins only after cooldown" | (unchanged condition) | same condition; setup now disables door and window encounters | isolation: the director gave the slot to the door |
| Narrative / "corpse success uses configurable randomized cooldown" | 19 < remaining <= 30 s | sampled cooldown (remaining + time since Dormant) is within `config.cooldown` min-max (±0.1 s frame tolerance), and the range is not a single value | reads the config instead of hard-coding it; still proves the cooldown is randomized and configurable |
| Narrative / "corpse becomes eligible only after Night 3 intro with a 20-second initial delay" | remaining > 19 s | initialDelay - 1 < remaining <= `config.initialDelay` | it passed, but it was the same kind of hard-coded balance number |
| Door / "cooldown schedules new encounter" | (unchanged condition) | same condition; setup also disables the window encounter, and the wait is the config's cooldown max + 12 s | isolation: the director gave the slot to the window |
| 8 mechanic suites (setup only, no check changed) | night intro not handled | each suite turns on `debugAutoSkipAllIntroductions` in its own setup and restores the previous value when it finishes (and in OnDestroy) | these suites test mechanics, not the introduction |
