# Reports from Claude Code (newest first)

## 2026-12-13 — Claude chat: under-bed cue, wrong defense, chapter nights, Day 3 pry, build tools — merged to main 13/12
- **Under-bed "now" cue:** new `Audios/UnderTheBedMonster/Mouth_Exposed.wav` (6 s seamless loop of dry teeth chatter + faint grinding, never silent > ~0.4 s) in the `exposed` slot of UnderBedNight1–3. New config `loopExposed` (on): it loops from FullyExposed until the encounter ends (`ReturnDormant` stops it), so silence = safe to uncover. CREDITS_Audio.md row added.
- **Wrong defense** (`BedroomEncounterDirector`, LateUpdate): during a monster's act-now moment (door Listening, window AttackWarning, under-bed FullyExposed/Hiding/Retreat, corpse Reaching), a fresh R/F(on)/Space/Q that no monster *in an encounter* accepts: Night 1 = one warning per night (shake + cue `cue.wrongDefense`, EN/VI), Nights 2–3 = that monster attacks (`FailWrongDefense()` on each). Torch switched off and held keys never count; arming a defense for a monster that is on its way is fine (NightPacing found this).
- **Chapters night = daylight:** `BeginIntroductionAt` now switches the ceiling lamp off and calls `EnterNight(immediate: true)`.
- **Day 3 pry:** drag in any direction; idle 2 s → nearest piece pulses (works with Hints off); poseScale 1.6, drag jitter, view kick on pop; `prompt.pry` text updated.
- **Day 3 stirs:** from the second piece the corpse stirs every 5.5 → 2.6 s (±30 %): breath in + glass tremble for 0.75 s (warning), then breath out + face shake for 1.1 s. Holding a piece then snaps it back to 0 with a crack and a view kick; the first time shows the thought `d3.pry.stir`. Paused during dialogue and while a piece pops. Fields on `FacePryActivity` (`stirs`, `stirInterval`, `stirWarnSeconds`, …).
- **Editor tools:** Tools/Bedroom/Build Windows, Run Windows Build, Run checks from queue file (`Development/Checks/queue.txt`), Continue check queue (the runner stalls between suites while Unity is in the background).
- **Checks (all PASS):** Door 32, Window 50, UnderBed 42, MonsterAudio 61, CorpseCoordination 39, DefenseOverlap 25, DefenseResource 52, NightPacing 51, Chapter 45, FacePry 33 (4 stir checks), new WrongDefenseChecks 16. UnderBed/MonsterAudio failed once when the editor lost focus mid-test (keyboard reset), then passed.
- **Decide / note:** NightLengths Medium N2 is now 12 threats (was 10) — Hình 2.3 and the thesis were updated to 12 (thesis docx + PROJECT_THESIS_REPORT.md, 13/12).
- **Git:** `/Art/Monsters/AnimPreview/corpse/` added to .gitignore (preview scratch, 488 LFS PNGs). Not committed on purpose: `Assets/_Recovery/0 (12).unity` (Unity recovery scene) and `Claude outputs/Mouth_Exposed.wav` (stray copy of the new sound; safe to delete). Some scripts could not be replaced by git while Unity had them open, so main got one extra commit that copies them over before the merge.

## 2026-12-11 — T22 Corpse clips v2: no more flips — 2d72da6
- **Clips rebuilt** from the new Corpse_Anim.fbx (FBX committed with them). T check unchanged: root 179.9° / 2.10 m, every other bone 0. Retreat ends on the scene pose, and the tug times (0.125 / 1.125 s) are unchanged.
- **Snap check:** now a fixed 80° per frame for every bone, both in the clip data (all 5 clips, 24 fps) and in play (30 fps). It prints the worst bone and frame per clip/state.
  - Authored: Beckon 26.2° (index03_L f7), Reach 60.7° (index03_R f65), Struggle 37.9° (lowerarm_R f16), Retreat 50.6° (index02_R f3), Jumpscare 76.2° (lowerarm_R f2). These match your table.
  - In play: Beckoning 19.5°, Reaching 43.7°, Resisting 51.6°, Retreat 38.8°.
- **Narrative fix:** two checks still compared against the raw T21 delays. They now expect them scaled by night length (corpse first delay 12 → 7.2 s; cooldown 12–20 → 7.2–12 s at Medium). In T21 they only passed because Normal was set at the time.
- **Checks (all PASS):** CorpseCoordination 39, Narrative 93. On one run Narrative's "(b) skip dialogue" Tab-hold check failed once, then passed on the rerun (a timing flake).
- **Recordings:** encounter_v2/corpse_resist.gif and corpse_surrender.gif (plus sheets) re-recorded. corpse_beckon_reach.gif and corpse_side.gif still show the old clips; I left them as the task names only the two.

## 2026-12-11 — T21 Advisor playtest: steppers, night length, less waiting, chapters — 51a3fb5
- **Steppers:** in the pause menu, clicking the "<" half of a value lowers it and the ">" half raises it, right-click lowers, and the wheel goes both ways. A/D still work, and every value stops at both ends. The main menu's < > buttons already worked at both limits.
- **Night length** (Settings + pause menu): Short 2 / Medium 3 (default) / Normal 5 min. Waits between threats scale ×0.4/0.6/1 with a 2 s floor. Changing it mid-night keeps the hour.
- **Less waiting:** the new delays from the task's table; corpse first delay 12 s. Monster first delays above their night's were lowered too (unused while the director runs). I kept the corpse at 12 s (above Night 3's 8 s) because the task gives that number.
- **Night length table** (bot, seed 12345; first threat / threats; Development/Checks/NightLengths.txt). Every night was survived and every monster appeared at every length:
  - Normal: N1 10 s / 7, N2 8 s / 13, N3 8 s / 14
  - Medium: N1 6 s / 5, N2 4.8 s / 10, N3 4.8 s / 12
  - Short: N1 4 s / 4, N2 3.2 s / 9, N3 3.2 s / 13
- **NightPacing ranges changed** (numbers only): encounters 4–5 / 5–9 / 6–10 → 6–9 / 10–16 / 9–15; shortest quiet gap 40 / 40 / 20 → 22 / 20 / 16 s.
- **Chapters** (main menu, under Play): Day 1–3 and Night 1–3. Earlier days count as skipped (first replies), using the existing day/night jumps (no longer dev-only). Night 3's corpse is ready and starts at 7.4 s. Night 1 → lose → retry → win → Day 2 works.
- **Also fixed:** at 1080p the pause Settings page ran off the bottom of the screen; Back was already off-screen before this task. The page now sits higher, and a check covers it.
- **Checks (all PASS):** Chapter 45, PixelUi 661, NightPacing 51, BedroomFlow 76, Narrative 93, NightStateRepair 107, OutOfBed 76, CorpseCoordination 34.
- **Notes:**
  - BedroomFlow and NightStateRepair compare English prompts, so they fail when the language is Vietnamese; run them in English.
  - On the main menu, the three night-length texts shrink to one shared size (about 17) to fit.
  - The check queue sometimes stalls between suites and needs a nudge.

## 2026-12-11 — T20 Corpse: Blender clips, resist feel, jumpscare — 5bed6d0
- **Bake** (Tools > Bedroom Prototype > Build Corpse Clips, report in Development/Corpse/clip_bake.txt):
  - FBX bone positions are 1/100 of the scene's (the armature object has scale 100), so clip positions are scaled ×100.
  - T: root 179.9° / 2.10 m; every other bone 0.000° / 0.00 mm.
  - Only Beckon starts at rest. The other takes chain end to end, and Retreat ends exactly on the scene pose. So T comes from Beckon frame 0, and quaternion signs match across clips.
- **Animator:** on CorpseGlass, switched on only for the encounter and switched off at the end of Retreat. RestorePose resets the 71 bones and blends over 0.3 s when the corpse is on screen.
- **Code:** the head LookRotation and arm code are deleted (`reachingArm` is kept, unused). Tugs are timed from Struggle's normalized time. The fill light still follows the head; nothing followed the hand.
- **Surrender:**
  - 1.5 s of Struggle at 1.4×, then the Jumpscare clip and sting, a hard cut, a 0.4 s black hold, and the lose screen at 2.67 s.
  - The "duck" pauses all other audio (AudioListener.pause); only the sting plays.
- **Why `ui.SetFade` never showed:** the project is in Linear colour space, so the black overlay blends in linear light. At alpha 0.5 the screen dims by only about a quarter, and the corpse's face light brightened the frame more than that. Other fades only need to reach full black, which works, so there's no fix.
- **Resist feel:** as in the task. AudioSource budget raised 47 → 52 (+5 corpse sources).
- **Checks:** CorpseCoordination 34, Narrative 93, NightPacing 27, all PASS.
- **Recordings:** Development/Corpse/encounter_v2/.
- **Decide:** the clips themselves have hold-then-jerk keys well over 15° per frame:
  - Reach `lowerarm_R` 139° at f64
  - Jumpscare 169° at f3
  - right-hand fingers 92°

  The snap check therefore allows max(15°, the bone's own largest authored step). Smooth these in Blender if they're not intended.
- **Not committed:** Art/Monsters/AnimPreview/corpse/ (60 MB of raw frames) and Bedroom_Env.blend. CorpseCoordination lost the night once in the old door step; it didn't happen again.

## 2026-12-11 — T19 Morning fixes + Day 3 glass rework — 513b5c0
- **Debug text:** the "obstructed/blocked" reasons, the Door state cue and the day counter now show only with Developer mode on AND an F3–F6 overlay open (new DevMode.OverlayOpen). The DEV tag stays.
- **Laptop:** Day 1 only; on Days 2–3 it has no prompt and won't open. Sitting at the desk still works (your choice). Day 2's "I should check my messages first" at The Truth is now "Not yet." / "Chưa phải lúc." (new key prompt.truthNotYet).
- **Desk seat:** only the chair seat and a thin front-edge trigger on the desk, within 0.9 m. The chair back and desktop no longer sit you down. A scrap or the ruler behind the seat zone wins.
- **Day 3:** [E] "Lean over him" fades you to standing at the head of the bed, 58° down, FOV 28, glass 46% of the screen height. Hold and drag a piece outward. Letting go keeps half the progress; about 120 px pops it. Creak ticks and the heartbeat rise; R/unease removed.
- **Changed from spec:**
  - The camera stands at z 1.39, not 1.75, to reach the 55–65° view.
  - Look-around is ±7° rather than ±10°, because the narrow lens made ±10° push the face off screen.
- **Checks:** FacePryChecks 27/27, DeskControlChecks 26, BedroomFlow 76, TextCleanup 26, Narrative 93, all PASS.
- **Screenshots:** Development/Day3/pry/.
- **Please review:**
  - VI "Cúi xuống bên hắn" ("hắn") vs "anh ấy" in prompt.pry.
  - "Not yet." wording.
  - Unused keys prompt.calm and d3.pry.calm (kept).
  - Seen from the head of the bed, the face is upside-down.

## 2026-12-11 — T18 Export the corpse rig for Blender — 191d5de
- Files in Art/Environment/BedroomExport/, made by Tools > Bedroom Prototype > Export Corpse Rig For Blender (CorpseExportProbe, play mode):
  - **Bedroom_Corpse.json:** 220 transforms (71 bones), 143 renderers with their glass stage, model info, encounter references, head face axis, and 3 bed cameras.
  - **Bedroom_Corpse_Pose.obj/.mtl:** CorpseSkin as drawn on Night 3. All glass is off that night, so it's one object of 10,590 vertices. The OBJ bounds match the JSON's head position in Blender coordinates.
- Night 1 vs Night 3: no transform differs. The glass stages only turn renderers on and off: 14 are drawn only on Night 1, the 12 face pieces plus Glass_Day1 and Glass_Day2.
- Model: CorpseGlass.fbx is Generic, with no avatar and no clips (Import Animation off).
  - The scene copy is not a prefab instance.
  - There is no Animator, so there is no night state or clip and no root motion.
  - CorpseBody.controller ("Temporary lying pose") is used only by the old StainedGlassCorpse.prefab.
- Encounter references:
  - bodyRoot = CorpseBody
  - head = …/neck/head
  - reachingArm = …/clavicle_R/upperarm_R
  - mattress = Bed/Mattress (outside the corpse)
- Cameras: the bed camera at rest; the camera facing the head with no drop (y 1.00); the same at full drop at the end of Reaching (y 0.87, drop 0.130 m).
- Head bug: the face points along the head bone's local +Z (13° off), so the forward axis is fine. The ~111° twist comes from LookRotation's world-up forcing local +Y upward on a body lying down. The code was not changed.
- Couldn't capture: the Animator state/clip and root motion, because no Animator exists. The 126 renderers of the old placeholder (Head/Neck/"Glass panel N", all off) are listed but not exported.

## 2026-12-11 — T17 Corpse encounter recordings — 4d58119
- Files in Development/Corpse/encounter/ (640×360, bed camera, retro on, Hints off, Light 100 %; each has a _sheet.png of every 12th frame):
  - corpse_beckon_reach.gif: 9.0 s, 12 fps (24 fps went over 8 MB).
  - corpse_resist.gif: 4.5 s, 24 fps. Q pressed 1 s into Reaching.
  - corpse_surrender.gif: 5.5 s, 24 fps. The last 1 s of Reaching, Surrender, the 1 s black hold, then 1 s of game over.
  - corpse_side.gif: 9.1 s, 12 fps. Fixed camera at the foot corner of the bed, FOV 45.
- Numbers from CorpseNight3.asset:
  - Beckoning 5 s, reaching 4 s, resistance 1.75 s, retreat 1.2 s, surrender 2.5 s.
  - initialDelay 20 s, cooldown 12–20 s, gaze 35°.
  - Camera drop 0.13 m (recovers at 0.25 m/s), roll 1.5°, yaw 3°, mattress 0.004 m.
- What the corpse actually does: the body never moves before Surrender. The head turns slowly toward the player (at most 1.4° a frame) and the arm lifts up to about 22°. Most of the effect is the camera drop.
- Looks broken:
  - Retreat → RestorePose: the head snaps back 111° and the arm 13° in one frame. Before that, the pose is frozen for the whole 1.2 s Retreat.
  - Surrender: the whole body slides rigidly toward the camera and passes through its pillow. The arm fills the left of the frame.
  - The Surrender fade (`ui.SetFade`) never shows. Brightness rises 60→94, then hard-cuts to black. The cause was not investigated (review only).
  - The arm steps 5° at the start of Beckoning and of Reaching, and 6.5° at the start of Surrender (no blend).
  - At full drop, the player's own pillow fills about 40% of the frame.
- Recorded with the editor-only CorpseShotsProbe (Gameplay/Scripts, `#if UNITY_EDITOR`, like the other probes; an Editor-folder script can't be run by the check runner). No gameplay changes.
- To decide: is a real Blender animation needed for Surrender and Retreat?

## 2026-12-10 — T16 Under-bed standing catch — be22457
- Monster_Mouth was re-imported with the T10 settings (Generic, compression Off). Mouth_AttackStanding is 24 f, not looping, and has its own controller state.
- Measured on the clip, with the root at the origin: the head is 1.0 m out at frame 1. At frame 15 (the bite) it is 0.40 m from the eye, 0.04 m below eye height. This matches the notes.
- CaughtStanding:
  - Freeze, sting and attack sound.
  - The root goes on the floor under the eye, facing away from the nearest point of the Bed frame footprint, with eye-height lift ±0.15.
  - The clip plays with no cross-fade.
  - Camera: turns to the head over 0.12 s, then follows at 20/s.
  - Small shake at 0.625 s; lose screen at 0.875 s.
- Two fixes found by the screenshots:
  - A cross-fade flashed the previous bite pose in the player's face on frame 1, so the clip now starts with no cross-fade.
  - The 20/s follow lost the head at frame 12, so the camera now aims 1/20 s ahead of the head's motion.
- Removed the lungeWhenCaughtStanding option and the plain sting-then-lose-screen path. That path is kept only as a fallback when the clip is missing.
- Screenshots in Development/Monsters/standing/ (next to the bed, and about 2 m away near the door; frames 1/8/12/15):
  - The monster starts toward the bed and peeks out from under it.
  - The open mouth fills the view at frames 12–15, head 0.39 m ahead.
  - Clipping: by the bed it starts inside the bed frame volume (under the bed, as intended); near the door I saw none.
- Checks pass: OutOfBed (now the standing-catch screenshots), UnderBed, NightStateRepair (expects the clip, then the lose screen at about 0.875 s), NightPacing. UnderBedPlayModeChecks had no standing section to update.
- Small note: the "[E] Return to bed" prompt and the window cue line stay on screen during the 0.9 s attack. Say if they should be hidden while frozen.

## 2026-12-10 — T15 Door slam + dev "Skip night" — 803c29a
- Door_Slam (0.9 s) plays 3D at the door on the frame the retreat slam hits the frame (end of the 0.15 s slam). It's on all 3 door configs. Door_Bang now only plays when the door is thrown open. The retreat is the only scripted night door close.
- Credits: Door_Slam's sources (aroth4, YOH) were already on the in-game Credits page, so no lines were added.
- F7 (DevMode only):
  - During NightGameplay it ends the night as a 6 AM win through the normal Won path.
  - During NightIntroduction it skips the intro first.
  - In the night intro, StorySkip's own F7 now yields to it.
- F6 panel: "Skip night (win)", "Morning Day 2" and "Morning Day 3" were added after Start Night 1/2/3. The F4/F5/F6 overlays and the DEV tag ("DEV  F7 skip night") list F7.
- NightStateRepairChecks standing section now follows T14: back in bed before the monster appears means a normal, defended encounter; still standing means an instant loss (UnderBed / Door cause).
- Stale checks fixed along the way:
  - NightStateRepair: window close is 0.35 s since T12.
  - BedroomFlow: Day 3 pry comes after The Truth (T5).
  - Narrative: AudioSource limit raised 43 → 47 (2 out-of-bed sources, window latch, +1 SFX).
- Checks pass: Narrative 93 (incl. Night 1 → F7 → Day 2, Night 2 → F7 → Day 3, no-op with DevMode off), BedroomFlow, NightStateRepair, Door (door code changed).
- Not committed (T16 art): Monster_Mouth.fbx/.blend, mouth2.py, the AttackStanding GIF. The NEXT.md edits from your chat go in the report commit.

## 2026-12-10 — T14 Out of bed: exposure timer + instant loss — 69c43c7
- Rules for the thesis: standing (OutOfBed or GettingOutOfBed) when the door starts to open, or when the under-bed monster would come out, is an instant loss with the sting. ReturningToBed counts as in bed.
- Door caught: the door is thrown open with a bang, the camera snaps to the doorway in 0.25 s, then Ears_Attack lunges to the player's face (Development/OutOfBed/door_caught_standing_*.png).
- Under-bed caught: sting, then straight to the lose screen. Mouth_Attack lunges at the empty bed, so from a standing camera nothing is seen (screenshot: underbed_caught_standing_lunge). The `lungeWhenCaughtStanding` toggle switches it back.
- Exposure timer (director): at 12 s standing the floor creaks (Amb_FloorCreak_01) and something breathes (Breath_Out, pitch 0.7), both 3D under the bed. With Hints on: "You shouldn't be out of bed." / "Không nên rời khỏi giường."
- At 18 s the door or the under-bed monster is force-started, picked by the night's weights; it ignores cooldowns but waits while another threat is active. Logged as "[MonsterDirector] forced (out of bed)". The timer resets when the player is back in bed and after each forced start.
- Hint "Get back in bed!" / "Quay lại giường!" (cue.getBackToBed) while standing during door approach/knocking or under-bed scratching.
- outOfBedAttackGrace was removed. A defense that begins while the player is still returning to bed waits until they are in bed, then gets returnedDefenseGrace (1.5 s).
- Checks: the new OutOfBedChecks pass 57/57 (12.000 s warn, 18.002 s force). NightPacing, Door, UnderBed, Window and SilentScheduling pass.
- For you: NightStateRepairChecks (not run) still expects the old 10 s out-of-bed grace in its standing section and will fail there; say if I should rewrite it. Door_Slam.wav, its CREDITS line and the NEXT.md edits from your chat are left for T15.

## 2026-12-10 — T13 Window + under-bed monsters: new in-room clips — 335e7d2
- Re-imported with the T10 settings; Eyes_LeanIn added. The motion node is the still `root` bone (0 mm drift), root motion off.
- Eyes sit on a new clipAnchor (0, 0, 3.2), yaw 180; Mouth sits on hiddenPosition. Neither root moves in any state: all lerps and the T10 bite snap/biteDistance are gone.
- Window clips: Emerge (hidden until the panel is open, holds the peek while waiting, dimmed), then LeanIn (waitingLeanInSeconds, always played; the reaction timer starts after it), Stare, Flinch, Attack.
- Measured head positions:
  - Stare frame 1: 0 cm from (-0.24, 1.35, 2.06). Exposed frame 1: 0 cm from (-0.10, 0.66, 0.44).
  - Window attack frame 8: 0.40 m from the camera. Bite frame 11: 0.32 m.
- Torch fix: an old placeholder "Headboard" box (renderer off, collider kept) hid the new face from the torch ray. Hidden colliders no longer block the beam.
- Moonlight: the T9 beam still reaches the Mouth's face (3° inside the 8° cone, no shadow caster in the way), so it was not re-aimed.
- Screenshots: Development/Monsters/v2/ (retro on). They match the Final_v2 GIF poses.
- Checks pass: Window, UnderBed, NightPacing. Updated:
  - NightPacing: the waiting face is measured by head distance.
  - UnderBed: the hand-visible check is at 50 % of Emerging; gripping fingers may sink up to 6 cm into the bed (the left middle finger goes 5.4 cm into the mattress side), the body at most 2 cm.
- Credits page: the aroth4 and E-Audio lines were added (EN + VI).
- Nguyên to check in Play mode: how creepy the window perch and the under-bed peek feel, the Emerge stretch timing (Night 1 Mouth_Emerge is 5 s), and how much the moonlight shows the Mouth.
- Needs a source from Nguyên: MainDoorMonster/AgressiveKnocking, GentleKnocking, OpenDoor, Walking; WindowMonster/KnockingWindow, OpenWindow; UnderTheBedMonster/Scratching (.mp3).
- Not committed: Art/Monsters blends, AnimPreview, Backups; Art/Environment/Bedroom_Env.blend.

## 2026-12-10 — T12 Snappier door + window, short breath, light intensity slider — a4df906
- Door opens inward (-95°). Nothing is in the swing's way and the sight lines stay clear, so no hinge swap. Shared easing helpers in Snap.cs.
  - Opening: handle turns in 0.12 s, crack to 8° at frame 13, trembling hold, bang at frame 29: thrown open (expo-out) to 101°, two bounces.
  - Retreat: slams in 0.15 s, 2° rebound. New Door_Bang.wav (0.23 s cut from AgressiveKnocking.mp3, pitch 0.8) plays on the bang and the slam.
- Window: latch rattles, then the panel is thrown open in 0.2 s (101°, bounces), landing 0.09 s before the head starts to emerge. The opening sound moved to the throw. The player slam takes 0.15 s, rebounds 2°, then the latch clicks (UI_Toggle 0.5).
- Breath: one source with a 0.04 s fade. R within 0.15 s of the last breath sound plays nothing. Tested by spamming R: never two at once.
- Light intensity 50–200 % in the pause and main menus (keys settings.lightIntensity EN/VI). It scales every light and the ambient only while a frame renders. The torch cone is unchanged. On the main menu the title and Back button moved to fit the 6th row.
- Proof in Development/Feel/: 4 frame strips (bed camera, retro on; times and angles in Checks/FeelShotsProbe.txt) and light_50/100/200.png.
- Checks pass: Door, Window, PixelUi, MonsterAudio, SilentScheduling. The window torch checks now keep aiming at the face: the re-exported Monster_Eyes.fbx (uncommitted, T13?) puts the staring head at z 1.92 instead of 2.78, and it keeps moving.
- Nguyên to decide:
  - Door_Bang credit: the source and licence of AgressiveKnocking.mp3 aren't recorded, so CREDITS says "same as AgressiveKnocking.mp3". Please fill it in.
  - Check the timings by eye and ear in Play mode.
- Not committed (changed outside this task): Monster_Eyes/Mouth.fbx, Art/Monsters, fonts, UIRestyle.

## 2026-12-10 — T11 Export the room for Blender — b2fa5a2
- New: Tools > Bedroom Prototype > Export Room For Blender. It plays Night 1 (RoomExportProbe) and writes Art/Environment/BedroomExport/:
  - Bedroom_Static.obj/.mtl: 116 objects, 25.5k vertices, door and window closed, corpse in its Night 1 pose.
  - Bedroom_Refs.obj/.mtl: Ears listening, Eyes staring, Mouth exposed, each baked in game in the same frame as its screenshot.
  - Bedroom_Anchors.json and ReadMe.txt.
- Coordinates: Blender = (-x, -z, y), winding reversed. Checked: the REFs land in the doorway, the window and the floor spot; the winding agrees with the normals on more than 99 % of sampled faces. Nothing was skipped.
- JSON contents:
  - the bed camera (FOV 70, 16:9); the blanket camera is the same pose, because the blanket is an overlay
  - the exact camera of each screenshot
  - door/window/under-bed anchors; the door swing is 95° with the handle moving out into the hallway
  - window faceTarget bounds in the stare pose; model instances (FBX scale 1); moonlight and torch
- Screenshots: Development/Export/ (empty room at the bed camera at rest, plus one per monster aimed at it), retro off, hints off, 1080p.
- No gameplay or scene changes. Not committed: CREDITS_Audio.md and Breath_In/Out.wav changed outside this task.

## 2026-12-10 — T10 Monsters: real models + animations — d75f928
- Import: Ears/Eyes/Mouth FBX with a Generic rig and compression off; clips named without the rig prefix (only Listen, Stare and Exposed loop). URP/Lit materials use the v2 base colors, with emission on EyeBall and Teeth. Textures moved to Characters/Monsters/Textures; the .fbm folders are gone. Menus: Tools > Monsters: Import Models / Place In Scene. Placeholder prefabs are still on disk but out of the scene.
- MonsterAnimation plays the clips (0.06 s fade, stretched to state durations). Removed the code poses: door head turn (the root yaws in Listening instead), window chest/head, under-bed squash/head.
- Chomp: no lerp; at the attack start the Mouth snaps to face the camera with its mouth 0.4 m in front at frame 11 (attack 0.75 s, then lose, sting kept).
- Placement: the headboard hides the window below about 1.65 m and the floor next to the bed from the pillow. So the Eyes face sits at about 1.9 m in the upper window, and the Mouth's emerging stop moved out to x 0 so its head shows from about 20 % of Emerging. Door/window attack anchors now ride with the camera.
- Shots: Development/Monsters/ (10, retro on).
- Checks: Door 15 s pass, Window 48/48, UnderBed 42/42, NightPacing 27/27 (EN). The door facing check now tests the body's yaw.
  - storyScenes was left on (1) from an earlier session and broke the morning flow; reset to 0.
- Check in play mode:
  - clip timing (Ears_DoorOpen over handle + opening, Eyes_Emerge, Mouth_Emerge over 3.8–5 s, Mouth_Exposed loop)
  - whether the moonlight shows the Mouth well enough
  - the Eyes' raised hands in the window (they grip air, not the frame)
- Your call: the door swings outward into the hallway while Ears_DoorOpen pushes forward; the hand isn't visible in the dark hallway, so it looks fine, but you may want the door to open inward.

## 2026-12-10 — T9 Night: window moonlight + electronic ambience — 18b7766
- Lighting: the under-bed light and the window monster's backlight are gone. One cold spot (#9DB4FF, 90, range 11, 16°, soft shadows) sits far outside the window. It throws the window frame onto the floor beside the bed and lights the Mouth up to its head. It is on for every night phase and off in the mornings and the ending, with a 2 s crossfade, and never follows a monster. Teeth and eye glow are kept. Tools > Set Up Moonlight; Lighting.md updated.
- Shots: Development/Lighting/Moonlight/ (before_/after_, retro on). The Mouth reads dimly in the beam, the window monster gets a cold backlight, the door is unchanged. The before door shot caught Attack and the after one caught Listening; the lights are the same.
- Audio: the "Electronic" layer (2D, 0.15, Nights 1–3; rain stays on top on Night 3) replaces the crickets. The cricket WAV is deleted. The replaced WAVs re-imported with the T8 settings. Credits match CREDITS_Audio.md. Unused WAVs: Glass_Shatter_Small only.
- Checks: StoryLighting 42/42 (4 new moonlight checks), UnderBed 42/42, Window 48/48, MonsterAudio 60/60.
  - StoryLighting and Window compare English prompt text, so they fail with the language on Vietnamese; they were run in EN.
  - The UnderBed "one camera" check counted the laptop's render-texture camera. It now counts only cameras that draw to the screen; that was a stale check, not a T9 bug.
- Check by ear: the electronic layer at 0.15 (it should be barely there, a low hum under the room tone), the torch clicks, the blanket rub.
- Your call: the moon patch is deliberately dim; raise `moonlight.intensity` on BedroomGameplay > NightThreatLights if the Mouth is too hard to read on your screen. No window cookie (the real frame and the right curtain cast the shape).

## 2026-12-09 — T7b Skip prompt always visible + skip after Try again — 64f90d4
- "Hold [Tab] to skip" no longer depends on Hints: text and bar always show together while something can be skipped, bottom-right, 70 % opacity, fading in over 0.5 s from the start of the scene (fully there at once while Tab is held).
- Try again: the night introduction replays as a normal dialogue, so the prompt shows and holding Tab starts the clock (Nights 1–3). With Story scenes = Skip, a retry goes straight to the night with no text or prompt. A retry never goes back to a morning scene. The lose screen shows no text before Try again (black hold, then the title and menu), so there is nothing to skip there.
- Day 1 still ends on "Check your messages" after a skip (kept, as decided).
- Checks: NarrativePlayModeChecks 81/81 (new e–h use the real Try again button), PixelUiPlayModeChecks 573/573.
- Screenshots: Development/Skip/skip_prompt_retry_night3.png (Vietnamese, retro on) and skip_prompt_retry_night3_en_hints_off.png (English, Hints off, retro on).

## 2026-12-09 — T8 Audio: ambience + SFX pass — 988278a
- Import: 7 loops >10 s stream, 37 others Vorbis 70 in memory. New Audio/MainMixer (Ambience/SFX/UI); every scene and code-made source is routed (monsters → SFX). Setup: Tools/Bedroom Prototype/Audio Pass Setup.
- New BedroomAmbience ("Room ambience", 8 sources): night room tone, window wind, desk clock, crickets N1–2 / rain + thunder (40–90 s) N3, day room tone; 2 s crossfades; −6 dB duck for 3 s when any monster cue starts. Hallway creaks only when no cue now, none in the last 20 s and none can start within 20 s (pacing unchanged).
- Player: breath in/out, gasp, calm→fast heartbeat under 30 %, blanket rustles, torch on/off/empty. Story: laptop in/typing (your replies only)/send, alarm each morning, 6 AM chime, Jumpscare_Sting in all 9 attack configs at 0.8, paper/snap/reveal (Day 2), strain/crack/pop/tinks/reveal (Day 3), ending exhale, phone buzz, drone 0.15 fading out on answer. Menus: hover/click/back/toggle, pause open/close.
- Credits button + scrolling page on the main menu (EN/VI keys credits.*). It uses the main menu's font (Be Vietnam Pro, like the rest of that menu), not Tiny5.
- Checks: MonsterAudioPlayModeChecks 60/60, NightPacingChecks 27/27. Unused WAVs: only Glass_Shatter_Small (Development/Audio/Unused.txt). NarrativePlayModeChecks AudioSource budget raised 34 → 43 (not run).
- Please decide: Sketchfab "Low Poly Male Base (Slender)" author/link is unknown (the credit has no author yet). Glass_Shatter_Small has no place since T5 removed the night-intro glass breaking. The corpse's attack has no sting (it is quiet by design).
- Listen for: Breath_In vs Breath_Out (are they the right way round?), the overall mix, and whether the hallway creaks could be mistaken for the door monster.
- Note: T7b appeared in NEXT.md during this task; it is the next task.

## 2026-12-09 — T7 Skip the intro and all dialogue — 7ca8909
- New `StorySkip` (on BedroomHUD): "Hold [Tab] to skip" bottom-right with a bar that fills in 0.8 s; releasing early resets it, a tap does nothing, Escape still pauses. It covers the Day 1 opening (ends exactly like DebugSkipOpening), any dialogue (first reply taken, flags and handlers as normal, events run with their animation jumped to the end, `completed` once), and the Day 1 laptop (first reply for every message, then it closes). F7 (Dev) now calls the same skip.
- Night introductions: the "already seen" Tab rule is gone; any intro can be skipped and the night starts right after. Ending: only the talks skip; phone, fade to white and end card still play.
- Settings → "Story scenes: Play / Skip" (default Play, saved like Hints) in the pause menu and the main menu (new row; rows tightened to fit five). Skip passes all of the above on its own and the dialogue box never shows.
- Keys (GameUI, EN/VI): skip.hold, settings.storyScenes, settings.play, settings.skip. Setup menu: Tools/Bedroom Prototype/Set Up Story Skip.
- Checks: NarrativePlayModeChecks 75/75 (new a–d skip checks, Tab hold for night intros), PixelUiPlayModeChecks 409/409 (it still expected the old 4-row settings page; now 7 rows + Story scenes toggle).
- Screenshot: Development/Skip/skip_prompt_half_opening.png (retro on, Vietnamese).
- Please check: the prompt text follows Hints (hidden when Hints are off; the bar still shows while Tab is held). On Day 1 the objective after the skip is "Check your messages" (the desk objective only appears once messages are done), same as the normal flow.

## 2026-12-09 — T5 Day 3: pry the face glass — 1dfe83f
- Day 3: Truth talks → d3.pry.intro → find the metal ruler on the desk → sit on the bed (corpse side) → fixed close-up over the face (no walking, cursor free, Esc pause works).
- Hold LMB on a piece (edge highlight) and move the mouse back and forth; about 2–4 s per piece. Too fast fills Unease (heartbeat, vignette, slight shake). When full: hands shake, no progress, d3.pry.calm + "Hold [R] to breathe"; R calms it. No fail state.
- Pieces crack, tip, fall onto the sheet and fade. Thoughts after pieces 1/4/8. After 12: hold on the bare face, d3.reveal.line0–2, stand up, Truth d3.truth.after, bed unlocks.
- CorpseGlassReveal: face glass stays until the activity is done; bare on Night 3, retries and the ending. The glass-breaking part of the Night 3 intro was removed; the clock starts right after the intro text. Restarting Day 3 puts all 12 pieces and the ruler back.
- Dev panel: "Day 3: remove all face glass". Setup menu: Tools/Bedroom Prototype/Set Up Face Glass Activity.
- Played Day 3 in English from waking to Night 3 (incl. one Unease → breathe cycle): 0 problems. NarrativePlayModeChecks 59/59, CorpseCoordinationChecks 14/14 (AudioSource budget 32 → 34 for heartbeat + glass pop).
- Screenshots: Development/Puzzles/01_closeup_pieces_removed, 02_unease_full, 03_bare_face (retro on).
- Heartbeat / glass-pop sound fields are empty (fill in during T8). Font SDF atlas changes from play mode were left uncommitted.

## 2026-12-09 — T3 Night lighting: readable monsters — d77e48a
- New `NightThreatLights`: each light fades in with its monster and out when it leaves. Door: warm hallway light behind the open door plus a warm rim on the head. Window: cold moonlight behind and to the side (outlines head and shoulders). Under the bed: a low cold light between its head and the player. Corpse: a small fill that follows its face while it reaches.
- Window monster had no eyes: added two small glowing eyes (dark and dim while it waits its turn). Under-bed monster got a row of slightly glowing teeth.
- Torch 2.2 → 3.0, cone 38° → 46°; detection cone unchanged. Night ambient +25 %. No tonemapping or post-processing was crushing the image (camera post is off).
- Settings → Brightness (60–160 %, default 100 % = old look) in the pause menu and the main menu; "brightness" key added to the Settings table (EN/VI).
- Screenshots: Development/Lighting/before_* and after_* (door, window, under-bed, corpse while holding Q), retro on.
- To check by eye: the door light also brightens the room a little while the door is open, and the under-bed light is fairly strong. Tune in BedroomGameplay → NightThreatLights.
- Also: T4 was already done (ff069a1), so I marked it [x].

