# Shared scheduling and silent open-window encounters

## Night length and pacing (current)

Each night lasts 5 real minutes, 50 seconds per in-game hour. The length is `nightSeconds` in NightSchedule1/2/3; nothing in the scene or code sets it. The clock starts after the night introduction, so the Night 3 fracture takes nothing from the 5 minutes.

- `initialDelay`: quiet before the first threat.
- `opportunityInterval`: from one start to the next chance for another. With overlapping warnings (Nights 2 and 3) it decides how soon a second cue can join.
- `recoveryInterval`: quiet after the last active threat has ended, divided by the hourly ramp (x1 at 12 AM to x1.3 from 5 AM). This is the main control for the number of encounters.
- `useShuffleBag` is on for every night: each threat appears once before any repeats, so a short night never misses one (on Night 3, the corpse).

`NightPacingChecks` plays all three nights with a fixed seed and reports the encounters. The notes below describe earlier stages; where numbers differ, the config assets are right.


The active BedroomPrototype_PlayerFigure scene is edited in place. No new scene, camera, player or director is created.

Diagnosis before changes: the old director used UnityEngine.Random.value correctly, but selected only among requests made after independent initial timers. Under-bed requested at15/12/10s, door25/23/21s and window30/28/26s on Nights1/2/3. Under-bed was therefore the sole initial candidate. No seed reset, list-priority rule or intentional tutorial was found. Existing random cooldowns and weighted sampling could not correct that fixed opening eligibility.

BedroomEncounterDirector now owns the initial opportunity and subsequent randomized opportunities. NightSchedule1/2/3 assets use shared initial delays18/16/14s; intervals8–14/6–11.5/4–9s; equal base weights1/1/1. All enabled, dormant, ready encounters join the same candidate pool from the first decision. No normal actor waits for its obsolete per-enemy initial delay. Door/window legacy serialized delay values are hidden for compatibility; the under-bed delay is used only with standalone/external coordinators.

Eligibility excludes disabled actors/configs, zero selection weights, non-dormant actors, actors still on individual cooldown, mandatory player transitions/closing, raised blanket, and window whenever player state is not InBed. Candidates are gathered in stable encounter-kind order, independently of hierarchy/component order. One weighted draw occurs at a scheduling opportunity, with an immediate activation recheck. Empty/blocked opportunities retry at selectionInterval; there are no per-frame chance rolls. Player operation leases and existing out-of-bed return grace are preserved. Returning to bed never restarts the night clock.

The director uses a private System.Random stream seeded once per night. Normal seeds are newly generated; useFixedSeed/fixedSeed are optional debugging controls. Night offsets make Nights2/3 distinct while reproducible. Selection, random opportunity intervals and managed random cooldowns share this stream; the global Unity random state is not reset. Restart automatic scheduling is an explicit Play-mode debug context menu, not an automatic per-frame operation.

Configure each night asset's underBedWeight, doorWeight and windowWeight. A ready open window multiplies its base weight by1.5 below15s,2 below30s,3 at/after30s, capped by WindowEncounterConfig. With base weights1/1/1 and all three eligible, the closed probabilities are1/3 each and the maximum-open probabilities are20%/20%/60%. These remain relative weights, not guaranteed attacks; cooldown and player-state exclusions redistribute probability. Closing resets open danger and enforces the existing safe cooldown.

forceFirstEncounter defaults None. Only Night1 honors a configured tutorial target, and only while it is eligible. Nights2/3 always ignore this tutorial field. No automatic rotation or forced alternation is used; legitimate random repeats remain possible.

Night1/2 currently use exclusive encounter sequences. Night3 enables overlapping warnings with maximumWarningConcurrency2. New warning starts require active actors to remain in warning stages. A shared defense reservation gates under-bed exposure, door listening and window AttackWarning so mandatory counters cannot overlap. The second warning waits without starting its reaction clock. Door/window defense stages also wait for a raised blanket to lower. The under-bed early-blanket/fresh-press rule is preserved. This architecture supports later overlap tuning without duplicating attack state machines.

Window closed: Knocking -> Opening -> HeadEmerging -> AttackWarning -> Retreat/Attack. Existing tapping escalation, latch and visible panel swing remain. Window already open: SilentApproaching -> HeadEmerging -> AttackWarning -> Retreat/Attack. The silent path does not call pane movement, knocks, latch/opening audio or monster listening/breathing audio. It also suppresses explicit attack text cues by default (showSilentAttackDebugCue is opt-in). Retreat sound after a successful counter is still allowed. Inspector defaults: silent approach1.2s, emergence2.5s, reaction2.5s, continuous face exposure0.8s. Silent emergence/reaction are not shortened by danger. Both paths use the same flashlight/range/face-ray counter and leave the panel open after retreat.

Manual silent test: enter Play mode and use Bedroom Prototype > Debug > Start Window Test Night; for isolated testing disable automaticScheduling on the existing director. F5 Force window encounter with a closed panel tests noisy mode. Repel using F and mouse aim, wait until Dormant, then Force again without closing the panel. The second attempt is silent and should be noticed visually. F5 Force window open followed by Force encounter also starts silent mode. Debug force can bypass the actor's own cooldown intentionally but still respects night/player state, active threat and transition safety. Normal automatic selections always respect cooldowns. F3/F4 and Space/R remain the existing counters.

Development diagnostics: enable logScheduling on BedroomEncounterDirector. Every opportunity logs night, player state, seed, eligible kinds/weights, result/defer reason, each actor's status/cooldown, open state and danger. Logs default off. F5 remains window-specific debugging. Run Bedroom Prototype > Debug > Simulate first encounter selections for a fast report in Temp/BedroomPrototype/SchedulingStatistics.json; fixed-seed replay and eligibility cases are included.

Statistics from the executed normal-seed 1000-selection sample: UnderBed353(35.3%), Door326(32.6%), Window321(32.1%); chi-square1.778 against equal weights. A5000-selection 1:1:3 run returned980/1001/3019(19.6/20.02/60.38%). Outside-bed and cooldown simulations selected excluded enemies zero times; fixed-seed replay matched. These are not claims that every1000 selections must be exactly equal. Reports are copied to Validation.

Runtime changes: BedroomEncounterDirector, UnderBedMonsterAI, DoorMonsterEncounter, WindowMonsterEncounter, WindowEncounterConfig, and config-field documentation. New runtime data/helper: NightEncounterSchedule and BedroomEncounterSelection. Editor-only utilities/harnesses: EncounterSchedulingStatistics, SchedulingTestOverride, SilentSchedulingPlayModeChecks. Existing counter tests use temporary schedule clones rather than changing saved settings. No third-party, narrative, movement or interaction assets are replaced.

Missing audio: project still has no finished AudioClip assets. Runtime test clips are generated, silent, unsaved buffers used only to verify AudioSource playback calls and their absence in silent mode. Audio quality/mix and full-length balancing still require imported clips and manual headphone playtests.

Executed live suite: 33 checks passed, including both real AudioSource playback paths for a closed window and absence of knock/latch/open/listening calls for an open window, both flashlight counters, cooldown exclusion, state restrictions, explicit Night1 tutorial, loss/retry/victory and defense arbitration. Three fixed-seed full sequences were seed1 UnderBed?Window?Door; seed5 Door?UnderBed?Window; seed2 Window?Door?Window. A further overlapping warning sequence Door?UnderBed?UnderBed?Door?UnderBed completed with real blanket and breath counters, with no simultaneous mandatory stages. Auto-aim test input is queued after LateUpdate to avoid stale-camera feedback; this is test-only code.


Manual-force note: after a retreat, wait for the director's global quietInterval (default3 seconds) as well as Dormant before pressing Force again. Normal automatic selection also respects each actor cooldown; debug Force intentionally bypasses only that actor cooldown.


Tutorial/inactive eligibility checks passed on Nights2 and3: an inactive window root was excluded, and a deliberately configured forced UnderBed tutorial did not leak beyond Night1. With only Window weighted/enabled, both later nights selected Window. The original door regression also passed29 checks.


Further regressions passed with shared scheduling: 48 window/flashlight/interaction checks and 103 repeated player-state checks. Manual counter suites disable automatic scheduling only for their isolated forced-start portions; the separate seeded runtime suite exercises actual automatic selection. This prevents test resets from racing legitimate shared scheduling opportunities.


Final regression total: 328 passing gameplay checks (33 silent/seeded/overlap +4 tutorial/inactive eligibility +29 door +41 under-bed +48 window +103 player state +70 three-day progression), in addition to the statistical simulation cases. No test failures remain in the recorded final runs. Timings were accelerated in runtime configuration clones for integration testing, while the saved night settings retain their normal delays and cooldowns. Finished audio assets remain unassigned, so sound quality and full-length difficulty balance still need manual testing.

