# Claude Code prompts — dialogue, UI, ending

Run them **in order**, one at a time, in a fresh Claude Code conversation each. Each one starts with a git commit, so you can always go back.
The full script is in `Docs/Dialogue_Final.md` (in the project).

---

## Prompt A — Import the final dialogue

```
Read Docs/Dialogue_Final.md. It is the final script for the game, in English and Vietnamese, with the localization keys to use. Import it into the project.

Rules:
- First: git commit "Before final dialogue import".
- Work in small steps. Do not dump whole scenes or whole assets into the conversation; read and edit one thread or one table at a time.
- English goes into the *_en tables, Vietnamese into the *_vi tables (Morning, Dialogue, GameUI), using exactly the keys in the script. Make sure Vietnamese diacritics are stored correctly (UTF-8) and display correctly with Be Vietnam Pro.
- Replace every [DRAFT] entry. Keep entries marked "(exists)" or "(reuse)" as they are; just reference them.
- Data lives in Assets/BedroomPrototype/Gameplay/Data/ThreeMorningPrototype.asset (MorningContent). Edit it through Unity (SerializedObject or a one-off editor script), not by hand-editing YAML.

What to do:
1. Laptop chats (MorningContent.days[].chats): for each thread, set the history lines (kind, time, localized text), the steps/choices with their storyValue, and the replies after each choice, exactly as in the script. Keep storyValueId and onLeftOnRead as stated (Mom = TypingThenStops, Khoa and Vy = Nothing).
2. Small feature — conditional history lines: add an optional condition to MorningContent.ChatLine (string storyValueId, string storyValue). LaptopChatUI shows a history line only if the condition is empty or MorningTaskManager.GetStoryValue(storyValueId) == storyValue. Use it for every line marked "If" in the script.
3. Allow a longer typing delay for a specific reply (the script asks ~6 s before Vy's "ok." on Day 3). Add an optional per-line typing delay to ChatLine (0 = default).
4. The Truth morning talks (days[].conversation): Day 1 and Day 3 have 7 talks, Day 2 has 6. Replace the old 3 placeholder talks. Each talk = line + 2 replies.
5. The Truth's conversation must only start after the laptop objective of that day is complete. Before that, talking to The Truth shows the line "I should check my messages first." / "Mình nên xem tin nhắn trước đã." (add GameUI key prompt.truthLater).
6. Remove the old unused class-group/friend message entries (dayN.msg.*) ONLY if nothing references them anymore; otherwise leave them.
7. Add the new GameUI keys from the script (speakers, pause, gameover, result, endcard, phone, laptop title). Remove the word "PROTOTYPE" from anything the player sees.

Then verify in Play mode with the existing debug tools: play Morning 1, 2 and 3 in English and in Vietnamese, open every chat, pick each choice once, and check the conditional history lines on Day 2 and 3 change with the Day 1 and Day 2 choices. Take a screenshot of the laptop on Day 3 in Vietnamese and of one Truth line on Day 2. Report anything in the script you could not fit.
```

---

## Prompt B — Pause menu, jumpscare / game over, night result screens

```
Add three UI pieces to the bedroom scene (Assets/Scenes/BedroomPrototype_PlayerFigure.unity). Style: same PS1/PS2 look as the laptop chat (LaptopChatUI): panel #BDB8A8, paper #FBF8EC, dark title bar #2C305C, ink #1C1B18, alert red #8C2F39, bevelled edges, VT323 for short ASCII labels and numbers, Be Vietnam Pro for anything with Vietnamese text. All text comes from the GameUI table (keys already added: pause.*, gameover.*, result.*). Works with mouse and keyboard.

First: git commit "Before pause/gameover/result UI". Work in small steps; don't dump the whole scene.

1. PAUSE MENU
- Opens with Escape or P, but Escape must keep its current job first: if the laptop, a dialogue, or the desk view is open, Escape does what it does now. Pause only opens when nothing else is using Escape. Not available during the jumpscare, result screens, or the ending.
- On pause: Time.timeScale = 0, AudioListener.pause = true, cursor unlocked and visible. Check every system that uses unscaled time (camera transitions, fades, the night clock, encounter timers, typing effects) so nothing advances while paused; fix the ones that would.
- Buttons: Resume, Settings (language EN/VI: reuse the main menu's language selector logic / GameSettings, change applies immediately), Quit to main menu (confirm dialog; at night use pause.confirmNight), Quit game (confirm).
- Resume restores time scale, audio, and the previous cursor lock state.

2. JUMPSCARE + GAME OVER
- Change BedroomPhaseController.LoseNight() to LoseNight(LoseCause cause) with enum LoseCause { Door, Window, UnderBed, Corpse, Other }, and pass the right cause from DoorMonsterEncounter, WindowMonsterEncounter, UnderBedMonsterAI and CorpseEncounterController. Keep a no-argument overload that uses Other.
- When a monster attacks (its existing attack lunge toward the camera), add: a loud sting sound (AudioClip field "jumpscareSting" per monster, leave empty if none; I will add the clips), a short strong camera shake (0.4 s), and at the end a HARD CUT to black (no fade). Hold black with silence for 1 s.
- The corpse is different: no sting; it is a slow sink into black (keep its current fade), then the same screen.
- Then show the game over screen: gameover.title, and the line for the cause (gameover.door / window / underbed / corpse / generic) in red, with buttons Try again (existing RetryNight) and Main menu.

3. NIGHT SURVIVED SCREEN
- When the night is won: everything goes black, a large clock in VT323 shows "5:59" then flips to "6:00" after 1 s with a chime (AudioClip field "sixAmChime", may be empty), then result.wonTitle and result.wonSub ("NIGHT {0} SURVIVED") fade in under it, then the Continue button.
- After Night 3, do NOT show the Continue button: hand over to the ending (another prompt will add the EndingController; for now call a public method BedroomPhaseController.StartEnding() that only logs a message).
- Remove the old "prototype" texts (result.wonLast / result.wonNext) from the screen.

Verify in Play mode with the debug entries: pause at morning and at night in both languages, lose once to each monster (check the cause line), win a night (check 5:59 → 6:00). Make sure the night clock and monsters really stop while paused. Screenshots of: pause menu (VI), game over (door), 6:00 screen.

To save tokens: run only the check suites related to what you changed (run all of them only once at the end), report one summary line per suite, read failure logs only for suites that fail, and take at most 2 screenshots.
```

---

## Prompt C — The ending (updated Dec 7)

```
Build the fixed ending that plays after Night 3 is survived. The full text and stage directions are in Docs/Dialogue_Final.md, sections "ENDING" and "End card". Dialogue keys ending.line00–16 are in the Dialogue table, end card keys endcard.* in GameUI. Always read the lines from the localization tables (never hard-code text), because I may still cut or edit lines.

First: commit everything that is still uncommitted (Truth materials, Corpse_GlassRot, art files) as "Before ending". Work in small steps.

1. Create DialogueSequence assets in Assets/BedroomPrototype/Gameplay/Narrative/Dialogue/: Ending_Wake (00–05), Ending_Truth (06–11), Ending_Call (12–16). Speakers: Thought, TheTruth, Protagonist, Mom (add speaker.Mom to GameUI if missing). If a key is missing from the table, skip that line and list it in the report.

2. Create EndingController (Gameplay/Narrative/Scripts) that BedroomPhaseController.StartEnding() calls after the Night 3 "6:00" screen:
   a. Black screen. Switch the room to MORNING lighting (TimeOfDayLightingController), ceiling light off, window/curtain light as in the morning.
   b. The corpse is gone: hide the whole corpse root (CorpseSkin, Glass_Day1, Glass_Day2, FaceGlass_00..11). CorpseGlassReveal must not turn any part back on during the ending (give it an "ending active" state or disable it). Spawn 6–10 small flat low-poly glass shards on the sheet where the corpse lay. Use the corpse's own glass look: material Corpse_Glass (Corpse_GlassPalette.png), with each shard's UVs on a different colour cell (not the lead row), so they match the glass that was on the body. Turn on the stained-glass ceiling cookie from the opening (Narrative/Opening/StainedGlassCeilingCookie.png) so coloured spots fall on the ceiling.
   c. Slow fade in to the lying-down camera looking at the empty half of the bed, like the opening (reuse MorningOpeningController's camera setup). Play Ending_Wake.
   d. "[E] Get up" (reuse the opening's get-up). Player can walk. The Truth sits on the desk as every morning. When the player looks at / walks near The Truth, play Ending_Truth (or on [E] Talk).
   e. After Ending_Truth: the phone on the floor (phone prop from Props_Clutter; if it isn't a separate object, place a simple phone box at that spot) starts vibrating: small shake, buzz loop (AudioClip field, may be empty), screen shows phone.calling. The shake and buzz always happen. The objective text (objective.answerPhone) and prompt (prompt.answerPhone) follow the Hints setting like every other instruction: hidden when Hints is off.
   f. On [E]: stop the buzz, cut to black, play Ending_Call over black (text only).
   g. Hold black 2 s, fade to white, then the END CARD in the pixel UI style (Tiny5, see Docs/UI_Pixel_Mockup.png): endcard.title large, endcard.line, endcard.support (smaller), then the credit lines and endcard.thanks. After 4 s show endcard.continue; any key → MainMenu scene.
   h. No monsters, no night systems during the ending. The pause menu may still open (Quit to main menu works).

3. Debug: add "Jump to ending" to the existing Developer mode (F1, Editor/dev builds only), so I can test without playing three nights.

Verify lightly to save usage:
- Play the ending once in English via the debug jump, and once in Vietnamese up to the end card. Also play once from Night 3 "6:00" to the main menu to check the hand-off from the night.
- Run NarrativePlayModeChecks only (no other suites).
- Save 4 screenshots to Development/Ending/ (empty bed with shards, The Truth talk, ringing phone, end card VI), retro filter ON. I will use them in my thesis. Don't open them unless something looks wrong in the logs.
Commit: "Ending". Report in under 15 lines.
```

---

## Prompt D — Pixel UI restyle (run after B, before C)

```
Restyle all the game's UI except the laptop screen. The current dialogue box, pause menu, game over and result screens look like an old computer OS (bevelled grey windows, title bars). That look only belongs on the laptop, because it IS a computer. Everything else should look like a PS1/PS2 horror game: plain, dark, pixelated. Reference picture: Docs/UI_Pixel_Mockup.png. Match it.

First: git commit "Before pixel UI restyle". Work in small steps; don't dump whole scenes.

1. FONT
- Use Tiny5 (Assets/BedroomPrototype/Fonts/Tiny5/Tiny5-Regular.ttf, OFL license next to it). It has every Vietnamese letter.
- Make a TextMeshPro font asset from it: Render Mode RASTER_HINTED (or RASTER), Sampling Point Size 16, Padding 2, atlas filter POINT, Atlas Population Mode STATIC, pre-filled with ASCII + all Vietnamese letters with diacritics (upper and lower case, every tone mark) + the punctuation the game uses.
- Tiny5 is drawn on a pixel grid: it is only crisp at sizes that are multiples of 8 in UI units. Only use 8, 16 or 24.
- Use it for ALL non-laptop UI: dialogue, thoughts, choices, prompts like "[E] ...", objective list, night clock, pause, game over, 6 AM screen, opening text, and (later) the end card. Keep the laptop's own fonts and look as they are.

2. PIXEL-PERFECT SCALE
- Lay out the non-laptop UI on a 480x270 reference and scale it by a whole number only: UI scale = max(1, floor(Screen.height / 270)) (so 4x at 1080p). Use a Canvas Scaler in Constant Pixel Size mode with that scale factor, updated when the resolution changes. Lines, boxes and text then stay blocky and sharp.

3. LOOK (from the mockup)
- Colours: text #E8E2D2, dim/unselected #8C867A, speaker names #D6BE80 (The Truth), #D9A0A0 (Mom), #A9B8C8 (ME), alert red #B0262C. Every text gets a 1 px black drop shadow (down-right).
- DIALOGUE BOX: bottom of the screen, 8 px from the sides, black at ~80% opacity, a 1 px line in #8C867A at the top and bottom edge, no rounded corners, no bevel, no title bar. Speaker name in its colour above the line. Small blinking down-triangle bottom-right when the line is finished. Text appears letter by letter (keep the current typing speed).
- INNER THOUGHTS (speaker Thought): no name, centred, light grey, on a lighter strip (black ~65%).
- CHOICES: listed inside the same box, the selected one in full colour with "> " in front, the others dimmed. Mouse hover and keyboard (W/S or arrows + E/Enter) both move the selection.
- PAUSE MENU: no window. Darken the whole screen to ~35% brightness, title "PAUSED / TẠM DỪNG" at size 16 on the left, the options under it at size 8 with the same "> " selection. The settings (language) sub-screen uses the same style.
- GAME OVER: plain black screen. Only gameover.title in red at size 16, centred, then "Try again" and "Main menu" under it with the "> " selection. REMOVE the reason line and the gameover.door / window / underbed / corpse / generic keys (the LoseCause enum can stay for the jumpscare sounds).
- 6 AM SCREEN: black, the clock at size 24 centred, "NIGHT {0} SURVIVED" at size 8 in dim grey under it, then "> Continue".
- Prompts ("[E] Sit down", etc.) and the morning objective list use the same font and shadow, no boxes.

4. Remove anything left of the old computer-style UI outside the laptop (bevel sprites, title bars, grey panels). Don't change any game logic.

Verify in Play mode at 1920x1080 and 1280x720, in English and Vietnamese: a Truth line, a choice, a thought line, the pause menu, game over, the 6 AM screen. Check every Vietnamese accent shows (no empty boxes) and the text is crisp, not blurry. Screenshots of each, saved to Development/UIRestyle/. Then run the play-mode check suites and commit: "Pixel UI restyle".

To save tokens: run only the check suites related to what you changed (run all of them only once at the end), report one summary line per suite, read failure logs only for suites that fail, and take at most 2 screenshots.
```

---

## Prompt E — Remove placeholder text and instructions (Hints + Developer mode toggles)

```
Clean all placeholder, debug and instruction text out of what the player sees, and put it behind two switches so I can still turn it on for testing. New text keys (EN + VI) are in Docs/Dialogue_Final.md under "Settings and controls".

First: git commit "Before text cleanup". Work in small steps. Use the pixel UI style from Prompt D for anything new.

1. DEVELOPER MODE (for testing only)
- One static switch, e.g. DevMode.Enabled. It can only be on in the Unity Editor or a Development Build; in a normal (release) build it is always off and its key does nothing.
- Toggle it with F1. When it turns on/off, show a tiny "DEV" tag in a corner so I know.
- Show ONLY in developer mode: NarrativeDebugHUD, DoorEncounterHUD, WindowEncounterHUD, UnderBedEncounterHUD, any other OnGUI/debug overlay; the door.state.* texts ("Door: Approaching"...); all reason.* messages ("Night gameplay is not active.", "Player is not in bed."...); status.day ("DAY 1 / 3"); intro.skip and the Tab skip itself; laptop.allDone; the existing debug shortcuts (jump to night, jump to ending, night debug entries).
- The play-mode check suites must still work (they can turn DevMode on in their setup and restore it after).

2. HINTS (a player setting, OFF by default)
- Add "Hints: On/Off" (settings.hints / settings.on / settings.off) to the Settings screen in both the main menu and the pause menu. Save it with GameSettings (PlayerPrefs) like the language.
- Show ONLY when Hints is On: every ThreatCues line (door/window/underBed/corpse hints and fake-out lines), opening.lookHint, dialogue.choose / dialogue.reveal / dialogue.continue, checklist.footer, ui.close, the morning objective list (checklist header + objectives, objective.goToDesk, objective.checkMessages, objective.answerPhone).
- With Hints Off, interaction prompts like "[E] Sit at desk" are replaced by a small change of the centre dot (it grows slightly and brightens) when looking at something you can use. With Hints On, the full prompt text shows as now.
- ALWAYS show (these are the character's thoughts, not instructions): prompt.notSleepy, prompt.lightFirst, prompt.truthLater, truth.finished, all dialogue, the laptop, the night clock, the result / game over screens.

3. CONTROLS PAGE
- Add "Controls" (pause.controls) to the pause menu. It lists controls.move ... controls.pause in the pixel style, with Back. This is how a player who turned hints off can still check the keys.

4. PLACEHOLDERS
- Search the whole project (scenes, prefabs, ScriptableObjects, all localization tables, hard-coded strings in scripts) for anything a player could see that is placeholder or developer wording: [DRAFT], TODO, TBD, PROTOTYPE, "test", "debug", "placeholder", lorem ipsum, default "New Text"/"Button", English text that has no localization key. Fix or remove each one, or move it behind Developer mode. Report the list of what you found and what you did with each.
- Remove result.lostTitle / result.lostBody / result.wonNext / result.wonLast if Prompt B's new screens no longer use them.

Verify lightly to save usage: with Hints Off and Developer mode off, play the opening and the first minute of Night 1 once and check (by reading the UI state in code/logs, not screenshots) that no instruction or debug text is visible; then toggle Hints On and F1 once each and check they come back. Run only BedroomFlowPlayModeChecks, not all suites. Save at most 1 screenshot to disk and don't open it unless something looks wrong. Commit: "Hide instructions behind Hints, debug behind Developer mode". Report in under 15 lines.
```

---

## Notes for you (not for Claude Code)

- **Sounds to add after Prompt B and C:** jumpscare sting (one per monster or one shared), 6 AM chime, phone vibration buzz. Free sources: freesound.org, pixabay.com/sound-effects.
- **Editing the text:** change lines in the "Dialogue Script" sheet, then ask Claude (in chat) to update Docs/Dialogue_Final.md from it before running Prompt A.
