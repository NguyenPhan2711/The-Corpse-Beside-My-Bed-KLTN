# Sound credits – The Corpse Beside My Bed

All sounds in `Assets/BedroomPrototype/Audios/{Ambience,Player,Story,UI}` were added on 2026-12-09. Files are 44.1 kHz mono 16-bit WAV (Unity compresses them on import). Loops have a crossfaded seam built in.

**Sources**

- **Freesound.org recordings** reached through the ESC-50 dataset (K. J. Piczak, “ESC: Dataset for Environmental Sound Classification”, ACM Multimedia 2015, https://github.com/karolpiczak/ESC-50). ESC-50 lists the original Freesound author and licence of every clip; only clips whose original is **CC0 or CC-BY** were used.
- **Red Eclipse** game sounds (https://github.com/redeclipse/sounds), themselves built from Freesound recordings – CC-BY / CC-BY-SA.
- **Kenney – Interface Sounds 1.0** (https://kenney.nl/assets/interface-sounds) – CC0.
- **Synthesised** in Python/numpy for this project (room tone, heartbeat, phone buzz, chime, stings, paper, blanket) – own work, CC0.

| File | Length | Loop | Source | Author | Licence | Link | Use / changes |
|---|---:|:-:|---|---|---|---|---|
| `Ambience/Amb_RoomTone_Night_Loop.wav` | 60.0 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Quiet bedroom air + 50 Hz electrical hum. Base layer for every night, 2D, loop. |
| `Ambience/Amb_RoomTone_Day_Loop.wav` | 60.0 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Daytime room air, no hum. Base layer for mornings, loop. |
| `Ambience/Amb_Rain_Window_Loop.wav` | 19.0 s | ✓ | ESC-50 3-157149-A-10.wav + ESC-50 1-50060-A-10.wav + ESC-50 4-181286-A-10.wav + ESC-50 1-26222-A-10.wav + ESC-50 5-198321-A-10.wav | klangfabrik, vibe_crc, asbestos bill, Walter_Odington, schafferdavid | CC0 | http://www.freesound.org/people/klangfabrik/sounds/157149/ / http://www.freesound.org/people/vibe_crc/sounds/50060/ / http://www.freesound.org/people/asbestos%20bill/sounds/181286/ / http://www.freesound.org/people/Walter_Odington/sounds/26222/ / http://www.freesound.org/people/schafferdavid/sounds/198321/ | Rain outside the window (lowpassed so it sounds behind glass). Night 3 / optional, 3D at window, loop. |
| `Ambience/Amb_Wind_Outside_Loop.wav` | 51.83 s | ✓ | Red Eclipse sounds/ambience/windy.ogg | Quinton "quin" Reeves, Alex "blackshoe" Anguix (Red Eclipse) | CC-BY-SA 4.0 | https://github.com/redeclipse/sounds | Wind outside, 3D at window, loop. Changed: filtered, loop crossfade. |
| `Ambience/Amb_Electronic_Night_Loop.wav` | 61.0 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Quiet electronic night bed (replaces the crickets, 2026-12-09; v2 much softer): low 50 Hz hum, dark slow-beating drone, one faint low tonal swell per minute. All nights, loop. |
| `Ambience/Amb_ClockTick_Loop.wav` | 9.5 s | ✓ | ESC-50 1-42139-A-38.wav | fauxpress | CC0 | http://www.freesound.org/people/fauxpress/sounds/42139/ | Wall clock ticking, 3D on the wall clock, loop. 4 ticks, loop cut on tick onsets |
| `Ambience/Amb_Morning_Outside_Loop.wav` | 66.26 s | ✓ | Red Eclipse distant_cars.ogg (from Freesound) + synthesised breeze | fresco & WIM (Freesound 34522/34523/26173) | CC-BY | https://github.com/redeclipse/sounds/blob/master/ambience/readme.txt | Far traffic + soft breeze through the window, mornings only, loop. Birds removed 2026-12-09. |
| `Ambience/Amb_FloorCreak_01.wav` | 3.99 s |  | ESC-50 clip 3-101381-B-33.wav ← Freesound “Creaking Floorboard.wav” | Benboncan | CC-BY | http://www.freesound.org/people/Benboncan/sounds/101381/ | Random house-settling creak, play rarely at random 3D points (hallway). |
| `Ambience/Amb_DoorCreak_Far.wav` | 2.13 s |  | ESC-50 clip 4-107120-A-33.wav ← Freesound “CrDr_005.wav” | tec studios | CC0 | http://www.freesound.org/people/tec%20studios/sounds/107120/ | Distant door creak, muffled. Random scare ambience, NOT the monster door. |
| `Ambience/Amb_Thunder_Far.wav` | 5.0 s |  | ESC-50 clip 4-161519-A-19.wav ← Freesound “20120720Thunder.wav” | daveincamas | CC0 | http://www.freesound.org/people/daveincamas/sounds/161519/ | Far thunder for Night 3 with the rain loop. |
| `Player/Heartbeat_Calm_Loop.wav` | 6.67 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | 72 BPM, 8 beats, seamless loop. 2D. Use while holding breath / low fear. |
| `Player/Heartbeat_Fast_Loop.wav` | 5.81 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | 124 BPM, 12 beats, seamless loop. 2D. Use when a threat is close / breath running out. |
| `Player/Breath_In.wav` | 0.62 s |  | ESC-50 clip 2-54961-A-23.wav ← Freesound “Breath Human Sci.wav” | cidchili | CC0 | http://www.freesound.org/people/cidchili/sounds/54961/ | Quick sharp inhale at the start of holding breath (cut from 3.15 s, 2026-12-10). 2D. |
| `Player/Breath_Out.wav` | 0.71 s |  | ESC-50 clip 2-54962-A-23.wav ← Freesound “Breath human Sci2.wav” | cidchili | CC0 | http://www.freesound.org/people/cidchili/sounds/54962/ | Quick exhale when letting go (cut from 2.63 s, 2026-12-10). 2D. |
| `Player/Breath_Gasp.wav` | 0.75 s |  | ESC-50 clip 2-54961-A-23.wav ← Freesound “Breath Human Sci.wav” | cidchili | CC0 | http://www.freesound.org/people/cidchili/sounds/54961/ | Sharp short gasp made from the inhale (sped up 1.6x, pitched up). Breath ran out / startled. 2D. Check by ear. |
| `Player/Torch_On.wav` | 0.22 s |  | ESC-50 4-195305-A-31.wav ← Freesound “Computer Mouse Clicks” | YOH | CC0 | http://www.freesound.org/people/YOH/sounds/195305/ | Flashlight clicky switch: press + release (real click recording, thickened with a lower copy). 2D. Updated 2026-12-09. |
| `Player/Torch_Off.wav` | 0.2 s |  | ESC-50 4-195305-A-31.wav ← Freesound “Computer Mouse Clicks” | YOH | CC0 | http://www.freesound.org/people/YOH/sounds/195305/ | Flashlight click off: same switch, a little lower. 2D. Updated 2026-12-09. |
| `Player/Torch_Empty.wav` | 0.34 s |  | ESC-50 4-195305-A-31.wav ← Freesound “Computer Mouse Clicks” | YOH | CC0 | http://www.freesound.org/people/YOH/sounds/195305/ | Dead battery: two dull clicks, no light (pitched down, lowpassed). 2D. Updated 2026-12-09. |
| `Player/Blanket_Rustle_Up.wav` | 1.15 s |  | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Pulling the blanket over the head: soft cotton-on-cotton rub, ~8 dB quieter than before. 2D. Updated 2026-12-09. |
| `Player/Blanket_Rustle_Down.wav` | 0.85 s |  | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Lowering the blanket: shorter, softer fabric rub. 2D. Updated 2026-12-09. |
| `Story/Paper_PickUp.wav` | 0.55 s |  | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Picking up a torn drawing piece (Day 2). 3D at the piece or 2D. |
| `Story/Paper_Place.wav` | 0.27 s |  | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Laying a piece on the desk / snapping into place. 2D. |
| `Story/Puzzle_Snap.wav` | 0.2 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Piece snaps into its correct slot (soft). 2D. |
| `Story/Glass_Pry_Strain.wav` | 0.78 s |  | ESC-50 clip 5-173568-A-33.wav ← Freesound “creaking door.wav” | Bratok999 | CC0 | http://www.freesound.org/people/Bratok999/sounds/173568/ | Ruler pushing under a glass piece – a strained creak (door creak pitched up 35%). Loop-able if you fade it; play while R/pry is held (Day 3). |
| `Story/Glass_Crack.wav` | 0.35 s |  | ESC-50 clip 5-233605-A-39.wav ← Freesound “Breaking Glass #3.wav” | Agaxly | CC0 | http://www.freesound.org/people/Agaxly/sounds/233605/ | First 0.35 s of a glass break = a sharp crack. Glass piece starts to give (Day 3). |
| `Story/Glass_Pop.wav` | 0.13 s |  | Kenney Interface Sounds glass_003 + synthesised thump | Kenney (kenney.nl) / generated | CC0 | https://kenney.nl/assets/interface-sounds | A glass piece pops free of the skin (Day 3). |
| `Story/Glass_Shatter_Small.wav` | 0.84 s |  | ESC-50 clip 5-233607-A-39.wav ← Freesound “Breaking Glass #1.wav” | Agaxly | CC0 | http://www.freesound.org/people/Agaxly/sounds/233607/ | Glass piece falls and breaks (face glass falling, ending shards). |
| `Story/Glass_Tink_01.wav` | 0.29 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Tiny glass touch – loose shards on the bed, hover over a piece. |
| `Story/Glass_Tink_02.wav` | 0.13 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Tiny glass touch – loose shards on the bed, hover over a piece. |
| `Story/Phone_Buzz.wav` | 1.66 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Phone vibrating on a wooden desk, double buzz + gap (loopable as a ring). 3D at the phone. |
| `Story/Laptop_Typing_Loop.wav` | 4.5 s | ✓ | ESC-50 clip 3-154781-A-32.wav ← Freesound “Keyboard Typing.wav” | jpkweli | CC0 | http://www.freesound.org/people/jpkweli/sounds/154781/ | Keyboard typing while the player's reply is being written (Day 1). Loop, 3D at laptop. |
| `Story/Laptop_Message_In.wav` | 0.56 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | New chat message arrives on the laptop. 3D at laptop. |
| `Story/Laptop_Message_Send.wav` | 0.38 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Player sends a reply. 3D at laptop. |
| `Story/Alarm_Clock_Morning.wav` | 4.12 s |  | ESC-50 clip 5-223176-A-37.wav ← Freesound “Generic Alarm Clock” | Yoyodaman234 | CC0 | http://www.freesound.org/people/Yoyodaman234/sounds/223176/ | Alarm clock at the start of each morning (after 6 AM). |
| `Story/Chime_6AM.wav` | 4.6 s |  | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Night survived – 4-note soft bell (E5 C5 G4 C5). 2D. |
| `Story/Jumpscare_Sting.wav` | 1.8 s |  | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Loud attack / game-over sting: screech + noise burst + sub boom. 2D. Play with the attack screen. LOUD – keep volume ≤ 0.8. |
| `Story/Ending_Drone_Loop.wav` | 37.0 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Low uneasy drone under the ending / The Truth reveal. 2D, loop. |
| `Story/Truth_Reveal_Sting.wav` | 3.5 s |  | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Soft diminished chord – drawing completed (Day 2) / face revealed (Day 3). 2D. |
| `Story/Door_Bang.wav` | 0.55 s |  | ESC-50 2-133889-A-30 ← Freesound “Large wood door Knocking” + ESC-50 2-118624-A-30 ← Freesound “Door Open and Close - Close Mic” | aroth4; E-Audio | CC0 | http://www.freesound.org/people/aroth4/sounds/133889/ ; http://www.freesound.org/people/E-Audio/sounds/118624/ | Heavy door bang: one big wood knock pitched down 0.8 + a real door-slam transient (2026-12-10, replaces the cut from AgressiveKnocking.mp3, whose licence is unknown). Door thrown open / slammed shut. 3D at the door. |
| `Story/Door_Slam.wav` | 0.9 s |  | ESC-50 2-133889-A-30 ← Freesound “Large wood door Knocking” + ESC-50 4-195305-A-31 ← Freesound “Computer Mouse Clicks” + synthesised air push and room boom | aroth4; YOH; generated | CC0 | http://www.freesound.org/people/aroth4/sounds/133889/ ; http://www.freesound.org/people/YOH/sounds/195305/ | Door slammed shut: air push, heavy thud, latch click, the door rattling in its frame, low boom (2026-12-10). 3D at the door. |
| `UI/UI_Click.wav` | 0.11 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Menu sound (click_001.wav). 2D. |
| `UI/UI_Hover.wav` | 0.06 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Menu sound (select_001.wav). 2D. |
| `UI/UI_Back.wav` | 0.09 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Menu sound (back_002.wav). 2D. |
| `UI/UI_Toggle.wav` | 0.16 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Menu sound (toggle_001.wav). 2D. |
| `UI/UI_Pause_Open.wav` | 0.32 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Menu sound (open_002.wav). 2D. |
| `UI/UI_Pause_Close.wav` | 0.33 s |  | Kenney “Interface Sounds” 1.0 | Kenney (kenney.nl) | CC0 | https://kenney.nl/assets/interface-sounds | Menu sound (close_002.wav). 2D. |
| `Story/Corpse_Jumpscare.wav` | 1.4 s |  | Made from `Story/Door_Slam.wav` (low-passed boom) + `Story/Glass_Shatter_Small.wav` (pitched down) + synthesised sub drop, screech cluster and noise hit | aroth4; Agaxly; generated | CC0 | http://www.freesound.org/people/aroth4/sounds/133889/ ; http://www.freesound.org/people/Agaxly/sounds/233607/ | Night 3 corpse jumpscare sting on Surrender: boom + breaking glass + dissonant screech, 0.3 s fade (2026-12-11). 2D, loud. |
| `Story/Corpse_Tug.wav` | 0.45 s |  | Made from `Story/Glass_Pry_Strain.wav` (pitched down 38 %) + `Player/Blanket_Rustle_Up.wav` (sped up) + synthesised thump | Bratok999; generated | CC0 | http://www.freesound.org/people/Bratok999/sounds/173568/ | Corpse yanks the player during the struggle: joint creak, sheet drag, small thump (2026-12-11). 3D at the corpse's hand. |
| `UnderTheBedMonster/Mouth_Exposed.wav` | 6.0 s | ✓ | Synthesised (numpy) | Phan Trung Nguyên / generated | CC0 (own work) | – | Under-bed monster (Mouth): clean, dry teeth chatter in random gestures (single clacks, flams, triplets, short rattles) with slower random gaps (never more than ~0.4 s), loudness and pitch per hit, plus three faint bursts of tonal teeth-grinding creaks; no noise layers. Seamless loop starting on the loudest clack. Loops from the moment it is fully out (the cue to pull the blanket) until the defense ends; silence = it has gone. Works with Hints off. 3D at the monster, `exposed` slot of UnderBedNight1–3 (2026-12-12). |

## Credit lines (for the in-game Credits screen)

- “raininwoods.aiff” by klangfabrik (freesound.org) – CC0 – via ESC-50
- “rain_session_27sec_2006.wav” by vibe_crc (freesound.org) – CC0 – via ESC-50
- “Wind and Sprinkling Rain” by asbestos bill (freesound.org) – CC0 – via ESC-50
- “medium heavey rain.wav” by Walter_Odington (freesound.org) – CC0 – via ESC-50
- “rain.wav” by schafferdavid (freesound.org) – CC0 – via ESC-50
- Red Eclipse sounds/ambience/windy.ogg – Quinton "quin" Reeves, Alex "blackshoe" Anguix (Red Eclipse) – CC-BY-SA 4.0
- “Old Scots Clock - Ticking.wav” by fauxpress (freesound.org) – CC0 – via ESC-50
- Red Eclipse distant_cars.ogg (from Freesound) – fresco & WIM (Freesound 34522/34523/26173) – CC-BY
- “Creaking Floorboard.wav” by Benboncan (freesound.org) – CC-BY – via ESC-50
- “CrDr_005.wav” by tec studios (freesound.org) – CC0 – via ESC-50
- “20120720Thunder.wav” by daveincamas (freesound.org) – CC0 – via ESC-50
- “Breath Human Sci.wav” by cidchili (freesound.org) – CC0 – via ESC-50
- “Breath human Sci2.wav” by cidchili (freesound.org) – CC0 – via ESC-50
- Interface sounds by Kenney (kenney.nl) – CC0
- “Computer Mouse Clicks” by YOH (freesound.org) – CC0 – via ESC-50
- “Large wood door Knocking” by aroth4 (freesound.org) – CC0 – via ESC-50
- “Door Open and Close - Close Mic” by E-Audio (freesound.org) – CC0 – via ESC-50
- “creaking door.wav” by Bratok999 (freesound.org) – CC0 – via ESC-50
- “Breaking Glass #3.wav” by Agaxly (freesound.org) – CC0 – via ESC-50
- “Breaking Glass #1.wav” by Agaxly (freesound.org) – CC0 – via ESC-50
- “Keyboard Typing.wav” by jpkweli (freesound.org) – CC0 – via ESC-50
- “Generic Alarm Clock” by Yoyodaman234 (freesound.org) – CC0 – via ESC-50
- ESC-50 dataset: K. J. Piczak, 2015.
- All other sounds synthesised for this game by Phan Trung Nguyên.

CC-BY and CC-BY-SA need the credit line. For the CC-BY-SA file (Amb_Wind_Outside_Loop), share the edited WAV itself under CC-BY-SA if you ever give it away separately. This does not affect the game.