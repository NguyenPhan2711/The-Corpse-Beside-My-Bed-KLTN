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
```

---

## Prompt C — The ending

```
Build the fixed ending that plays after Night 3 is survived. The full text and stage directions are in Docs/Dialogue_Final.md, section "ENDING" and "End card". Dialogue keys ending.line00–16 are already in the Dialogue table, end card keys endcard.* in GameUI.

First: git commit "Before ending". Work in small steps.

1. Create a DialogueSequence asset Assets/BedroomPrototype/Gameplay/Narrative/Dialogue/Ending.asset with lines 00–16 (speakers: Thought, TheTruth, Protagonist, Mom; add speaker.Mom to GameUI if missing). Split it into three DialogueSequences if that is simpler: Ending_Wake (00–05), Ending_Truth (06–11), Ending_Call (12–16).

2. Create EndingController (Gameplay/Narrative/Scripts) that BedroomPhaseController.StartEnding() calls after the Night 3 "6:00" screen:
   a. Black screen. Switch the room to MORNING lighting (use TimeOfDayLightingController), turn the ceiling light off, open the curtains gap / window light as in the morning.
   b. Hide the corpse completely. Spawn a few small colored-glass shards (simple low-poly flat pieces, same jewel colors as the stained glass: deep red, cobalt blue, amber, emerald, violet; slightly emissive) on the sheet where it lay. Turn on the stained-glass ceiling light cookie from the opening (Narrative/Opening/StainedGlassCeilingCookie.png) so colored spots fall on the ceiling.
   c. Slow fade in to the lying-down camera looking right at the empty half of the bed, like the opening sequence (reuse MorningOpeningController's camera setup if possible). Play Ending_Wake.
   d. "[E] Get up" (reuse the opening's get-up). Player can walk. The Truth is on the desk as every morning. When the player looks at / walks near The Truth, play Ending_Truth automatically (or on [E] Talk to The Truth).
   e. After Ending_Truth: the phone on the floor (find the phone prop from Props_Clutter; if it isn't a separate object, place a simple phone box at that spot) starts vibrating: small shake, a buzz sound loop (AudioClip field, may be empty), and its screen shows phone.calling. Objective: objective.answerPhone; prompt: prompt.answerPhone.
   f. On [E]: stop the buzz, cut to black, play Ending_Call over black (text only).
   g. Hold black 2 s, fade to white, then the END CARD (PS1 style, same palette as the laptop, Be Vietnam Pro): endcard.title large, endcard.line, endcard.support (smaller), then the three credit lines and endcard.thanks. After 4 s show endcard.continue; any key → load the MainMenu scene.
   h. No monsters, no night systems, no pause-to-night confirm during the ending (pause menu may still open, with Quit to main menu).

3. Debug: add a way to jump straight to the ending (e.g. an entry in the existing night debug tools or a context menu on EndingController), so I can test it without playing three nights.

Verify in Play mode in English and Vietnamese: the whole ending from the 6:00 screen to the main menu. Screenshots of: the empty bed with glass shards and colored ceiling light, The Truth line "You're still here.", the phone ringing, the end card (VI).
```

---

## Notes for you (not for Claude Code)

- **Sounds to add after Prompt B and C:** jumpscare sting (one per monster or one shared), 6 AM chime, phone vibration buzz. Free sources: freesound.org, pixabay.com/sound-effects.
- **Editing the text:** change lines in the "Dialogue Script" sheet, then ask Claude (in chat) to update Docs/Dialogue_Final.md from it before running Prompt A.
