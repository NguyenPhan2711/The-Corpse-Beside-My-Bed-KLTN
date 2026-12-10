import bpy, math, mathutils, json
ns={}; exec(open(r'G:\Unity Project\The Corpse Beside My Bed\Art\Monsters\AnimPreview\animlib.py').read(), ns)
rig=bpy.data.objects['Mouth_Rig']; sc=bpy.context.scene; base=ns['base_pose']()
CAM=mathutils.Vector((0.2,-1.7,1.45))
def aim(bone, axis, frame, target):
    sc.frame_set(frame); bpy.context.view_layer.update()
    pbn=rig.pose.bones[bone]; m=pbn.matrix.copy()
    hw=rig.matrix_world@m.translation
    d=(rig.matrix_world.inverted().to_3x3()@(mathutils.Vector(target)-hw)).normalized()
    cur=m.to_3x3().col[axis].normalized()
    R=cur.rotation_difference(d).to_matrix().to_4x4()
    newm=mathutils.Matrix.Translation(m.translation)@R@m.to_3x3().to_4x4()
    loc=rig.convert_space(pose_bone=pbn,matrix=newm,from_space='POSE',to_space='LOCAL')
    dq=mathutils.Quaternion(base[bone][1]).inverted()@loc.to_quaternion()
    return [round(math.degrees(a),2) for a in dq.to_euler('XYZ')]
t=bpy.data.texts.get('chomp_aim') or bpy.data.texts.new('chomp_aim')
AIM=json.loads(t.as_string()) if t.as_string().strip() else {}
STAGE=globals().get('STAGE','head_ua')
FR={'wind':3,'lunge':6,'push':9,'chomp':11,'yank':18}
def side_x(s):
    sc.frame_set(1); return (rig.matrix_world@rig.pose.bones['hand_'+s].head).x
HT={'lunge':(0.38,0.15,-0.25),'push':(0.30,0.1,-0.15),'chomp':(0.2,0.08,-0.10),'yank':(0.25,0.15,-0.25)}
if STAGE=='head_ua':
    for p in ['wind','lunge','push','chomp']:
        AIM['h_'+p]=aim('head',2,FR[p],CAM)
    for s in 'LR':
        sg=1 if side_x(s)>0 else -1
        for p,(x,y,z) in HT.items():
            AIM[f'ua_{p}_{s}']=aim('upperarm_'+s,1,FR[p],CAM+mathutils.Vector((sg*x,y,z)))
else:
    for s in 'LR':
        sg=1 if side_x(s)>0 else -1
        for p,(x,y,z) in HT.items():
            AIM[f'la_{p}_{s}']=aim('lowerarm_'+s,1,FR[p],CAM+mathutils.Vector((sg*x,y,z)))
t.from_string(json.dumps(AIM))
