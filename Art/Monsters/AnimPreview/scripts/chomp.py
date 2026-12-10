import bpy, math, mathutils, json
ns={}; exec(open(r'G:\Unity Project\The Corpse Beside My Bed\Art\Monsters\AnimPreview\animlib.py').read(), ns)
holds=ns['holds']; build=ns['build']; base_pose=ns['base_pose']
rig=bpy.data.objects['Mouth_Rig']; sc=bpy.context.scene
L=24
CAM=mathutils.Vector((0.2,-1.7,1.45))
AIM=json.loads(bpy.data.texts['chomp_aim'].as_string()) if 'chomp_aim' in bpy.data.texts else {}
def A(name, default):
    return tuple(AIM.get(name, default))
GAPE=(-55,0,0); SHUT=(36,0,0); EXPJ=(18,0,0)
# --- key poses (deltas vs base) ---
T=[(1,1,'rest'),(2,3,'wind'),(4,6,'lunge'),(7,9,'push'),(10,11,'chomp'),(17,18,'yank')]
def seq(vals):  # vals: dict pose->value
    pts=[]; last=None
    for s,e,p in T:
        v=vals.get(p,last); pts.append((s,e,v)); last=v
    return holds(pts,L)
spec={}
spec['spine01']=seq({'rest':(0,0,0),'wind':(6,0,0),'lunge':(-14,0,0),'push':(-16,0,0),'chomp':(-12,0,0),'yank':(-6,0,0)})
spec['spine02']=seq({'rest':(0,0,0),'wind':(6,0,0),'lunge':(-14,0,0),'push':(-16,0,0),'chomp':(-10,0,0),'yank':(-4,0,0)})
spec['spine03']=seq({'rest':(-6,0,0),'wind':(4,0,0),'lunge':(-14,0,0),'push':(-16,0,0),'chomp':(-8,0,0),'yank':(-14,0,0)})
spec['neck']=seq({'rest':(-20,0,0),'wind':(-8,0,0),'lunge':(-18,0,0),'push':(-20,0,0),'chomp':(-10,0,0),'yank':(-28,0,0)})
# head: aimed so the face (+Z) points at the player; computed in pass 1
hd={'rest':(-35,0,0),'wind':A('h_wind',(-30,0,0)),'lunge':A('h_lunge',(-20,0,0)),'push':A('h_push',(-20,0,0)),'chomp':A('h_chomp',(-10,0,0)),'yank':(0,0,0)}
hy=A('h_lunge',(-20,0,0)); hc=A('h_chomp',(-10,0,0))
hd['yank']=(hc[0]-28,hc[1],hc[2])  # rip upward/back
# head keys with a tearing shake between chomp and yank
hk=holds([(s,e,hd[p]) for s,e,p in T if p!='yank'],12)[:-1]
def sh(v,z,y=0): return (v[0]+3,v[1]+y,v[2]+z)
hk+= [(12,hc,'s'),(13,sh(hc,26,8),'snap'),(14,sh(hc,-24,-8),'snap'),(15,sh(hc,22,6),'snap'),(16,sh(hc,-14,-4),'snap'),(17,hc,'snap'),(18,hd['yank'],'snap'),(L,hd['yank'],'s')]
spec['head']=hk
spec['jaw']=seq({'rest':EXPJ,'wind':(-20,0,0),'lunge':GAPE,'push':(-50,0,0),'chomp':SHUT,'yank':(34,0,0)})
# arms: reach to grab player's head/shoulders (aim computed in pass 1)
for s in 'LR':
    spec['clavicle_'+s]=seq({'rest':(0,0,0),'wind':(0,0,0),'lunge':(0,0,0),'yank':(0,0,0)})
    spec['upperarm_'+s]=seq({'rest':(0,0,0),'wind':(-8,0,0),'lunge':A('ua_lunge_'+s,(40,0,0)),'push':A('ua_push_'+s,(45,0,0)),'chomp':A('ua_chomp_'+s,(48,0,0)),'yank':A('ua_yank_'+s,(30,0,0))})
    spec['lowerarm_'+s]=seq({'rest':(0,0,0),'wind':(10,0,0),'lunge':A('la_lunge_'+s,(0,0,0)),'push':A('la_push_'+s,(0,0,0)),'chomp':A('la_chomp_'+s,(20,0,0)),'yank':A('la_yank_'+s,(35,0,0))})
    spec['hand_'+s]=seq({'rest':(0,0,0),'lunge':(-15,0,0),'chomp':(10,0,0)})
    for fg in ['index','middle','ring','pinky']:
        for i in ['01','02','03']:
            spec[f'{fg}{i}_{s}']=seq({'rest':(-10,0,0),'wind':(-10,0,0),'lunge':(5,0,0) if False else (-4,0,0),'push':(-8,0,0),'chomp':(-65,0,0),'yank':(-70,0,0)})
    for i in ['01','02','03']:
        spec[f'thumb{i}_{s}']=seq({'rest':(-5,0,0),'lunge':(-5,0,0),'chomp':(-45,0,0)})
    spec['thigh_'+s]=seq({'rest':(0,0,0),'wind':(10,0,0),'lunge':(-25,0,0),'push':(-30,0,0),'chomp':(-30,0,0),'yank':(-15,0,0)})
    spec['calf_'+s]=seq({'rest':(0,0,0),'wind':(-15,0,0),'lunge':(20,0,0),'push':(22,0,0),'chomp':(20,0,0),'yank':(5,0,0)})
# body translation via pelvis (world offsets -> pelvis local)
pb=rig.pose.bones['pelvis']
M=(rig.matrix_world.to_3x3()@pb.bone.matrix_local.to_3x3()).inverted()
def W(v): return tuple(M@mathutils.Vector(v))
loc={'pelvis':seq({'rest':W((0,0,0)),'wind':W((0,0.08,-0.05)),'lunge':W((0.04,-0.62,0.42)),'push':W((0.08,-0.85,0.56)),'chomp':W((0.10,-0.97,0.60)),'yank':W((0.05,-0.55,0.35))})}
waves={'hand_L':[('X',3,3,0)],'hand_R':[('X',3,3,1.5)],'spine03':[('Z',1.5,4,0)]}
waves_off={}
build(rig,'Mouth_Attack',L,spec,waves=waves,loc_spec=loc)
sc.frame_set(1)
