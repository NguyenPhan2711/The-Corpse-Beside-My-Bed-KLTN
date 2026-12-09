# Reports from Claude Code (newest first)

## 2026-12-09 — T3 Night lighting: readable monsters — d77e48a
- New `NightThreatLights`: each light fades in with its monster and out when it leaves. Door: warm hallway light behind the open door plus a warm rim on the head. Window: cold moonlight behind and to the side (outlines head and shoulders). Under the bed: a low cold light between its head and the player. Corpse: a small fill that follows its face while it reaches.
- Window monster had no eyes: added two small glowing eyes (dark and dim while it waits its turn). Under-bed monster got a row of slightly glowing teeth.
- Torch 2.2 → 3.0, cone 38° → 46°; detection cone unchanged. Night ambient +25 %. No tonemapping or post-processing was crushing the image (camera post is off).
- Settings → Brightness (60–160 %, default 100 % = old look) in the pause menu and the main menu; "brightness" key added to the Settings table (EN/VI).
- Screenshots: Development/Lighting/before_* and after_* (door, window, under-bed, corpse while holding Q), retro on.
- To check by eye: the door light also brightens the room a little while the door is open, and the under-bed light is fairly strong. Tune in BedroomGameplay → NightThreatLights.
- Also: T4 was already done (ff069a1), so I marked it [x].

