# Play-mode check results after the final dialogue import (2026-12-02)

Each suite ran in a fresh Play session through the generic runner. Per-suite output is in `<Suite>.txt`.
`*.run1.txt` holds a first run when a suite was rerun.
`*.introSkipped.txt` holds an extra run where the runner set
`NightIntroductionController.debugAutoSkipAllIntroductions = true` before starting the suite; the suite itself is unchanged.

| Suite | Result | Where it stops | Caused by dialogue import? |
|---|---|---|---|
| StoryLighting | 28/29, then stops | night start expects NightGameplay, gets NightIntroduction | No (suite predates the night intro) |
| StoryLighting (intro skipped) | **37/37 PASS** | — | — |
| Door | 3 PASS, then stops | Timed out at Dormant (night intro) | No |
| Door (intro skipped) | 19 PASS, then stops | Timed out at Dormant after the door retreat (night encounter timing) | No |
| MonsterAudio | 4 PASS, then stops | waiting for an encounter while phase = NightIntroduction | No |
| DefenseResource | 4 PASS, then stops | "F switches on actual light" (phase NightIntroduction) | No |
| SilentScheduling | 1 PASS, then stops | "closed window starts audible knocking mode" (phase NightIntroduction) | No |
| BedroomFlow | 24 PASS, then stops | "day 1 bed interaction starts night" (phase NightIntroduction) | No |
| NightStateRepair | 4 PASS, then stops | "F works in bed" (phase NightIntroduction) | No |
| Window | 6 PASS, then stops | "F5 shows state..." (phase NightIntroduction) | No |
| UnderBed | 3 PASS, then stops | Night 1 config expects reactionWindow 1.75; the saved value is 3 | No (tuning changed after the check was written) |
| Narrative | 47/48 (same on rerun) | expects corpse cooldown 20–30 s; the saved config is 12–20 s | No (tuning changed after the check was written) |
| CorpseCoordination | 2/3 (same on rerun) | "corpse mandatory pull waits while door owns listening defense"; the suite jumps straight to Night 3 and never touches morning content | No |

Dialogue-caused breakage found and fixed:
- NarrativePlayModeChecks compared the speaker label with the literal "PROTAGONIST". It now uses the localized `speaker.Protagonist` value (now "ME"/"MÌNH").

Suites updated to the new morning flow (finish all laptop chats first, then 7/6/7 Truth talks):
- StoryLightingPlayModeChecks
- DoorPlayModeChecks
