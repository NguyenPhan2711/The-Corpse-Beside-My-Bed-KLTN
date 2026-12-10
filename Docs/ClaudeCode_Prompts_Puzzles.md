# Claude Code prompts — Day 2 and Day 3 activities

Run P1 first, check it, then P2. Use Sonnet. Each prompt commits on its own.

## P1 — Day 2: the torn drawing

```
New Day 2 morning activity: find the 6 torn pieces of a childhood crayon drawing and put it back together. Text, order and keys are in Docs/Dialogue_Puzzles.md, section "DAY 2". Add all its keys (EN/VI) to the Morning and GameUI tables first; always read text from the tables.

First: git commit any pending changes as "Before Day 2 puzzle". Work in small steps.

Art (already in the project): Assets/BedroomPrototype/Gameplay/Puzzles/Art/
- ChildDrawing.png (full drawing, 1200x900)
- ChildDrawing_Piece0..5.png (torn pieces with transparent edges)
- ChildDrawing_Pieces.json (each piece's x, y, w, h in the full image, origin top-left)
Import as Sprites, Point filter, no compression.

0. Cleanup: laptop chats now exist on Day 1 ONLY (Docs/Dialogue_Final.md was updated). Delete the Day 2 and Day 3 chat sequences/assets and remove every chat.d2.* and chat.d3.* key and day2.talk1.* from the Morning table. On Day 2 and 3 the laptop opens to "chat.none" (No new messages) and is not an objective. Re-import the changed Truth lines from Dialogue_Final.md: day2.talk3, day2.talk5, day3.talk3. Remove the conditional-history-line code only if nothing on Day 1 uses it. Update any check that expects Day 2/3 chats.

1. Day 2 flow (Day 1 unchanged):
   - After "[E] Get up", a small paper scrap lies on the floor next to the bed (piece 0). Looking at it shows d2.find.first and d2.find.more; picking it up starts objective.findPieces (count {0}/6).
   - Place the other 5 as small flat paper scraps at existing spots: under the bed edge (d2.find.bed), in/next to the bin (d2.find.bin), in the desk drawer or on the desk shelf if there is no drawer (d2.find.drawer), behind the laptop (d2.find.laptop), on the windowsill (d2.find.window). Each shows its line when picked up. After the 6th: d2.find.all, objective → objective.assemble.
   - At the desk: prompt.assemble opens the assembly view.
2. Assembly view (pixel UI style, Tiny5):
   - The paper outline is shown faintly on a dark desk background; the 6 pieces are scattered around it, some rotated 90/180/270.
   - Drag with the left mouse button, right-click rotates 90°. A piece snaps when it is near its correct spot AND correctly rotated (use the JSON rects). Snapped pieces lock.
   - Show puzzle.help at the bottom (follows the Hints setting).
   - When all 6 are placed: short paper sound (AudioClip field, may be empty), keep the finished drawing on screen while d2.done.line0–3 play, then close the view.
3. Then The Truth reacts with d2.truth1–3 (same talk format as the other mornings: line + two replies, both continue), then the normal Day 2 talks starting at day2.talk2 (skip talk1). Then go to bed → Night 2 as before.
4. Developer mode (F1): add "Day 2: give all pieces" and "Day 2: complete puzzle".

Verify lightly: play Day 2 once in English from waking to bed, and once in Vietnamese only through the assembly view. Run NarrativePlayModeChecks only (update it if the Day 2 flow change breaks it). Save 3 screenshots to Development/Puzzles/ (a piece on the floor, the assembly view half done, the finished drawing), retro filter ON. Commit: "Day 2: torn drawing puzzle". Report in under 15 lines.
```

## P2 — Day 3: taking the glass off his face

```
New Day 3 morning activity: the player pries the 12 glass pieces off the corpse's face. Text, order and keys are in Docs/Dialogue_Puzzles.md, section "DAY 3". Add all its keys (EN/VI) to the Morning and GameUI tables first; always read text from the tables.

First: git commit any pending changes as "Before Day 3 activity". Work in small steps.

1. Day 3 flow:
   - Wake up → the normal Day 3 talks with The Truth (day3.talk1–7) → d3.pry.intro0, d3.pry.intro1 → objective.findTool.
   - A metal ruler lies on the desk (simple thin box if there is no prop). prompt.takeRuler → d3.pry.ruler → objective.removeGlass ({0}/12) and prompt.sitBed at the corpse's side of the bed.
   - Sitting down moves the camera to a fixed close-up looking down at the corpse's face (smooth move, no walking during the activity; Esc pause still works).
2. Prying mechanic (FaceGlass_00..11 on the corpse):
   - Hovering a piece highlights its edge. Hold LMB on it to wedge the ruler in, then move the mouse back and forth to loosen it. Progress per piece takes about 2–4 s of steady movement.
   - Unease meter: moving the mouse too fast fills it (heartbeat, vignette, slight camera shake). When it is full the hands shake and progress stops; show d3.pry.calm and prompt.calm, holding R (the same breath input as at night) calms it down. There is NO fail state and no injury.
   - A loosened piece pops off: switch it to Corpse_FaceGlassCracked, let it tip and fall onto the sheet (reuse the existing piece fall/fade from the old Night 3 intro), then hide it. Small glass sound (AudioClip field, may be empty).
   - Thoughts after piece 1 (d3.pry.first), 4 (d3.pry.quiet) and 8 (d3.pry.jaw).
   - After the 12th: hold on the bare face, d3.reveal.line0–2, then return the camera to standing; The Truth says d3.truth.after; objective → go to bed.
3. Corpse stages: the face glass now comes off in this Day 3 activity, not at night. Update CorpseGlassReveal: FaceGlass pieces are visible on Day 1, Day 2 and Day 3 until the activity is done; from then on (and for Night 3, retries of Night 3 and the ending) the face is bare. Remove the glass-breaking part of the Night 3 intro; the night clock starts right after the intro text. Restarting Day 3 puts all 12 pieces back.
4. Developer mode (F1): add "Day 3: remove all face glass".

Verify lightly: play Day 3 once in English from waking to bed (including one Unease → breathe cycle), then Night 3 start once to check the face is bare. Run NarrativePlayModeChecks and CorpseCoordinationChecks only (update them for the new stage rule). Save 3 screenshots to Development/Puzzles/ (close-up with some pieces removed, Unease full, bare face), retro filter ON. Commit: "Day 3: pry the face glass". Report in under 15 lines.
```
