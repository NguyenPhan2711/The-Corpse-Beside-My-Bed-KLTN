"""Frame-by-frame poser: deltas (deg, vs base_pose) + world targets (pelvis position, 2-bone arm/leg IK, look-at),
keyed on every frame. exec() inside Blender with animlib already loaded into the same namespace (needs base_pose, interp)."""
import bpy, math, mathutils, json
V=mathutils.Vector; Q=mathutils.Quaternion; M=mathutils.Matrix

def _set_pose_matrix(rig, pb, newm):
    loc = rig.convert_space(pose_bone=pb, matrix=newm, from_space='POSE', to_space='LOCAL')
    pb.rotation_quaternion = loc.to_quaternion(); return loc

def w2r(rig, p): return rig.matrix_world.inverted() @ V(p)
def d2r(rig, d): return (rig.matrix_world.inverted().to_3x3() @ V(d)).normalized()

def aim_axis(rig, bone, target_r, axis=1, up_r=None, up_axis=2):
    """rotate bone (pose space) so local `axis` points at rig-space point target_r; optionally keep local up_axis close to up_r."""
    pb = rig.pose.bones[bone]; m = pb.matrix.copy(); head = m.translation
    d = (V(target_r) - head).normalized()
    R3 = m.to_3x3().normalized()
    cur = R3.col[axis].normalized()
    R = cur.rotation_difference(d).to_matrix()
    R3n = R @ R3
    if up_r is not None:
        a = R3n.col[axis].normalized(); u = R3n.col[up_axis].normalized()
        want = V(up_r) - a * V(up_r).dot(a)
        if want.length > 1e-6:
            want.normalize(); uu = u - a * u.dot(a); uu.normalize()
            ang = math.atan2(a.dot(uu.cross(want)), uu.dot(want))
            R3n = Q(a, ang).to_matrix() @ R3n
    newm = M.Translation(head) @ R3n.to_4x4()
    _set_pose_matrix(rig, pb, newm); bpy.context.view_layer.update()

def two_bone(rig, upper, lower, target_r, pole_r):
    pu = rig.pose.bones[upper]; pl = rig.pose.bones[lower]
    S = pu.matrix.translation.copy(); T = V(target_r)
    L1 = pu.bone.length; L2 = pl.bone.length
    dvec = T - S; d = min(dvec.length, (L1 + L2) * 0.999); d = max(d, abs(L1 - L2) + 1e-3)
    n = dvec.normalized()
    a = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0.0, L1 * L1 - a * a))
    p = V(pole_r) - S; perp = p - n * p.dot(n)
    if perp.length < 1e-6: perp = n.orthogonal()
    perp.normalize()
    E = S + n * a + perp * h
    aim_axis(rig, upper, E, 1, up_r=None)
    # keep the elbow's bend plane: roll upper so its Z (or X) faces the pole is not needed for display; aim lower at target
    aim_axis(rig, lower, S + n * d, 1)

def pose_frame(rig, base, f, deltas, pelvis_world=None, arms=(), aims=(), after=()):
    """deltas: bone->(x,y,z) deg. pelvis_world: world point for pelvis head.
    arms: [(upper, lower, hand, target_world, pole_world, hand_fwd_world, hand_up_world)]
    aims: [(bone, axis, target_world, up_world, up_axis, extra_delta_deg)]  applied in order after IK.
    after: [(bone,(x,y,z))] extra local rotations applied after aims (e.g. finger curls stay in deltas)"""
    pbs = rig.pose.bones
    for bn, (bl, bq) in base.items():
        b = pbs.get(bn)
        if not b: continue
        b.rotation_mode = 'QUATERNION'
        e = deltas.get(bn, (0, 0, 0))
        b.rotation_quaternion = Q(bq) @ mathutils.Euler([math.radians(x) for x in e]).to_quaternion()
        b.location = V(bl)
    bpy.context.view_layer.update()
    if pelvis_world is not None:
        pb = pbs['pelvis']; m = pb.matrix.copy(); m.translation = w2r(rig, pelvis_world)
        loc = rig.convert_space(pose_bone=pb, matrix=m, from_space='POSE', to_space='LOCAL')
        pb.location = loc.translation; bpy.context.view_layer.update()
    for (up, lo, ha, tw, pw, hf, hu) in arms:
        two_bone(rig, up, lo, w2r(rig, tw), w2r(rig, pw))
        if hf is not None:
            hb = pbs[ha]; tgt = hb.matrix.translation + d2r(rig, hf)
            aim_axis(rig, ha, tgt, 1, up_r=d2r(rig, hu) if hu is not None else None, up_axis=2)
    for (bn, axis, tw, uw, ua, extra) in aims:
        aim_axis(rig, bn, w2r(rig, tw), axis, up_r=d2r(rig, uw) if uw is not None else None, up_axis=ua)
        if extra and any(extra):
            pb = pbs[bn]; pb.rotation_quaternion = pb.rotation_quaternion @ mathutils.Euler([math.radians(x) for x in extra]).to_quaternion()
            bpy.context.view_layer.update()
    return {bn: (tuple(pbs[bn].location), tuple(pbs[bn].rotation_quaternion)) for bn in base if bn in pbs}

def write_action(rig, name, frames):
    """frames: list of (frame, record) from pose_frame (posed with no action assigned)."""
    a = new_action(rig, name); pbs = rig.pose.bones
    for f, rec in frames:
        for bn, (l, q) in rec.items():
            b = pbs[bn]; b.location = l; b.rotation_quaternion = q
            b.keyframe_insert('rotation_quaternion', frame=f); b.keyframe_insert('location', frame=f)
    return a

def new_action(rig, name):
    a = bpy.data.actions.get(name)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(name); a.use_fake_user = True
    rig.animation_data_create(); rig.animation_data.action = a
    return a

def vinterp(keys, f, interp):
    return V(interp([(k[0], tuple(k[1]), k[2]) for k in keys], f))
