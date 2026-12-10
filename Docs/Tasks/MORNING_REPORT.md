# Morning report – night of 8→9 Dec 2026

## What's done

1. **Sounds (44 new files)** are in `Assets/BedroomPrototype/Audios/`:
   - Ambience (10), Player (10), Story (18), UI (6).
   - `Audios/CREDITS_Audio.md` lists every file: what it's for, its source, author, licence, link and what I changed.
   - Your 7 monster sounds were not touched.
2. **Two new tasks in `Docs/Tasks/NEXT.md`:**
   - **T7:** skip the intro and all dialogue.
   - **T8:** wire up all the new sounds, plus a Credits page.
   - T1, T2 and T6 are marked [x] because you said they're done.
   - T4 and T5 now have "Skip if" lines and notes.
3. **Thesis rebuilt to the faculty template (TMG):** `KhoaLuan_PhanTrungNguyen_TMG.docx`, 90 pages.
   - New front matter: Tóm tắt + Abstract, Danh mục hình, Danh mục bảng.
   - New Chương 1.1 (game design theory and MDA).
   - Chương 2 is now a GDD.
   - New Chương 3.3 (how the core systems are coded).
   - New Chương 4 (testing and evaluation), including your teacher's feedback and what changed.
   - Phụ lục A–D (GDD, install guide, player survey, sound licences).
   - The content is updated for: 5-minute nights, the Day 2 puzzle, Day 3 prying, Day 1-only chats, the ending and the sounds.
4. **Standalone GDD:** `GDD_TheCorpseBesideMyBed.docx`, 4 pages, in the same 12-section layout as the sample GDD you were sent.

## What you do this morning

1. Open Unity and let it import the WAVs.
2. In Claude Code, type `next`. It starts at **T3** (lighting), then T4, T5, T7, T8. One `next` per task.
3. Open the thesis in Word. When it asks to **update fields**, click Yes. The table of contents and the figure/table lists stay empty until you do.
4. Fill the yellow placeholders (screenshots, PC specs, FPS, playtest results).
5. **Listen to these and tell me if any are wrong:**
   - Breath_In / Breath_Out: I guessed which is the inhale from the sound spectrum.
   - Breath_Gasp.
   - Glass_Pry_Strain.
   - The house creaks: do they sound like the door monster?

## Decisions I made and why

| Decision | Why |
|---|---|
| Recorded sounds came from Freesound **through the ESC-50 dataset on GitHub**, not freesound.org directly | My machine can't reach freesound.org (blocked), and downloading from Freesound needs your login. ESC-50 is 2000 real Freesound clips with each clip's author and licence listed, so they are still Freesound sounds. |
| I only used clips whose original licence is CC0 or CC-BY | I skipped NC (non-commercial) and Sampling+ clips so you're safe even if you put the game on itch.io later. CC-BY clips need a credit line, which is ready in CREDITS_Audio.md and in T8's Credits page. |
| Some sounds are synthesised (room tone, heartbeat, phone buzz, 6 AM chime, jumpscare, paper, blanket, ending drone) | There was no clean CC0 source I could reach. Synthesised sounds are your own work, so there are no licence issues. |
| WAV, mono, 44.1 kHz | Unity compresses them on import. WAV loops seamlessly, while MP3/OGG can click at the loop point. Mono keeps 3D placement correct. |
| ESC-50 clips are only 5 s, so some loops are short (crickets 12 s, rain 19 s) | Good enough for now. `Docs/Audio_Freesound_Upgrades.md` lists longer CC0 recordings on Freesound you can download and drop in **under the same file name**, so nothing breaks. |
| House creaks never play within 20 s of a monster cue (in T8) | Otherwise players would mistake them for the Ears monster, which isn't fair. |
| **Skip = hold Tab 0.8 s**, plus Settings → "Story scenes: Play / Skip" (T7) | A tap could skip by accident. Holding is a common pattern. The Settings option is for your demo to the teacher and for replays. Tab is already the night-intro skip key. |
| Skipping picks the **first choice** in every dialogue and chat, and still runs every event (to its end state) | Story flags and the corpse state then come out the same as if you'd watched it, so later scenes and Night 3 don't break. |
| The end card can't be skipped | It's the ending, and skipping it would look like a bug. |
| Thesis now uses **4 chapters** (CHƯƠNG 1–4, arabic numbers) and puts Lời cam đoan before Lời cảm ơn | That is exactly the TMG template. The CNPM sample is a general software template; the TMG one is for game theses, so I followed TMG. Page size and margins already matched the faculty sample. |
| New references [22]–[29] (MDA paper, Schell, Fullerton, ESC-50, Freesound, Kenney, Red Eclipse, Perron) | The template asks for game-design theory, and the sounds need citing. All are real publications or sites. |
| Room layout diagram (Hình 2.3) is drawn from memory | I couldn't screenshot the Unity scene. There is a yellow note to check that the door, window and desk positions match. |
| I did **not** run Claude Code automatically | Without you there, I can't type into VS Code or the terminal: computer use only allows clicking there, and Unity can't be reached from my side. Everything is queued so each step is one `next`. |
| I didn't touch any code, scene or Unity setting, and committed nothing to git | Those are Claude Code's jobs (T7/T8), so they get tested and committed properly. |

## Nothing critical happened

I didn't delete or overwrite anything of yours except NEXT.md, which I changed on purpose (marked tasks done, added T7/T8).
