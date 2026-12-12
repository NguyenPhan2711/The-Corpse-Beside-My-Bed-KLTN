# Task queue for Claude Code

Type `next` in Claude Code to do the first task that isn't marked [x]. One task per `next`.
Claude (chat) adds new tasks at the bottom. Reports go to Docs/Tasks/REPORT.md.

---

## [x] T1 — Corpse thumbs + denser cracks, commit pending art
Skip if: a commit named "Corpse: thumbs + denser cracks; commit pending art" already exists.

CorpseGlass.fbx (thumbs now lie flat) and Corpse_GlassPalette_Cracked.png (denser cracks, same GUID) were updated outside Unity. Let them re-import, then take 2 screenshots from the bed camera, retro filter ON: Day 3 morning (thumbs) and a face-glass piece falling (cracks). Save to Development/Corpse/.
Commit everything still uncommitted (The Truth materials, Corpse_GlassRot, art files).
Commit: "Corpse: thumbs + denser cracks; commit pending art"
Done by Nguyên on 2026-12-08 (hash not recorded).

## [x] T2 — Torch: no drain while the window threat is waiting
Skip if: a commit named "Torch: no drain while window threat is waiting" already exists.

While the window monster is waiting its turn (blocked behind another threat), shining the torch at it does NOT drain the battery and does not count as repelling it. Normal drain and repel timing start only when the face is fully in the window (its real defend phase). Show the waiting face a little further back / dimmer so the player can read "not yet".
Add a case to NightPacingChecks: Night 3, under-bed attack overlapping the window, player lights the window early and keeps it on, the player must survive.
Run NightPacingChecks and DefenseOverlapChecks only.
Commit: "Torch: no drain while window threat is waiting"
Done by Nguyên on 2026-12-08 (hash not recorded).

## [x] T3 — Night lighting: readable monsters
Skip if: a commit named "Night lighting: readable monsters" already exists.

The monsters are too hard to see (teacher feedback). Keep the room dark, but make each threat readable from the bed camera while it is present. Lights only come on with the monster and fade out when it leaves.
1. Door (Ears): when the door opens, the hallway light behind it is brighter and warm, so the monster shows as a clear silhouette in the door gap, plus a faint warm rim light on its head and ears.
2. Window (Eyes): a cold moonlight behind the window backlights the monster; its eyes get a small emission so the face reads even before the torch. The torch beam is a bit stronger and wider.
3. Under the bed (Mouth): a low, cold point light at the bed edge fades in as it crawls out, enough to show the head and mouth; slight emission on the teeth.
4. Corpse (Night 3): check it is readable while holding Q; don't change it if it already is.
5. Global: check night ambient and post-processing (exposure/tonemapping, retro filter) are not crushing everything to black; raise the night ambient slightly if needed. Add a Brightness slider to Settings (saved, default = current look), with EN/VI text in the Settings table.
Verify: one screenshot per monster at its most visible moment from the bed camera, retro ON, before and after, in Development/Lighting/. No full check suites.
Commit: "Night lighting: readable monsters"
Done by Claude Code on 2026-12-09, commit d77e48a.

## [x] T4 — Day 2: torn drawing puzzle (+ remove Day 2/3 chats)
Skip if: a commit named "Day 2: torn drawing puzzle" already exists. Puzzles/Scripts/TornDrawing*.cs already exist on disk – if they are from an earlier partial run, finish and fix them instead of starting again.
Do prompt **P1** in Docs/ClaudeCode_Prompts_Puzzles.md exactly (including step 0, the chat cleanup).
Commit: "Day 2: torn drawing puzzle"
Skipped: commit ff069a1 "Day 2: torn drawing puzzle" already exists (done 2026-12-09, P1 including step 0).

## [x] T5 — Day 3: pry the face glass
Skip if: a commit named "Day 3: pry the face glass" already exists.
Note: the ending (T6) is already in. After the face glass comes off in Day 3, check that Night 3 and the ending still work with the face already bare (CorpseGlassReveal must not try to remove face glass again; the ending still hides the whole corpse root). Run NarrativePlayModeChecks.
Do prompt **P2** in Docs/ClaudeCode_Prompts_Puzzles.md exactly.
Commit: "Day 3: pry the face glass"
Done: commit 1dfe83f (2026-12-09).

## [x] T6 — The ending
Do **Prompt C** in Docs/ClaudeCode_Prompts_UI_Dialogue_Ending.md exactly. Note: since T5, the corpse face is already bare from Day 3 onward.
Commit: "Ending"
Done by Nguyên on 2026-12-08, BEFORE T4/T5 (Prompt C was run first). T5 must keep the ending working (see the note in T5).

## [x] T7 — Skip the intro and all dialogue
Skip if: a commit named "Skip: intro and dialogue" already exists.

Nguyên wants to skip the whole intro and every dialogue: for demos to the teacher, for replays, and for testing. Make it a normal player feature, not Dev-only.

1. **Hold [Tab] to skip.** Whenever the Day 1 opening (MorningOpeningController), any DialogueSequence (thoughts, The Truth's talks, night introductions, ending talks) or the Day 1 laptop chat is running, show a small pixel prompt in the bottom-right corner: "Hold [Tab] to skip" / "Giữ [Tab] để bỏ qua" (GameUI table). Fill a thin bar under it over 0.8 s while Tab is held; releasing early resets it. Escape still pauses. A quick tap does nothing, so nobody skips by accident.
   - Opening: jump to the end state exactly like DebugSkipOpening does now (player standing, objective shown, ambience at its normal level), without needing Dev mode.
   - Dialogue: finish the whole sequence at once. Every line with a choice takes its **first** choice (set its flag, call choiceHandler as normal). Every eventId still runs its effect, but jump to the end state instead of playing the animation (glass.fracture / glass.reveal: corpse ends in the same state as after watching). Then call `completed` as usual.
   - Laptop chat (Day 1): send the first reply option for every remaining message instantly. Story values (e.g. D1_MOM) must come out as if the player had picked them. Close the laptop.
   - Night introduction: replace the "already seen" Tab rule. Skipping is now always allowed, and the night starts straight after.
   - Ending: skipping a talk only skips its lines. The phone call, fade to white and end card still play, and the end card can't be skipped.
2. **Settings → "Story scenes: Play / Skip"** (GameUI/Settings tables EN+VI, saved like Hints, default Play). When set to Skip, everything in step 1 is skipped automatically. The player still sees the 6 AM screen, the night start and the end card.
3. Keep F7 (Dev) working. It can just call the new skip.
4. Tests: add to NarrativePlayModeChecks: (a) skip the opening → same state as DebugSkipOpening; (b) skip a dialogue with choices → first-choice flags are set, completed is called once; (c) skip the Day 1 laptop chat → story values set, laptop closed; (d) Story scenes = Skip → Day 1 morning reaches "Go to the desk" with no dialogue panel shown. Run NarrativePlayModeChecks and PixelUiPlayModeChecks only.
5. One screenshot of the skip prompt half-filled during the opening, retro ON, saved to Development/Skip/.
Commit: "Skip: intro and dialogue"
Done: commit 7ca8909 (2026-12-09).

## [x] T7b — Skip prompt always visible + skip after Try again
Skip if: a commit named "Skip: always visible, retry" already exists.

Answers to the two questions in the T7 report:
1. **"Hold [Tab] to skip" must ALWAYS show while a skippable scene runs. It must not depend on Hints.** Nguyên needs it visible in the thesis presentation, and new players won't know about Tab otherwise. Remove the Hints check from StorySkip; the text and bar show together. Keep it small and quiet: bottom-right, ~70 % opacity, fading in 0.5 s after the scene starts, so it doesn't fight the dialogue box.
2. **Day 1 ends on "Check your messages" after the skip. Keep it.** It's the same as the normal flow. The laptop chat can itself be skipped with Tab.
3. **Try again must offer the skip.** After losing a night and pressing Try again, everything that replays before the clock starts (night introduction text, the Night 3 intro, any morning scene a retry goes back to) shows the prompt and can be held through. With Story scenes = Skip, a retry goes straight to the night. Also check the lose screen itself: if it plays any text before the Try again button, Tab skips it too.
4. Tests: add to NarrativePlayModeChecks:
   - (e) Hints off → the prompt text is visible during the Day 1 opening.
   - (f) Lose Night 1 → Try again → the prompt shows during the night intro, and holding Tab starts the night.
   - (g) Same as (f) on Night 3.
   - (h) Story scenes = Skip → Try again → the clock starts with no intro text shown.
   Run NarrativePlayModeChecks and PixelUiPlayModeChecks only.
5. Screenshot for the thesis: Development/Skip/skip_prompt_retry_night3.png (retro on, Vietnamese), plus one in English with Hints off.
Commit: "Skip: always visible, retry"
Done: commit 64f90d4 (2026-12-09).

## [x] T8 — Audio: ambience + SFX pass
Skip if: a commit named "Audio: ambience + SFX pass" already exists.

44 new WAVs are in Assets/BedroomPrototype/Audios/{Ambience,Player,Story,UI}/. CREDITS_Audio.md next to them says what each one is for. Don't edit the WAV files or the existing monster audio assignments.

1. **Import settings:** all are mono. Loops longer than 10 s: Load Type Streaming. Everything else: Compressed In Memory, Vorbis quality 70. Set "Loop" only on the files named *_Loop on the AudioSource, not the importer.
2. **Mixer:** if there's no AudioMixer, create Audio/MainMixer with groups Ambience, SFX, UI, under Master. Route the new sources to them, and the existing monster sources to SFX. When any monster warning cue starts, duck Ambience by 6 dB for 3 s (a snapshot or a simple script).
3. **Ambience (new BedroomAmbience component, settings per day/phase in the Inspector):**
   - **Night (all):**
     - Amb_RoomTone_Night_Loop, 2D, 0.35.
     - Amb_Wind_Outside_Loop, 3D at the window, 0.2.
     - Amb_ClockTick_Loop, 3D at the wall clock (or the desk if there is no clock), 0.12.
   - **Night 1–2:** Amb_Crickets_Night_Loop, 3D at the window, 0.12.
   - **Night 3:** Amb_Rain_Window_Loop at the window, 0.3, instead of crickets. Amb_Thunder_Far at a random 40–90 s, 0.4.
   - **Random house creaks at night:** Amb_FloorCreak_01 / Amb_DoorCreak_Far from the hallway, 0.25, every 45–120 s.
     - Never within 20 s of any monster cue, and never while a door threat is active, so the player never mistakes them for the Ears monster.
   - **Mornings:**
     - Amb_RoomTone_Day_Loop, 2D, 0.3.
     - MorningOpeningController.morningAmbienceClip = Amb_Morning_Outside_Loop.
     - Amb_ClockTick_Loop as at night.
   - **Crossfades:** 2 s between morning and night.
4. **Player:**
   - **HoldBreathController / BreathFeedback:**
     - Breath_In when holding starts.
     - Heartbeat_Calm_Loop while holding, switching to Heartbeat_Fast_Loop under 30 % breath.
     - Breath_Out on release.
     - Breath_Gasp when breath runs out.
     - Use the existing player breathing/gasp sources and hooks the monster-audio README lists as missing.
   - **BlanketController:** Blanket_Rustle_Up / Blanket_Rustle_Down.
   - **NightFlashlightController:** Torch_On / Torch_Off. Torch_Empty when pressed with no battery (the README's "depleted-flashlight sound").
5. **Story:**
   - **LaptopChatUI:**
     - Laptop_Message_In for each incoming message.
     - Laptop_Typing_Loop while the player's reply "types".
     - Laptop_Message_Send on send.
   - **Mornings:** Alarm_Clock_Morning when each morning's eyes open (Day 1: after the black screen, quietly, 0.5).
   - **6 AM:** Chime_6AM on the 6 AM survived screen.
   - **Attacks:** Jumpscare_Sting on every attack / game-over screen. Assign it as the attack clip in the door, window and under-bed configs where attack is empty, volume 0.8.
   - **Day 2 puzzle (if T4 is in):**
     - Paper_PickUp when a piece is picked up.
     - Paper_Place when it's put down.
     - Puzzle_Snap when it locks in.
     - Truth_Reveal_Sting when the drawing is complete.
   - **Day 3 pry (if T5 is in):**
     - Glass_Pry_Strain looped with fades while prying.
     - Glass_Crack at 50 %.
     - Glass_Pop when a piece comes free.
     - Glass_Tink_01/02 as pieces land.
     - Truth_Reveal_Sting when the face is bare.
   - **CorpseGlassReveal:** Glass_Shatter_Small when glass falls during the night intros.
   - **Ending:**
     - EndingController.exhaleClip = Breath_Out.
     - EndingPhone ringing = Phone_Buzz, looped.
     - Ending_Drone_Loop under the talk with The Truth at 0.15, fading out at the call.
6. **UI:** pixel menu buttons get UI_Hover / UI_Click, Back buttons UI_Back, toggles UI_Toggle, pause open/close UI_Pause_Open / UI_Pause_Close.
7. **Credits:** several sounds are CC-BY and need credit. If the main menu has a Credits page, add the lines from the "Credit lines" section of CREDITS_Audio.md. If it doesn't, add a "Credits" button to the main menu with a scrolling pixel page: game by Phan Trung Nguyên, advisor ThS. Nguyễn Minh Đức, Duy Tân University, then the audio lines, then the 3D/font credits from the thesis refs (MB-Lab, Sketchfab base model, Tiny5). EN/VI headings.
8. **Verify:**
   - Add an Editor check that lists any WAV in Audios/{Ambience,Player,Story,UI} that is referenced nowhere, and save it to Development/Audio/Unused.txt. Glass_Tink_02 and Amb_DoorCreak_Far may stay unused.
   - Run MonsterAudioPlayModeChecks and NightPacingChecks only. You can't listen, so list in the report what Nguyên should check by ear: Breath_In vs Breath_Out (the in/out guess was made from the spectrum), the overall mix, and whether the house creaks sound like a monster.

Commit: "Audio: ambience + SFX pass"
Done: commit 988278a (2026-12-09).

## [x] T9 — Night: window moonlight + electronic ambience
Skip if: a commit named "Night: window moonlight + electronic ambience" already exists.

Nguyên's notes after playing (2026-12-09). The audio files are already done (Claude chat). This task is wiring and lighting.

1. **Replaced WAVs (same names, same GUIDs, nothing to rewire):** Player/Torch_On, Torch_Off, Torch_Empty (now real mechanical clicks), Player/Blanket_Rustle_Up, Blanket_Rustle_Down (softer fabric rub, ~8 dB quieter), Ambience/Amb_Morning_Outside_Loop (no birds now, far traffic + breeze). Let them re-import. Keep the T8 import settings (Morning_Outside is > 10 s, so Streaming).
2. **Night ambience: electronic instead of crickets.**
   - New file: Audios/Ambience/Amb_Electronic_Night_Loop.wav (61 s, mono). Import as Streaming.
   - In BedroomAmbience, replace the crickets layer with it: name "Electronic", 2D, volume 0.15, on Night 1, 2 AND 3 (Night 3 keeps the rain on top).
   - Delete Amb_Crickets_Night_Loop.wav (+ .meta) and anything that still points at it.
   - Credits page: make the audio lines match the "Credit lines" section of CREDITS_Audio.md (already updated: crickets and forest1 lines removed, "Computer Mouse Clicks" by YOH added).
   - Re-run the unused-WAV check (Development/Audio/Unused.txt).
3. **Lighting: one light outside the window instead of the under-bed light.**
   - Remove the under-bed bed-edge light: the `bedEdge` glow in NightThreatLights, its Light object, and the bedHead / bedLightHeight / bedLightTowardPlayer fields. Keep the teeth emission.
   - Add ONE permanent night light outside the window, cold blue-white moonlight (about #9DB4FF). Use a Spot light, or reuse the existing windowMoon light object.
     - Aim it down through the window so it falls as a window-shaped patch on the floor beside the bed. That patch must cover the spot where the under-bed monster crawls out on the player's side.
     - It also lights the window monster's face from behind or the side.
     - If the bed blocks the patch, move or aim the light until the Mouth's head and mouth are lit when FullyExposed.
     - Soft shadows on, so the window frame casts its shape. A window-frame cookie is a nice extra if easy.
   - It is on for every night phase (intro, gameplay, won, lost) and off in mornings, crossfading with the 2 s ambience crossfade. It does NOT fade with any monster, so remove the windowMoon on/off logic.
   - Brightness: the empty room must stay dark and moody, with just a dim cold patch. Start low and raise it only until the Mouth reads in the patch.
   - Don't touch the door hallway light, the door rim light or the corpse face light.
   - Update Gameplay/Lighting.md to match.
4. **Verify:**
   - Screenshots from the bed camera, retro ON, before and after, in Development/Lighting/Moonlight/:
     - Night 1 empty room
     - window monster in the window
     - under-bed monster FullyExposed
     - door monster in the door (should be unchanged)
   - Fix any checks that referenced bedEdge or windowMoon. Run StoryLightingPlayModeChecks, UnderBedPlayModeChecks, WindowPlayModeChecks and MonsterAudioPlayModeChecks only.
   - You can't listen, so list in the report what Nguyên should check by ear: the electronic layer level at 0.15 (it should be barely there, a low hum under the room tone), torch clicks, blanket rub.
Commit: "Night: window moonlight + electronic ambience"
Done: commit 18b7766 (2026-12-10).

## [x] T10 — Monsters: real models + animations (d75f928)
Skip if: a commit named "Monsters: real models + animations" already exists. Do T9 first (the window moonlight is what lights the under-bed monster now).

The three placeholder monsters (DoorMonsterVisual, WindowMonsterVisual, UnderBedMonsterVisual) get replaced by the real rigged models. Claude chat already exported them from Blender. Nguyên approved every animation from preview GIFs in Art/Monsters/AnimPreview/Final/ (same names as the clips below).

**Files (already in the project):**
- Assets/BedroomPrototype/Characters/Monsters/Monster_Ears.fbx (door), Monster_Eyes.fbx (window), Monster_Mouth.fbx (under the bed).
- Textures sit in the Monster_*.fbm folders next to them. Move them into Characters/Monsters/Textures/ with AssetDatabase.MoveAsset, then delete the empty .fbm folders.
- Source files are Art/Monsters/Monster_*.blend. Don't edit them.

The FBX files were exported in metres with the character facing +Z. Takes are named "Ears_Rig|Ears_Listen" etc. Every clip is 24 fps, keyed on every frame, and pose-to-pose on purpose (holds, then 2–3-frame snaps).

**1. Import**
- Rig: **Generic** (not Humanoid, so the snaps and finger curls stay exact). Avatar: Create From This Model, root = the rig's root bone.
- Animation compression: **Off**. Keyframe reduction smooths the snaps away.
- Rename the clips to drop the "X_Rig|" prefix.
- Loop Time ON only for Ears_Listen, Eyes_Stare and Mouth_Exposed. All the others play once and hold their last frame.
- Materials: one per material slot: EarsBodySkin, EarSkin, EyesBodySkin, EyeBall, EyeLid, MouthSkin, MouthCavity, Teeth.
  - Use the same shader and settings as the current placeholder monster materials, so they match the PS1/retro look. Base color from the *_BaseColor_v2 textures. Ignore the roughness/specular maps and set a low smoothness instead.
  - Keep the T3 emission: a small glow on EyeBall, and on Teeth.

**2. Clips → encounter states.** Add one small reusable component (e.g. MonsterAnimation) with an Animator. It cross-fades to a named clip in 0.06 s and can stretch a clip to a given duration with animator.speed. Each encounter script calls it on state change:

| Monster | State | Clip (frames @24) | Length |
|---|---|---|---|
| Door / Ears | DoorOpening | Ears_DoorOpen (60 f) | stretch to handleDuration + openingDuration (2.5 s now) |
| | Listening | Ears_Listen (96 f loop) | normal |
| | Retreat | keep Ears_Listen playing | |
| | Attack | Ears_Attack (18 f) | stretch to attackDuration (0.7) |
| Window / Eyes | HeadEmerging (incl. the waiting/lean-in pose) | Eyes_Emerge (48 f) | stretch to that state's duration |
| | AttackWarning | Eyes_Stare (72 f loop) | normal |
| | Retreat (repelled by the torch) | Eyes_Flinch (36 f) | stretch to retreatDuration (1.5) |
| | Attack | Eyes_Attack (15 f) | stretch to attackDuration (0.6) |
| Under bed / Mouth | Emerging | Mouth_Emerge (120 f) | stretch to emergingDuration of the current night's config |
| | FullyExposed, PlayerHiding | Mouth_Exposed (72 f loop) | normal |
| | Retreat | Mouth_Retreat (48 f) | stretch to retreatDuration |
| | Attack | Mouth_Attack (24 f, lunge + chomp) | see below |

The monster is hidden in all other states, as now.

**3. Remove the old code poses that fight the clips**
- **DoorMonsterEncounter.FacePlayer:** stop rotating the head bone. Instead turn the whole visual root (yaw only) toward the bed camera, so the head motion in the clips plays as authored.
- **WindowMonsterEncounter.LateUpdate:** remove the upperChest +35° override and any head-bone override. The clips have the lean.
- **UnderBedMonsterAI:**
  - Remove the localScale squash in AnimateEmergence, AnimateRetreat and HideVisual. Scale stays 1.
  - Remove the head-turn override in LateUpdate.
  - Keep the position slide (hidden → emerging → exposed). Mouth_Emerge animates in place, so the slide is what brings it out from under the bed.
- **`head` references** (audio positions, the window torch faceTarget collider, the corpse lights etc.) must point at the new models' head bones. The faceTarget must still sit on the Eyes face so the torch check works.

**4. Under-bed chomp**
- Mouth_Attack moves the body itself: the pelvis lunges about 1 m forward and 0.6 m up toward the player. So during Attack, do NOT also lerp visualRoot toward attackPosition.
- Instead, at attack start, snap the root's yaw to face the bed camera and offset it so that at frame 11 (the bite, 0.46 s) the mouth is about 0.4 m in front of the camera, filling the screen.
- Set UnderBedNight1–3 attackDuration to **0.75 s** and call LoseNight at the end. The player sees the open jaws, the bite and the head shake (frames 11–17), and the lose screen cuts in as it starts to rip back.
- Jumpscare_Sting still plays at Fail as now.

**5. Placement and scale.** Match each new model to where its placeholder stood. Same anchors, about the same height, unless the real model obviously needs different numbers:
- Ears' hand on the door edge during Ears_DoorOpen.
- Eyes gripping the window frame and looking in.
- Mouth crawling out at the bed edge.

Keep the placeholder prefabs on disk but out of the scene.

**6. Verify**
- Screenshots from the bed camera, retro ON, in Development/Monsters/:
  - door: opening and listening
  - window: emerging and staring
  - window: waiting dimmed (T2)
  - under bed: emerging and exposed
  - under bed: chomp at frame 11
  - one attack per monster
- Make the screenshot list cover anything that looks wrong: a T-pose, wrong facing, clipping through the door/window/bed, floating, or a clip snapping back to frame 1 at the end.
- Run DoorPlayModeChecks, WindowPlayModeChecks, UnderBedPlayModeChecks and NightPacingChecks only. Fix any check that relied on the scale squash or the head overrides.
- In the report, list what Nguyên should check in play mode: timing feel of each clip in the game, and whether the moonlight shows the Mouth well enough.

Commit: "Monsters: real models + animations"

## [x] T11 — Export the room for Blender (b2fa5a2)
Skip if: a commit named "Export room for Blender" already exists.

Claude chat will re-animate the window and under-bed monsters inside the real room, so it needs the room geometry, the camera and every monster anchor in Blender. This task writes files only. No gameplay changes.

Add **Tools > Bedroom Prototype > Export Room For Blender**. It writes to `Art/Environment/BedroomExport/`, outside Assets:

1. **`Bedroom_Static.obj` + `.mtl`**
   - Contents: every visible MeshRenderer of the night bedroom: room, bed, headboard, blanket, pillow, corpse (night pose; bake skinned meshes with BakeMesh), window frame and window panel (closed), door and door trim (closed), curtains, desk, chair, props, and the hallway.
   - Leave out: monsters, the player body, UI, particles and lights.
   - Write one OBJ object (`o`) per GameObject, named by its hierarchy path. Materials: `Kd` = base color, plus `map_Kd` = absolute path of the base texture if it has one.
   - **Write the vertices already in Blender coordinates:** `bx = -ux, by = -uz, bz = uy` (metres). This mirrors one axis, so also **reverse every triangle's winding**. Normals use the same mapping.
2. **`Bedroom_Refs.obj`:** each placed monster baked at its main pose, as reference objects (same coordinate rule, same winding rule), so Claude can check the conversion lines up:
   - `REF_Ears_Listening` (in the doorway)
   - `REF_Eyes_Stare` (at headPosition)
   - `REF_Mouth_Exposed` (at exposedPosition)
   - Use BakeMesh of the real models in those states, or the bind pose at that anchor if a state is hard to reach in edit mode.
3. **`Bedroom_Anchors.json`.** For each Transform below, write:
   - name and hierarchy path
   - Unity position, rotation (quaternion xyzw) and lossyScale
   - converted Blender position, forward (Unity +Z) and up (Unity +Y), using the same mapping as above

   The Transforms:
   - **Bed camera:** the camera the player sees through while lying in bed. Also write FOV (vertical), near and far clip, and the game's render aspect. Do the same for the camera pose while hiding under the blanket, if it differs.
   - **DoorMonsterEncounter:** hinge, handle, visual, head, distantAnchor, outsideAnchor, doorwayAnchor, attackAnchor. Also the door's opening angle and the sign of its swing.
   - **WindowMonsterEncounter:** visual, head, upperChest (if still used), hiddenPosition, approachPosition, headPosition, attackPosition, retreatPosition, the window panel hinge, openingAngle, and the faceTarget collider's bounds.
   - **UnderBedMonsterAI:** visualRoot, head, hiddenPosition, emergingPosition, exposedPosition, attackPosition.
   - **Each monster model instance under its visual root:** local position, rotation and scale. The FBX scale factor too.
   - **Lights:** the moonlight and torch transforms.
4. **`ReadMe.txt`:** the coordinate rule and the Unity version. List anything you had to skip.
5. Screenshots from the bed camera, retro OFF, in Development/Export/: one empty room, plus one per monster at the state above. Claude will match these against Blender renders.

Commit: "Export room for Blender"

## [x] T12 — Snappier door + window, short breath, light intensity slider (a4df906)
Skip if: a commit named "Snappy door/window, breath, light slider" already exists.

Nguyên's notes after playing T10.

**1. Door: opens INWARD now, and hard.** Decided (the question from the T10 report): the door swings into the bedroom, which matches Ears pushing forward.
- If the inward swing hits furniture or hides the monster from the bed camera, swap the hinge side.
- Keep Ears in the doorway.

Motion, all with hard ease-outs, no SmoothStep:
- **Handle:** turns in 0.12 s with a small wiggle.
- **Crack:** the door jolts open about 8° and stops dead, timed with Ears_DoorOpen frame 13 (the hand grabs the edge).
- **Hold:** it stays there with a slight tremble.
- **Bang:** at Ears_DoorOpen frame 29 (1.2 s into the 2.5 s opening), it is thrown to full open in about 0.18 s (expo-out). It overshoots about 6° past the stop and bounces back twice, decaying over about 0.35 s.
- **Retreat / closing:** it slams shut in about 0.15 s, rebounds about 2°, then settles.
- **Sound:**
  - the existing creak on the crack
  - a heavy thud on the bang and on the slam: the single loudest hit cut from AgressiveKnocking.mp3 and pitched down about 0.8, as a new clip Story/Door_Bang.wav
  - Add Door_Bang to CREDITS_Audio.md with the same source as the knocking.
- The listening and attack timings must not change.

**2. Window: same feel.**
- **Opening by the monster:** after the latch rattle, the panel is thrown open in about 0.2 s, overshoots and bounces off its stop. Time the throw with Eyes_Emerge so it lands just before the hands appear.
- **Closing by the player:** a hard slam (about 0.15 s), a small rebound, then a latch click (UI_Toggle at 0.5 volume, or the existing latch sound if there is one).
- Remove the SmoothStep in BedroomWindowPanel.SetOpenAmount for these motions. Keep the knocking rattle as it is.

**3. Hold breath sound.**
- Breath_In.wav (0.62 s) and Breath_Out.wav (0.71 s) were replaced with short versions (same names and GUIDs). Let them re-import.
- **In code, no overlap:**
  - BreathFeedback plays inhale/exhale on ONE dedicated AudioSource, not PlayOneShot.
  - Starting either sound stops the other with a 0.04 s fade.
  - If R is pressed again within 0.15 s of the last breath sound, play nothing.
  - The gasp may still interrupt.
- Test by spamming R: never more than one breath sound at a time.

**4. Settings → "Light intensity" slider.** This is separate from Brightness, which is a camera exposure.
- Range 50–200 %, default 100 % (= today's look), saved like Brightness, in the pause menu and the main menu.
- It is a global multiplier on every scene light (moonlight, torch, hallway/rim lights, morning sun and lamps) and on ambient intensity.
- Apply it on top of the values the scripts set every frame (NightThreatLights, TimeOfDayLightingController, NightFlashlightController…). Don't scale once at start, or fades will undo it.
- The torch detection cone/range stays the same (gameplay must not change).
- Keys (GameUI EN/VI): settings.lightIntensity = "Light intensity" / "Cường độ ánh sáng".
- Check that the rows still fit (PixelUiPlayModeChecks).

**Verify**
- GIFs or frame strips of the door open/close and window open/close from the bed camera, retro ON, in Development/Feel/.
- Screenshots at Light intensity 50 % and 200 % on Night 1.
- Run DoorPlayModeChecks, WindowPlayModeChecks, PixelUiPlayModeChecks and MonsterAudioPlayModeChecks only.

Commit: "Snappy door/window, breath, light slider"

## [x] T13 — Window + under-bed monsters: new in-room animations (335e7d2)
Skip if: a commit named "Monsters: in-room clips for window + under bed" already exists. Do T12 first.

**Why:** Nguyên's notes on T10:
- the window monster didn't face him while staring, and should cling to the ledge with its face closer
- the under-bed monster just rotated its whole model to face him

**What changed:** Claude chat re-animated both monsters inside the room exported in T11, previewed through the bed camera.
- Monster_Eyes.fbx and Monster_Mouth.fbx in Characters/Monsters/ were re-exported (same files, same GUIDs).
- Previews are in Art/Monsters/AnimPreview/Final_v2/ (GIFs: player view + side view).
- Sources: Art/Monsters/Monster_Eyes.blend and Monster_Mouth.blend. The room is linked from Art/Environment/Bedroom_Env.blend.

**The key rule:** the clips now contain ALL the movement (climbing, crawling, turning, lunging), authored relative to one fixed anchor per monster.
- The visual root must sit exactly on that anchor and never move or rotate in any state.
- Remove every position/rotation lerp of the visual root for these two monsters, and the T10 "snap to face the camera" at attack start.

**Anchors (Unity world):**
- **Window (Eyes):** position (0, 0, 3.2), rotation (0, 180, 0), scale 1. Outside, under the window, facing into the room.
  - Add it as a new Transform "clipAnchor" on WindowMonsterEncounter.
  - Keep hiddenPosition etc. only if other code needs them.
- **Under bed (Mouth):** exactly the existing `hiddenPosition` (Unity (-1.0, 0.03, -0.55), the same rotation it has now).

**1. Import (keep the T10 settings: Generic, compression Off, prefix stripped)**
- Eyes clips: Eyes_Emerge (36 f), **Eyes_LeanIn (14 f, new)**, Eyes_Stare (72 f, loop), Eyes_Flinch (36 f), Eyes_Attack (15 f).
- Mouth clips: Mouth_Emerge (120 f), Mouth_Exposed (72 f, loop), Mouth_Retreat (48 f), Mouth_Attack (24 f).
- The pelvis now carries large translations. Check that the Generic avatar's root node does not swallow them as root motion. Root node = the rig's `root` bone (it stays still in every clip) or None; Apply Root Motion OFF.

**2. Window states → clips**
- Hidden until the panel is fully open. Eyes_Emerge frame 1 is crouched below the sill and out of sight, so the visual can already be active at frame 1.
- **HeadEmerging:**
  - Play Eyes_Emerge, stretched to that state's duration. The hands slap the sill, it pulls up and peeks.
  - If it has to wait its turn (T2), hold the last frame (peeking), still dimmed as now.
- **Lean-in:** play Eyes_LeanIn, stretched to waitingLeanInSeconds, even when there is no wait. It climbs onto the sill and crouches in the window frame, gripping the inner ledge with its face toward the bed, about 1.25 m from the camera.
- **AttackWarning:** Eyes_Stare loop. Head tilts and a jab toward the player. The reaction timer starts when LeanIn ends, as before.
- **Retreat (torch):** Eyes_Flinch, stretched to retreatDuration. It recoils from the light, then slips off the ledge and drops out of sight.
- **Attack:** Eyes_Attack, stretched to attackDuration. It pounces from the sill at the camera, ending about 0.4 m away.
- **Check by numbers:** at Stare frame 1, the head bone should be within 10 cm of Unity (-0.24, 1.35, 2.06).
- The torch faceTarget still rides on the head bone. Make sure the defend check works at the new face position (WindowPlayModeChecks).

**3. Under-bed states → clips**
- **Emerging:** Mouth_Emerge, stretched to emergingDuration. The sequence:
  - a hand reaches out from under the bed on the player's side
  - it belly-crawls out
  - it turns toward the player while crawling toward the head of the bed
  - it rises with both hands on the mattress edge and peers over at the player
  - The head is first visible from the bed at about 45 % of the clip.
- **FullyExposed / PlayerHiding:** Mouth_Exposed loop. The head stays turned to the camera, with snappy tilts, the jaw working and a jab.
- **Retreat:** Mouth_Retreat, stretched to retreatDuration. It drops and scrambles back under the bed.
- **Attack:** Mouth_Attack at normal speed, attackDuration stays 0.75 s.
  - It lunges onto the mattress with its jaws wide in the player's face; the bite is at frame 11 = 0.458 s, then the head shakes.
  - Delete the T10 bite-offset snapping (biteMouthOffset / biteDistance); the clip already lands the mouth about 0.45 m from the camera.
- **Check by numbers:** at Exposed frame 1, the head bone should be within 10 cm of Unity (-0.10, 0.66, 0.44). That is beside the bed, next to the pillow end, much closer than before.
- **Moonlight:** the end spot moved toward the head of the bed. If the T9 moonlight beam no longer reaches the Mouth's face there, re-aim the moonlight (keep the window-frame shadow on the floor). Don't add a new light.

**4. Verify**
- Screenshots in Development/Monsters/v2/, retro ON:
  - window: at Emerge end, at Stare, and Attack frame 8
  - under bed: at 60 % of Emerging, at Exposed, and Attack frame 11
  - Take them from the bed camera turned toward the monster, as in the T11 export shots.
- Compare them with the GIFs in Final_v2. The poses should match; nothing should float, sink into the floor/bed, or pass through the wall or window frame.
- Run WindowPlayModeChecks, UnderBedPlayModeChecks and NightPacingChecks only. Fix any check that relied on the root moving.
- In the report, list what Nguyên should check in play mode: the creep factor of the window perch and the under-bed peek, the timing of the Emerge stretch, and whether the moonlight shows the Mouth.

**5. Small extras**
- Story/Door_Bang.wav was replaced in place (same name and GUID) with a CC0 door bang. CREDITS_Audio.md already credits aroth4 and E-Audio.
- Add those two credit lines to the in-game Credits page.
- MainDoorMonster/*.mp3 (knocking, walking, door open) and the other monster mp3s still have no source recorded. List them in the report as "needs a source from Nguyên".

Commit: "Monsters: in-room clips for window + under bed"

## [x] T14 — Out of bed: exposure timer + instant loss when a monster appears (69c43c7)
Skip if: a commit named "Out of bed: exposure timer, instant loss" already exists.

**Why:** Nguyên's decision (2026-12-10, replaces the earlier 5 s idea). The knocks/footsteps and the scratching already give plenty of warning. So if the player is still out of bed when the monster actually APPEARS, they lose at once.

**1. Instant loss**
- **Appear moment:**
  - Door: the moment the door starts opening (DoorOpening begins, the handle turn included).
  - Under bed: the moment Emerging begins.
- If the player is OutOfBed or GettingOutOfBed at that moment: Fail at once. Use the normal fail path, with the jumpscare and Jumpscare_Sting.
  - Door: Ears_Attack from the doorway.
  - Under bed: skip the crawl and go straight to the lose screen, or play Mouth_Attack if it reads well from a standing camera. Pick whichever looks right in a screenshot.
- ReturningToBed counts as in bed (fair to a player who made it to the bed in time).
- **Remove the out-of-bed defence grace:**
  - outOfBedAttackGrace is no longer used for "player not in bed". Delete the field and the DeferBedAttack branches, or set it to 0.
  - returnedDefenseGrace (1.5 s) stays: it only applies when the player is back in bed.
- While out of bed, the knocking and scratching stages run normally. That is the player's warning to get back.
- **Hint:** if Hints are on, show a cue line when a door/under-bed warning stage starts while the player is standing: key cue.getBackToBed = "Get back in bed!" / "Quay lại giường!".

**2. Exposure timer** (unchanged from the earlier plan)
- Count the seconds OutOfBed during NightGameplay. Reset on returning to bed and after each forced start.
- outOfBedWarnAt = **12 s**:
  - floor creak (Amb_FloorCreak_01) from under/behind the bed
  - a quiet whispered breath (Breath_Out, pitch about 0.7, 3D at the bed)
  - with Hints on, the cue cue.outOfBedWarn = "You shouldn't be out of bed." / "Không nên rời khỏi giường."
- outOfBedForceAfter = **18 s**:
  - Force-start the door or the under-bed monster, picked at random by the night's schedule weights. Ignore the pacing cooldown, but never start while another threat is active (wait for it to end).
  - It runs its normal warning stage, so the player can still get back before it appears.
  - Log it as forced ("out of bed").
- The window monster and the corpse still never start while standing.

**3. Checks:** add to NightPacingChecks, or a new OutOfBedChecks run alongside it.
- Warning cue at 12 s, forced door/under-bed start at 18 s (± one frame).
- Returning at 17 s resets the timer.
- Nothing is forced while a threat is active.
- Window and corpse are still cancelled while standing.
- **Door:**
  - Standing when DoorOpening begins = immediate fail.
  - Back in bed during the knocking = no fail; the normal listening defence works.
- **Under bed:**
  - Standing when Emerging begins = immediate fail.
  - Back in bed during the scratching = normal encounter.
- ReturningToBed at the appear moment = no fail.
- Run NightPacingChecks (+ OutOfBedChecks), DoorPlayModeChecks, UnderBedPlayModeChecks, WindowPlayModeChecks and SilentSchedulingPlayModeChecks only.

**4. Docs:** list the new rules and numbers in the report for the thesis.

Commit: "Out of bed: exposure timer, instant loss"

## [x] T15 — Door slam sound + dev "Skip night" (803c29a)
Skip if: a commit named "Door slam + dev skip night" already exists.

**1. Door slam sound**
- New file: Audios/Story/Door_Slam.wav (0.9 s, CC0, already in CREDITS_Audio.md). It's the door slammed shut: air push, thud, latch click, frame rattle.
- Play it, 3D at the door, every time the door SLAMS shut: the door monster's retreat close, and any other scripted night close.
  - Time it to the frame the door hits the frame (the end of the 0.15 s slam), not the start.
  - Door_Bang stays on the door being thrown OPEN.
- Add Door_Slam to the in-game Credits lines if the credits list per file.

**2. Dev mode: Skip night** (only when DevMode.Enabled, which already means editor/development builds only)
- **F7 = Skip night.**
  - During NightGameplay: ends the night as a win exactly as if the clock reached 6 AM. Monsters stop and hide, the "night survived" screen shows, and the next morning follows the normal path.
  - During NightIntroduction: skip the intro, then do the same.
  - Does nothing in other phases.
- **Buttons in the F6 Narrative debug panel**, next to Start Night 1/2/3:
  - "Skip night (win)"
  - "Morning Day 2" and "Morning Day 3" (use the existing BedroomPhaseController.DebugBeginMorning)
- The F4/F5 debug overlays and the "DEV" tag list F7 in their help text.
- **Check:** in DevMode, start Night 1 → F7 → Day 2 morning loads with the Day 2 content. Do the same from Night 2 → Day 3. F7 does nothing when DevMode is off.
- Run NarrativePlayModeChecks, BedroomFlowPlayModeChecks and NightStateRepairChecks only.

**3. NightStateRepairChecks: follow the T14 rules.** Decided, answering the T14 report.
- Rewrite its standing section for instant loss at the appear moment: no 10 s grace any more.
- Keep every other section as it is.
- Run it with the checks above.

Commit: "Door slam + dev skip night"

## [x] T16 — Under-bed monster catches a standing player (Mouth_AttackStanding) (be22457)
Skip if: a commit named "Under-bed standing catch" already exists. Do T15 first.

**Why:** Nguyên chose option 3. When the under-bed monster catches the player out of bed (T14 instant loss), it now bursts out and attacks them where they stand. Today it just cuts to the lose screen.

**Files**
- Monster_Mouth.fbx was re-exported from Blender (same file and GUID). It has a NEW clip **Mouth_AttackStanding**: 24 f at 24 fps, not looping. Import it with the same settings as the other Mouth clips (Generic, compression Off).
- Preview: Art/Monsters/AnimPreview/Final_v2/UnderBed_Mouth_5_AttackStanding.gif.
- **What the clip does:** it bursts out low (f1), scuttles twice toward the player (f3–8), crouches (f9–10), then leaps up to face height with the jaws open (f11–14). It bites at **frame 15 (0.625 s)**, then shakes its head (f16–21).

**How it's authored (this is how to place it):**
- The clip is relative to a root on the FLOOR directly under the player's eye. The eye is 1.65 m above that root.
- The monster starts 1.6 m in front of the root, on the root's −forward side, and runs toward the root.
- The bite lands the mouth about 0.4 m in front of a 1.65 m eye.

**In UnderBedMonsterAI.CaughtStanding**, instead of going straight to the lose screen:
1. Freeze the player (as now) and play Jumpscare_Sting plus the attacking sound.
2. Place the visual root:
   - position = (player eye x, floor y, player eye z)
   - rotation = yaw only, with root.forward = horizontal direction FROM the nearest point of the bed's floor footprint TO the player
   - This makes the monster start between the player and the bed, so it comes out from under the bed when the player is close.
   - If the player's real eye height differs from 1.65 m, offset the root's y by (eyeHeight − 1.65), clamped to ±0.15, so the bite still lands at the face.
3. Show the visual and play Mouth_AttackStanding at normal speed. Don't move the root during the clip.
4. **Camera:**
   - Over the first 0.12 s, turn the player camera to the monster's head bone.
   - After that, keep tracking the head with a fast follow, about 20/s (slerp factor 1 − exp(−20·dt)), so the leap stays on screen. In the preview, a slower follow lost the head at f12–13.
   - Small shake on the bite frame.
5. Lose screen (LoseNight(LoseCause.UnderBed)) at 0.875 s (frame 21), after the shake.
6. Remove the `lungeWhenCaughtStanding` option and the plain "sting then lose screen" path. Keep a fallback to it only if the animation is missing.

**Verify**
- Screenshots from the standing camera, retro ON, in Development/Monsters/standing/:
  - Stand next to the bed, then 2 m away near the door, and trigger CaughtStanding each time.
  - Capture frames 1, 8, 12 and 15.
  - The monster must start toward the bed and end with its open mouth filling the view at frame 12–15.
  - Note anything clipping through furniture: it's acceptable at this speed, but list it.
- Update the T14 standing checks in UnderBedPlayModeChecks / NightStateRepairChecks to expect the clip then the lose screen at about 0.875 s.
- Run UnderBedPlayModeChecks, NightStateRepairChecks and NightPacingChecks only.

Commit: "Under-bed standing catch"

## [x] T17 — Record the Night 3 corpse encounter (review only, no gameplay changes) (4d58119)
Skip if: Development/Corpse/encounter/ already holds the GIFs below.

**Why:** Nguyên wants to see how the corpse encounter looks before deciding whether it needs a real Blender animation like the monsters. This task records only: change no gameplay code, scenes or configs. If you need a capture helper, put it under an Editor folder, or reuse FeelShotsProbe / MonsterShotsProbe.

**Setup:** Night 3, bed camera, retro ON, Hints off, at the normal Light intensity (100 %). Keep the other monsters out of the way the way the existing checks already do (e.g. encountersEnabled off on the others), only for the recording.

**Record, at 24 fps, 640×360, from the bed camera as the player sees it.** Include the camera drop and roll the corpse causes, and look toward the corpse the way a player would. Use a scripted camera yaw toward the head: about 20° off-axis during Beckoning, then on the corpse.
1. **corpse_beckon_reach.gif:** from the start of Beckoning through all of Reaching (about 9 s), with the player doing nothing.
2. **corpse_resist.gif:** Reaching, then hold Q while facing it until Retreat ends (about 4 s).
3. **corpse_surrender.gif:** Reaching runs out, then the full Surrender until the lose screen (about 2.5 s plus 1 s).
4. **corpse_side.gif:** the same as (1), but from a fixed side camera at the foot of the bed looking at the corpse, so the body, head and arm motion are visible without the player-camera effects.

Also save a contact sheet of every 12th frame for each (corpse_*_sheet.png), all in Development/Corpse/encounter/. Keep GIFs under about 8 MB (drop to 12 fps if needed).

**Report:** list the files, and the numbers the encounter actually uses (from CorpseNight3.asset), so Nguyên can compare. Note anything that looks broken (clipping, popping on Retreat → RestorePose, the head snapping). Commit the GIFs and sheets: "Corpse encounter recordings".

## [x] T18 — Export the corpse rig for Blender (data only, no gameplay changes) (191d5de)
Skip if: Art/Environment/BedroomExport/Bedroom_Corpse.json already exists.

**Why:** Nguyên saw the T17 recordings and wants the corpse properly animated in Blender, like the monsters: beckon, reach, a resist struggle, a jumpscare on surrender, and a smooth retreat.
- **The bug he noticed:** the head "spins horizontally" instead of turning sideways. It comes from CorpseEncounterController.LateUpdate: `head.rotation = Slerp(..., Quaternion.LookRotation(view - head, Vector3.up))` on a body lying on its back. The head bone's forward axis isn't the face, and world-up forces it upright, so it twists about 111°.
- That code will be replaced by clips in a later task. Don't fix it here.

Use the existing T11 exporter style: a Tools menu item or a probe like CorpseShotsProbe. Write files only.

**1. Bedroom_Corpse.json** in Art/Environment/BedroomExport/
- **When to capture:** in PLAY mode, Night 3, corpse Dormant, after its Animator has applied the resting pose (the pose players see). If Night 3's glass stage changes bone poses, also capture at Night 1.
- **For every Transform from StainedGlassFigurePlaceholder down** (CorpseBody, CorpseGlass, CorpseRig, every bone, FaceGlass_* and other children), write:
  - hierarchy path
  - Unity world position, world rotation (xyzw) and lossyScale
  - local position, local rotation and local scale
  - Blender position, forward (Unity +Z), up (Unity +Y) and right (Unity +X), using the T11 rule bx = −ux, by = −uz, bz = uy
- **The model asset** the CorpseGlass instance comes from (expected Characters/Corpse/CorpseGlass.fbx): path, rig type (Humanoid or Generic), avatar source, scale factor, the clips in it, the Animator controller and the state/clip it plays at night, and whether Apply Root Motion is on.
- **Renderers:** every SkinnedMeshRenderer (name, root bone, bone count, which glass/day stage it belongs to) and every MeshRenderer parented to a bone.
- **The encounter's references:** which Transforms CorpseEncounterController uses as bodyRoot, head, reachingArm and mattress, by path.
- **The player's bed camera pose** at the moment of the T17 recording frames, both at full camera drop and with no drop.

**2. Bedroom_Corpse_Pose.obj:** the corpse baked as rendered at that moment, same coordinate and winding rules as T11. Claude chat uses it to check the conversion.

**3. Report:** the file list and anything you couldn't capture.

Commit: "Export corpse rig for Blender"

## [x] T19 — Morning fixes: no debug text, laptop off on Days 2–3, smaller desk seat, new Day 3 glass mini-game (513b5c0)
Skip if: a commit named "Morning fixes + Day 3 glass rework" already exists.

Nguyên's notes after playing Days 2–3 (2026-12-11).

**1. Remove the "Target obstruction …" text.**
- Search the whole project (scripts, prefabs, scenes, localization tables) for "obstruct" and any similar debug/probe strings that can reach the screen.
- Remove every one that can show in play mode, the editor included, unless it only shows when DevMode is on AND a debug overlay (F3–F6) is open.
- List what you removed in the report.

**2. Laptop off on Days 2 and 3** (nobody writes after Day 1).
- **Day 2 and Day 3 mornings:**
  - The laptop can't be used: no prompt, and E does nothing.
  - Drop the "Reply to your messages" objective (day2.obj.laptop / day3.obj.laptop) from those days, so the objective list and morning completion no longer wait for it.
  - Keep the localization keys; just don't use them.
- **Sitting at the desk is also off on Days 2 and 3.** It only exists for the laptop. Day 1 is unchanged.
- **Still works on Days 2–3:** taking the ruler from the desk (Day 3), and the drawing scrap "behind the laptop" (Day 2, d2.find.laptop).
- If a Truth line or objective refers to replying to messages on Days 2–3, list it in the report. Don't rewrite story text.

**3. Smaller "sit at desk" zone (Day 1).**
- Shrink its interaction collider to the chair seat and the front edge of the desk.
- Require the player to be within about 0.9 m and aiming at it.
- Pick-up interactables (the drawing scraps, the ruler, the painting/drawing on Day 2) always win over sitting when both are under the crosshair.
- Check: on Day 2, aiming at every scrap near the desk picks it up and never sits down.

**4. Day 3 glass mini-game: rework the pose and the controls** (FacePryActivity)
- **Pose:**
  - The player no longer sits on the bed. After taking the ruler, pressing E at the corpse moves the player (with the usual short fade) to STAND at the head of the bed. That's between the headboard and the window wall, on the corpse's side, about Unity (−1.8, 1.65, 1.75), in the space behind the headboard.
  - The view looks DOWN at the corpse's face, about 55–65° below horizontal, with the whole face and all 12 pieces in view and comfortably large.
  - Look-around is locked to a small range (about ±10°), so the face stays framed.
  - Re-make the `closeUp` pose to match and check the framing with a screenshot.
- **Controls (replace the hold-and-wiggle mechanic):**
  - The cursor is visible. Hovering a loose piece outlines it.
  - Hold left mouse on a piece and DRAG it away from the face, in any direction outward from the face's centre.
  - The piece lifts and tilts with the drag. The ruler tip wedges under it. Creak/crack ticks get louder as it goes.
  - At about 120 px of drag (scaled to the screen height) the piece pops off with the existing pop sound and falls onto the sheet.
  - Releasing early: the piece settles back halfway (it keeps 50 % of the progress).
  - Any piece can be taken in any order.
- **Remove** the Unease meter, the "too fast" rule and the R "calm down" step, together with the d3.pry.calm thought. The heartbeat now rises with the number of pieces removed instead.
- **Help line** (Hints on): prompt.pry = "Hold left mouse on a glass piece and drag it away from his face." / "Giữ chuột trái lên một mảnh kính rồi kéo nó ra khỏi mặt anh ấy."
- Keep the thoughts after pieces 1, 4 and 8, the reveal lines, The Truth's last line and the end of the morning as they are.
- **Check:** a test that drags each piece outward with a simulated mouse removes all 12, and the reveal plays. Short drags (< 50 %) don't pop.
- Screenshots in Development/Day3/pry/: the start view, mid-drag on one piece, and the bare face.

**Verify:** run NarrativePlayModeChecks, BedroomFlowPlayModeChecks and DeskControlChecks (update it for the smaller zone and Days 2–3 off), plus the new pry check.

Commit: "Morning fixes + Day 3 glass rework"

## [x] T20 — Night 3 corpse: Blender clips, resist feel, jumpscare (5bed6d0)
Skip if: CorpseGlass already has an Animator playing the Corpse_* clips.

**Why:** Nguyên wants the corpse animated properly, like the monsters. He asked for:
- the head to turn sideways on the pillow instead of spinning (the 111° LookRotation bug)
- a real jumpscare when he loses
- a struggle that *feels* like resisting

The clips are made in Blender in the room, on the exact scene pose. Previews are in Art/Monsters/AnimPreview/Corpse_v1/: one GIF per clip (player view + a view from the player's side of the bed), a top-view MP4 and two full-sequence MP4s, "BreakFree" and "Caught". The source is Art/Monsters/Corpse_Anim.blend, made by scripts/corpse_anim.py.

**Already in the project:**
- `Assets/BedroomPrototype/Characters/Corpse/Corpse_Anim.fbx`
  - armature `CorpseRig` only, same bone names as CorpseGlass.fbx
  - 5 takes, 24 fps, every bone keyed every frame
  - frame 1 of every take is the scene's resting pose
- `Audios/Story/Corpse_Jumpscare.wav` (1.4 s) and `Audios/Story/Corpse_Tug.wav` (0.45 s). Their CREDITS_Audio.md rows are already added; add them to the in-game credits if that lists files.

| Clip | Frames (s) | Loop | What happens | Timing marks |
|---|---|:-:|---|---|
| Corpse_Beckon | 120 (5.0) | | finger twitch; the head rolls sideways on the pillow toward the player in 3 creaking jerks, then trembles | — |
| Corpse_Reach | 96 (4.0) | | finger twitch, then he creaks over onto his LEFT side to face the player (two jerks), drags himself ~30 cm closer in two scoots, and his top (RIGHT) arm reaches over and grabs the player's shoulder | hand lands at f67 (2.75 s) |
| Corpse_Struggle | 48 (2.0) | ✓ | on his side, gripping with the right hand; two yanks back toward himself | pulls start f4 / f28 (0.125 s / 1.125 s), peak f6 / f30 |
| Corpse_Retreat | 28 (1.17) | | lets go, slides back and rolls onto his back on the pillow | last frame = the scene pose exactly |
| Corpse_Jumpscare | 18 (0.75) | | lunges across the bed, both hands grab the player's chest, the face fills the view | hit f3 (0.083 s), face closest from f9, cut at the end |

**1. Import and bake the clips**
- **Import settings for Corpse_Anim.fbx:**
  - Generic, no avatar.
  - Import Animation on, Anim. Compression Off.
  - Loop Time only on Struggle.
  - Rename the takes to the names in the table.
- **Add an editor tool:** Tools > Bedroom Prototype > Build Corpse Clips. It writes `Characters/Corpse/Clips/Corpse_*.anim` bound to CorpseGlass's hierarchy (paths `CorpseRig/root/...`).
  - Blender's rig sits at the world origin, so root and pelvis are in a different parent space than in the scene. Fix that per bone:
    - `T = sceneLocal × clipLocal(t=0)⁻¹`, as a full position + rotation matrix.
    - sceneLocal is CorpseGlass's resting local transform, as saved in the scene (it matches Bedroom_Corpse.json).
    - Every key becomes `T × clipLocal(t)`.
    - Keep position and rotation curves only.
  - Report the angle and offset of T for every bone. Root and pelvis will be large; every other bone should be under 0.5° and 1 mm. If any other bone is over 2°, stop and report it (that would mean a bone-axis mismatch). Don't hand-fix it.
- The clip timing marks above can be AnimationEvents (with a small receiver on CorpseGlass) or normalizedTime checks in the controller. Your choice.

**2. Animator on CorpseGlass**
- Controller `Corpse_Night3.controller`:
  - states Beckon, Reach, Struggle, Retreat, Jumpscare
  - Write Defaults off, Apply Root Motion off, Always Animate
- **The Animator is enabled only during the Night 3 encounter.** Everywhere else (Days 1–3, the Day 3 pry, glass stages, Nights 1–2) it stays disabled, so the bones keep the scene pose exactly as now.
- **Disable it at the end of Retreat.** The pose is then already at rest, so nothing snaps.
- **Keep RestorePose for retries and reloads only.** If it ever runs while the corpse is on screen, blend it over 0.3 s.

**3. CorpseEncounterController**
- **Delete the head and arm code:** the LateUpdate head LookRotation and the reachingArm rotation. The clips do it now; the grabbing hand is the RIGHT one (his top arm once he rolls onto his side). Point anything that follows the hand (Corpse_Tug at hand, the corpse fill light) at hand_R. Leave the reachingArm field unused, or remove it with its references.
- **Beckoning:** play Beckon at speed `5.0 / beckoningSeconds`.
- **Reaching:**
  - Play Reach at speed `4.0 / reachingSeconds`.
  - It holds on its last frame if time is left.
- **Resisting** (Q held while facing it):
  - CrossFade 0.25 s into Struggle. If Reach hadn't got there yet he jerks up and grabs; that's intended.
  - Releasing Q: CrossFade 0.25 s back to Reach at its last frame. The timers work as now.
- **Broke free:** CrossFade 0.1 s into Retreat, at speed `1.17 / retreatSeconds`. At its end, disable the Animator.
- **Surrender** (2.5 s total, replaces the rigid body slide that went through the pillow):
  - **0–1.5 s:** Struggle at 1.4× speed, with strong tugs (see 4) and the camera dragged toward the corpse (the existing drop, plus up to 6° yaw toward it).
  - **At 1.5 s:**
    - CrossFade 0.05 s into Jumpscare.
    - Play Corpse_Jumpscare.wav in 2D at full volume. Duck everything else.
    - Camera punch: FOV −8° over 0.08 s, plus shake of 0.05 m decaying over 0.3 s.
  - **End of the clip (0.75 s):**
    - Hard cut to black, with no fade.
    - Hold 0.4 s, letting the sting's tail ring.
    - Then the lose screen as now.
  - `ui.SetFade` never showed (T17). Find out why and say so in the report. Fix it if other code relies on it; the jumpscare itself doesn't need it.

**4. Resist feel** (everything scales down as resistance progress rises, so breaking free feels like winning)
- **Tugs, synced to Struggle's pulls** (0.125 s and 1.125 s of every loop, so 2 per 2 s, scaled with the clip speed):
  - The camera jerks 4 cm toward the corpse and 3° yaw toward its face over 0.06 s, then eases back over 0.35 s.
  - Corpse_Tug.wav plays 3D at hand_R.
  - The player's effort: Breath_Out at 0.6 volume, pitch random 0.9–1.1, alternating with Breath_In.
  - The screen edges darken in a short pulse.
- **Continuous while Struggling:**
  - Small camera tremble (about 0.4°), which grows as Reaching's time runs out.
  - Heartbeat_Fast_Loop fades in from the start of Reach and fades out over 1.5 s after Retreat.
  - The mouse/look is heavier: look sensitivity × 0.35.
- **Breaking free:**
  - Breath_Gasp.
  - The camera shoves back 6 cm away from the corpse over 0.1 s, then settles.
  - The heartbeat slows (crossfade to Heartbeat_Calm_Loop for 3 s, then out).
- Keep the existing drop/roll, but don't add a second shake on top of these.
- Mind the AudioSource budget in NarrativePlayModeChecks (raise it if needed and say by how much).

**5. Checks** (extend CorpseCoordinationChecks)
- At Dormant, and at Beckon time 0: every bone within 0.5 cm / 0.5° of the scene pose.
- Beckon → Reach → Struggle (hold Q until free) → Retreat:
  - no bone turns more than 15° between two frames (catches snaps)
  - after Retreat, every bone is within 0.5 cm / 0.5° of the scene pose, and the Animator is disabled
- Surrender reaches the lose screen within 3 s, and the jumpscare sting plays once.
- Day 3 pry and Day 1/2 glass stages: the Animator stays disabled and the bones are unchanged.
- Run CorpseCoordinationChecks, NarrativePlayModeChecks and NightPacingChecks.

**6. Recordings:** re-run CorpseShotsProbe (same setup as T17) into Development/Corpse/encounter_v2/:
- corpse_beckon_reach.gif
- corpse_resist.gif
- corpse_surrender.gif (must include the jumpscare and the cut)
- corpse_side.gif
- a contact sheet for each

Commit: "Corpse: Blender clips, resist feel, jumpscare"

## [x] T21 — Advisor playtest: settings arrows, night length, less waiting, chapter select (demo build) (51a3fb5)
Skip if: the Settings/Pause menus already have a "Night length" row and the main menu has "Chapters".

**Why:** the advisor (ThS. Nguyễn Minh Đức) played the build. The defense is in 2–3 days, and the reviewers must see all the gameplay in a short demo. His notes:
1. "Brightness / Light intensity only go up, never down." The pause menu stepper: clicking a row always does +1 (PixelMenu.AddStepper → step(1)). The "< 160% >" arrows are only text; only A/D or ←/→ go down. He clicked up to the maximum and got stuck there.
2. "Add a setting to make each night a bit shorter."
3. "There's a long wait before anything happens with the monsters." For example:
   - Night 1 waits 18 s plus the monster's own delay before the first threat, then 56–70 s of quiet after each one.
   - Night 2's quiet is 58–72 s.
4. "Make sure the reviewers can see all of the gameplay in the demo."

**1. Steppers that go both ways** (pause menu, PixelMenu)
- Clicking the "<" part of a stepper row does −1, the ">" part does +1, and clicking the label text keeps +1.
  - Easiest: give the stepper two small invisible hit rects over the "<" and ">" glyphs (use the TMP character positions), or split the value area at its centre.
- Right-click on a stepper row is −1, and the mouse wheel over it is ±1.
- Keep A/D and ←/→.
- Same for every stepper, including the new Night length row (2).
- The main menu rows (BrightnessSelector/LightIntensitySelector) already have real < > buttons; check that they work at both limits.

**2. Night length setting** (Settings screen + pause menu)
- New `GameSettings.NightLength`: Short 2 min / Medium 3 min / Normal 5 min. Default **Medium**. Saved in PlayerPrefs.
  - Text keys settings.nightLength / .short / .medium / .normal (EN + VI: "Độ dài đêm: Ngắn 2 phút / Vừa 3 phút / Đầy đủ 5 phút").
  - Main menu row like RetroSelector (three choices); pause menu as a stepper.
- `PrototypeNightManager.nightDurationSeconds` = chosen length (the schedules' nightSeconds stay 300 as the "Normal" reference). Keep the developer/test override working.
- **Pace scales with it**, so a short night still shows every monster: pace `m` = length / 300 s (0.4 / 0.6 / 1).
  - Multiply by `m`:
    - the director's initialDelay, opportunityInterval and recoveryInterval
    - each monster's first delay and cooldown (door, window, under-bed: their RemainingDormant at night start and after each encounter; corpse initialDelay and cooldown)
  - Do **not** scale anything inside an encounter: warnings, reaction timers, Beckon 5 s, Reaching 4 s, resist 1.75 s, animations and sounds stay as they are.
  - Floor every scaled delay at 2 s.
  - The 3 s director quietInterval stays.
  - The hourly ramp works as before.
  - The out-of-bed timers stay as they are.
- Changing it mid-night (pause menu): keep the current in-game hour (rescale Elapsed), and apply the new pace from the next pick.

**3. Less waiting at every length** (new values, at Normal; the other lengths scale them)

| | initialDelay | opportunityInterval | recoveryInterval |
|---|---|---|---|
| Night 1 | 18 → **10** | 14–20 → **10–16** | 56–70 → **30–40** |
| Night 2 | 15 → **8** | 7–15 (keep) | 58–72 → **28–36** |
| Night 3 | 12 → **8** | 5–12 (keep) | 30–40 → **22–30** |

- Corpse initialDelay 20 → **12**. Its cooldown 12–20 stays.
- Lower any monster first delay that's longer than its night's new initialDelay to match.
- Re-run NightPacingChecks, update its expected ranges if they fail only because of these numbers, and say which changed.
- **Report table:** with a fixed seed, simulate (or play headless) every night at each length and give:
  - the time to the first threat
  - the number of threats per night
  - whether every monster that can appear that night appeared at least once

  The target at Medium: the first threat ≤ 10 s, and each of the night's monsters at least once.

**4. Chapters (for the demo)**
- New main-menu button **"Chapters" / "Chọn chương"**, under Play. It opens a list:
  - Day 1, Day 2, Day 3: start that morning.
  - Night 1, Night 2, Night 3: start at that night, right after its night introduction.
  - Back.
- Always unlocked; no save needed.
- The world state must be what it would be after playing the earlier days normally (glass stage, the corpse's face reveal state, puzzle and progression flags, laptop rules from T19). Reuse whatever StorySkip and the dev "Skip night" (F7) already do to reach a day. Don't make a second progression path.
- Night 3 from Chapters must have the corpse ready (reveal finished), so the encounter can happen at its normal time.
- The lose screen keeps "Retry night".
- Make sure Chapters → Night N → lose → retry → win → next morning flows normally.

**5. Checks**
- PixelUi/Fixes checks: clicking "<" lowers Brightness and Light intensity from their maximum, right-click and the wheel work, and the values clamp at both ends.
- Each night length gives the right night duration, and the scaled delays are used (log the director's first pick time).
- Chapters: each of the 6 entries loads the right day/night with the right glass stage and corpse state; Night 3 entry → corpse encounter starts.
- Run BedroomFlow, Narrative, NightPacing, NightStateRepair, OutOfBed and CorpseCoordination.

Commit: "Demo pass: two-way steppers, night length, shorter waits, chapter select"

## [x] T22 — Corpse clips v2: no more flips (rebuild clips + tighter snap check) (2d72da6)
Skip if: Development/Corpse/clip_bake.txt is newer than Assets/BedroomPrototype/Characters/Corpse/Corpse_Anim.fbx.

**Why:** the "decide" item from T20. The big per-frame jumps were not intended: the arm IK flipped the forearm. That's the 139° in Reach and the 169° in the Jumpscare, and the finger "jumps" were the hand flipping with it. I fixed the solver in Blender and re-exported `Corpse_Anim.fbx`. Same 5 takes, same lengths and timing marks, frame 1 still the scene pose.

Largest local rotation step per frame now (every bone):

| Clip | Worst step |
|---|---|
| Beckon | 26° (finger twitch) |
| Reach | 61° (fingers clamping at the grab, f66) |
| Struggle | 38° (right forearm yank) |
| Retreat | 51° (fingers springing open) |
| Jumpscare | 76° (right forearm, the lunge) |

These remaining jerks are the intended snappy holds.

1. **Rebuild the clips:** run Tools > Bedroom Prototype > Build Corpse Clips on the new FBX.
   - The same T check applies: root ~180°/2.10 m, everything else ~0.
   - The tug times (0.125 s / 1.125 s) and Retreat ending on the scene pose are unchanged.
2. **Snap check:** replace the per-bone allowance with a fixed limit.
   - 80° per frame for every bone. That catches a flip, which shows up as ≥120°, while the snappy holds stay under 80.
   - Print the worst bone and frame per clip in the check output.
3. **Run:** CorpseCoordinationChecks and NarrativePlayModeChecks.
4. **Recordings:** re-record Development/Corpse/encounter_v2/corpse_resist.gif and corpse_surrender.gif with the new clips.

Commit: "Corpse clips v2: flip-free arm IK, 80° snap limit"
