"""Small keyframing + preview library used to animate the monsters (Claude, Dec 2026).
exec(open(path).read(), ns) inside Blender. Uses a text block 'base_pose' (json: bone -> [loc, quat])."""
import bpy, math, mathutils, json, os

OUT = r'G:\Unity Project\The Corpse Beside My Bed\Art\Monsters\AnimPreview'


def smooth(t): return t * t * (3 - 2 * t)


def interp(keys, f):
    if f <= keys[0][0]: return keys[0][1]
    for (f0, v0, _), (f1, v1, e) in zip(keys, keys[1:]):
        if f0 <= f <= f1:
            t = (f - f0) / max(1e-6, (f1 - f0))
            t = smooth(t) if e == 's' else (1 - (1 - t) ** 3 if e == 'snap' else t)
            return tuple(a + (b - a) * t for a, b in zip(v0, v1))
    return keys[-1][1]


def holds(pts, end):
    """pts: [(snap_start, snap_end, value), ...]; first entry is the start pose. Hold, then snap."""
    keys = [(1, pts[0][2], 's')]
    for s, e, v in pts[1:]:
        keys.append((s, keys[-1][1], 's')); keys.append((e, v, 'snap'))
    keys.append((end, keys[-1][1], 's'))
    return keys


def save_base(rig, action_name=None, frame=1):
    sc = bpy.context.scene
    if action_name: rig.animation_data.action = bpy.data.actions[action_name]
    sc.frame_set(frame); bpy.context.view_layer.update()
    base = {b.name: (list(b.location), list(b.rotation_quaternion)) for b in rig.pose.bones}
    t = bpy.data.texts.get('base_pose') or bpy.data.texts.new('base_pose'); t.from_string(json.dumps(base))


def base_pose():
    return json.loads(bpy.data.texts['base_pose'].as_string())


def build(rig, action_name, length, spec, waves=None, loc_spec=None):
    pb = rig.pose.bones; base = base_pose()
    act = bpy.data.actions.get(action_name)
    if act: bpy.data.actions.remove(act)
    act = bpy.data.actions.new(action_name); act.use_fake_user = True
    rig.animation_data_create(); rig.animation_data.action = act
    for f in range(1, length + 2):
        for bn, (bl, bq) in base.items():
            b = pb[bn]; e = [0.0, 0.0, 0.0]
            if bn in spec:
                v = interp(spec[bn], f); e = [e[i] + v[i] for i in range(3)]
            if waves and bn in waves:
                for (axis, amp, period, phase) in waves[bn]:
                    e['XYZ'.index(axis)] += amp * math.sin(2 * math.pi * ((f - 1) / period) + phase)
            b.rotation_quaternion = mathutils.Quaternion(bq) @ mathutils.Euler([math.radians(x) for x in e]).to_quaternion()
            l = mathutils.Vector(bl)
            if loc_spec and bn in loc_spec: l = l + mathutils.Vector(interp(loc_spec[bn], f))
            b.location = l
            b.keyframe_insert('rotation_quaternion', frame=f); b.keyframe_insert('location', frame=f)
    sc = bpy.context.scene; sc.frame_start = 1; sc.frame_end = length
    return act


def aim_delta(rig, bone, world_dir=None, frame=1, target=None):
    """Euler delta (deg, relative to base pose) that makes `bone` point along world_dir (or at world point `target`)."""
    sc = bpy.context.scene; sc.frame_set(frame); bpy.context.view_layer.update()
    pbn = rig.pose.bones[bone]; base = base_pose()
    m = pbn.matrix.copy()
    if target is not None:
        head_w = rig.matrix_world @ m.translation
        world_dir = mathutils.Vector(target) - head_w
    d = (rig.matrix_world.inverted().to_3x3() @ mathutils.Vector(world_dir)).normalized()
    cur = m.to_3x3().col[1].normalized()
    R = cur.rotation_difference(d).to_matrix().to_4x4()
    newm = mathutils.Matrix.Translation(m.translation) @ R @ m.to_3x3().to_4x4()
    loc = rig.convert_space(pose_bone=pbn, matrix=newm, from_space='POSE', to_space='LOCAL')
    dq = mathutils.Quaternion(base[bone][1]).inverted() @ loc.to_quaternion()
    return tuple(math.degrees(a) for a in dq.to_euler('XYZ'))


def camera():
    sc = bpy.context.scene
    cam = bpy.data.objects.get('PreviewCam')
    if not cam:
        cd = bpy.data.cameras.new('PreviewCam'); cam = bpy.data.objects.new('PreviewCam', cd); sc.collection.objects.link(cam)
    cam.data.lens = 50; sc.camera = cam
    sc.render.engine = 'BLENDER_WORKBENCH'
    sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_shadows = False; sh.show_cavity = True
    return cam


def render_frames(prefix, frames, views, res=(260, 300)):
    """views: dict name -> (camera_pos, look_at)"""
    sc = bpy.context.scene; cam = camera()
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
    files = []
    for v, (p, t) in views.items():
        cam.location = p; d = mathutils.Vector(t) - mathutils.Vector(p); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        for f in frames:
            sc.frame_set(f); sc.render.filepath = os.path.join(OUT, f'{prefix}_{v}_f{f:03d}.png')
            bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
    return files
