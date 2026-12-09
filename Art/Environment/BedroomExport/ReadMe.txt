Bedroom export for Blender (from Unity 6000.4.1f1, 2026-12-10 01:44)
Made by Tools > Bedroom Prototype > Export Room For Blender (RoomExportProbe, Night 1 in play mode).

Coordinates: Blender (x, y, z) = (-unity.x, -unity.z, unity.y), metres. Vertices and normals are already converted.
This mirrors one axis, so every triangle's winding is reversed. Import with Forward = Y, Up = Z (no extra rotation), scale 1.
Unity +Z (forward) becomes Blender -Y; Unity +Y (up) becomes Blender +Z.

Bedroom_Static.obj/.mtl  every visible mesh of the night bedroom (door and window closed, corpse in its Night 1 pose, skinned meshes baked).
                         One object per GameObject, named by hierarchy path (spaces -> _, repeats get #2). Kd = base color, map_Kd = absolute texture path.
                         Left out: monsters, the player body, UI/canvas and TextMeshPro text, particles, lights.
Bedroom_Refs.obj/.mtl    REF_Ears_Listening, REF_Eyes_Stare, REF_Mouth_Exposed baked in game at those states, the same frame as their screenshot.
Bedroom_Anchors.json     cameras (bed, blanket, and the exact camera of every screenshot), door/window/under-bed anchors, monster model instances, lights.
Screenshots              Development/Export/*.png, retro OFF, hints OFF, 1920x1080.
                         empty_room.png uses the bed camera at rest; the monster shots aim at the monster (see screenshots[] in the JSON).

Notes:
- In ears_listening.png the door is open and in eyes_stare.png the window is open; the static OBJ has both closed (open angles are in the JSON).
- The window faceTarget bounds in the JSON are from the eyes_stare.png frame; the faceTarget transform entry is read at the end of the run (hidden pose).
- Live transforms (door visual/head, window visual/head/faceTarget, under-bed visualRoot/head) are where each monster was at the end of the run; use the anchors, the REFs and the screenshot cameras to line things up.
- Kd is the material color as Unity stores it (sRGB); textures keep their own colour space.

Skipped: nothing
