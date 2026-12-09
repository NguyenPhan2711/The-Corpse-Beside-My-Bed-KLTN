# The Corpse Beside My Bed — notes for Claude Code

Graduation project (Duy Tân University) by Phan Trung Nguyên. PS1/PS2-style psychological horror, Unity 6 (6000.4.1f1), URP 17.4.0.
Story: a student wakes beside a stained-glass corpse (a metaphor for depression). 3 mornings + 3 nights, one fixed ending.
- Day 1 morning: laptop chats (Mom, Khoa, Vy) + talks with The Truth. Day 2: torn-drawing puzzle. Day 3: prying the glass off the corpse's face. (Docs/Dialogue_Final.md, Docs/Dialogue_Puzzles.md)
- Nights: 5 minutes each. Ears at the door (hold R = hold breath), Eyes at the window (F = torch), Mouth under the bed (Space = blanket), Night 3 the corpse (hold Q while looking at it).

## When the user types "next"
1. Open `Docs/Tasks/NEXT.md` and take the FIRST task not marked [x]. If its "Skip if" condition is already true (check git log), mark it [x] with a note and move on.
2. Do that ONE task exactly as written, following the rules below.
3. Commit with the message given in the task, then mark the task [x] in NEXT.md with the commit hash.
4. Add the report to the TOP of `Docs/Tasks/REPORT.md`.
5. In chat reply only: task name, commit hash, "Report written". If something blocks you or needs the user's decision, stop, write it in REPORT.md and say so.

## Working rules
- Work in small steps and commit after each task.
- Write a short report (under 15 lines) at the TOP of `Docs/Tasks/REPORT.md`: date, task name, commit hash, what changed, anything the user must decide. Put questions there instead of guessing on big decisions.
- All player-facing text lives in the Localization tables (EN + VI). Never hard-code text; read keys from the tables.
- On-screen instructions/objectives follow the Hints setting (hidden when off). Debug tools go behind Developer mode (F1, Editor/dev builds only).
- UI style: pixel, Tiny5 font, no computer-window look (Docs/UI_Pixel_Mockup.png).
- Art files (FBX, textures under Assets/BedroomPrototype/Characters, Art/*.blend) are often updated from outside Unity by the user's Claude chat via Blender. Let them re-import; don't rebuild or re-export them yourself unless a task says so. Keep object names (CorpseSkin, Glass_Day1, Glass_Day2, FaceGlass_00..11, etc.).

## Save usage (important)
- Do NOT run all check suites. Run only the suites named in the task, or the ones covering code you changed.
- Screenshots: save to `Development/<Topic>/`, retro filter ON unless the task says otherwise. Don't open/read them unless something looks wrong.
- Keep reports short. No long summaries in chat.
