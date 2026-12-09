# Reports from Claude Code (newest first)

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

