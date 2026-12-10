# Eyes (window monster) v2: authored in the real room. Rig sits at anchor W = (0,-3.2,0) facing +Y (into the room).
import bpy, math, mathutils, json
D=r'G:\Unity Project\The Corpse Beside My Bed\Art\Monsters\AnimPreview'
ns=globals()
exec(open(D+r'\animlib.py').read(), ns); exec(open(D+r'\scripts\rigpose.py').read(), ns)
V=mathutils.Vector
rig=bpy.data.objects['Eyes_Rig']; sc=bpy.context.scene
base=base_pose()
CAM=V((0.775,-0.95,1.0))
SILL_Z=1.06; SILL_Y=-2.64
FING=['index','middle','ring','pinky']
def fingers(curl, thumb=-20):
    d={}
    for s in 'LR':
        for fg in FING:
            for i in ['01','02','03']: d[f'{fg}{i}_{s}']=(curl*(0.7 if i=='01' else 1.0),0,0)
        for i in ['01','02','03']: d[f'thumb{i}_{s}']=(thumb,0,0)
    return d
def legs(th, ca, ft=0):
    return {'thigh_L':(th,0,0),'thigh_R':(th,0,0),'calf_L':(ca,0,0),'calf_R':(ca,0,0),'foot_L':(ft,0,0),'foot_R':(ft,0,0)}
# ---- key poses: everything in world space ----
def K(pelvis, chest, neck, head, look, handL, handR, curl=-35, th=50, ca=-70, tilt=(0,0,0), elbow_up=0.35, hand_fwd=(0,0.6,-1), clav=(0,0,0), footL=None, footR=None, knee=(0.25,0.3,0.3)):
    fl=V(footL) if footL else V(pelvis)+V((-0.16,-0.05,-0.75)); fr=V(footR) if footR else V(pelvis)+V((0.16,-0.05,-0.75))
    return dict(pelvis=V(pelvis),chest=V(chest),neck=V(neck),head=V(head),look=V(look),handL=V(handL),handR=V(handR),
                curl=curl,th=th,ca=ca,tilt=V(tilt),elbow_up=elbow_up,hand_fwd=V(hand_fwd),clav=V(clav),footL=fl,footR=fr,knee=V(knee))
POSES={}
POSES['hidden']=K((0,-3.12,0.20),(0,-3.0,0.55),(0,-2.98,0.70),(0,-2.95,0.80),(0,-2.0,0.9),(-0.28,-3.0,0.45),(0.28,-3.0,0.45),curl=-20,th=70,ca=-110)
POSES['slap']  =K((0,-3.12,0.28),(0,-3.0,0.62),(0,-2.97,0.78),(0,-2.95,0.90),(0,-2.0,1.1),(-0.34,SILL_Y,SILL_Z),(0.36,SILL_Y,SILL_Z),curl=-45,th=65,ca=-100)
POSES['peek']  =K((0,-3.08,0.62),(0,-2.95,0.98),(0.02,-2.90,1.12),(0.04,-2.86,1.24),CAM,(-0.34,SILL_Y,SILL_Z),(0.36,SILL_Y,SILL_Z),curl=-50,th=55,ca=-85,elbow_up=0.5)
POSES['climb'] =K((0.0,-2.98,1.14),(0.05,-2.72,1.48),(0.08,-2.58,1.52),(0.12,-2.45,1.50),CAM,(-0.32,SILL_Y,SILL_Z),(0.34,SILL_Y,SILL_Z),curl=-55,elbow_up=0.6,footL=(-0.17,-2.78,1.07),footR=(0.2,-3.05,0.7),knee=(0.3,0.35,0.35))
POSES['perch'] =K((0.02,-2.66,1.30),(0.12,-2.32,1.46),(0.2,-2.13,1.41),(0.27,-1.99,1.33),CAM,(-0.30,-2.62,SILL_Z),(0.34,-2.62,SILL_Z),curl=-60,elbow_up=0.45,footL=(-0.17,-2.77,1.07),footR=(0.21,-2.77,1.07),knee=(0.3,0.35,0.4))
def evaluate(P):
    """pose dict -> pose_frame args"""
    d={}
    d.update(fingers(P['curl'])); d.update(legs(P['th'],P['ca']))
    d['clavicle_L']=tuple(P['clav']); d['clavicle_R']=tuple(P['clav'])
    up=V((0,0,1))
    def pole(side):
        sh=V((-0.18 if side=='L' else 0.18,0,0))
        return P['chest']+sh*3+V((0,0.0,P['elbow_up']))+ (P['chest']-P['pelvis']).normalized()*(-0.15)
    arms=[('upperarm_L','lowerarm_L','hand_L',P['handL'],pole('L'),P['hand_fwd'],V((0,0,-1))),
          ('upperarm_R','lowerarm_R','hand_R',P['handR'],pole('R'),P['hand_fwd'],V((0,0,-1)))]
    belly=V((0,0,-1))
    mid=(P['pelvis']+P['chest'])/2+V((0,0,0.04))
    aims=[('pelvis',1,mid,belly,2,None),('spine01',1,(mid+P['chest'])/2,belly,2,None),('spine02',1,P['chest'],belly,2,None),
          ('spine03',1,P['neck'],belly,2,None),('neck',1,P['head'],belly,2,None),('head',2,P['look'],up,1,tuple(P['tilt']))]
    return d,arms,aims
def solve(P, f=1):
    d,arms,aims=evaluate(P)
    # torso first (aims), then arms (they hang off the posed shoulders), then head again
    rec=pose_frame(rig, base, f, d, pelvis_world=P['pelvis'], arms=(), aims=aims[:-1])
    pbs=rig.pose.bones
    for side,sg in (('L',-1),('R',1)):
        hip=rig.matrix_world@pbs['thigh_'+side].head
        kp=hip+V((sg*P['knee'].x,P['knee'].y,P['knee'].z))
        two_bone(rig,'thigh_'+side,'calf_'+side,w2r(rig,P['foot'+side]),w2r(rig,kp))
        fb=pbs['foot_'+side]; aim_axis(rig,'foot_'+side,fb.matrix.translation+d2r(rig,(0,1,-0.3)),1)
    for (up_,lo,ha,tw,pw,hf,hu) in arms:
        two_bone(rig,up_,lo,w2r(rig,tw),w2r(rig,pw))
        hb=pbs[ha]; aim_axis(rig,ha,hb.matrix.translation+d2r(rig,hf),1,up_r=d2r(rig,hu),up_axis=2)
    bn,axis,tw,uw,ua,extra=aims[-1]
    aim_axis(rig,bn,w2r(rig,tw),axis,up_r=d2r(rig,uw),up_axis=ua)
    if extra and any(extra):
        pb=pbs[bn]; pb.rotation_quaternion=pb.rotation_quaternion@mathutils.Euler([math.radians(x) for x in extra]).to_quaternion(); bpy.context.view_layer.update()
    return {bn:(tuple(pbs[bn].location),tuple(pbs[bn].rotation_quaternion)) for bn in base if bn in pbs}
def blend(A,B,t):
    out={}
    for k in A:
        a,b=A[k],B[k]
        out[k]=a+(b-a)*t if isinstance(a,V) else a+(b-a)*t
    return out
def timeline(keys, length):
    """keys: [(snap_start, snap_end, pose_dict_or_callable(f))]; hold then snap (ease-out cubic)."""
    frames=[]
    for f in range(1,length+2):
        cur=keys[0][2]; P=cur(f) if callable(cur) else cur
        for (s,e,pose) in keys[1:]:
            Pn=pose(f) if callable(pose) else pose
            if f>=e: P=Pn
            elif f>s:
                t=(f-s)/(e-s); t=1-(1-t)**3; P=blend(P,Pn,t)
        frames.append((f,P))
    return frames

# ---------------- clips ----------------
import copy
def mod(P, **kw):
    Q_=dict(P)
    for k,v in kw.items(): Q_[k]=V(v) if isinstance(v,tuple) else v
    return Q_
PE=POSES
def tremble(P, f, amp=0.008, rate=0.9):
    return mod(P, head=tuple(P['head']+V((amp*math.sin(f*rate*2.3),0,amp*math.sin(f*rate*3.1)))))
def clip_emerge():
    keys=[(1,1,PE['hidden']),(5,7,PE['slap']),(15,19,PE['peek'])]
    fr=timeline(keys,36)
    out=[]
    for f,P in fr:
        if 8<=f<=14: P=mod(P, handL=tuple(P['handL']+V((0,0,0.004*math.sin(f*2.7)))), handR=tuple(P['handR']+V((0,0,0.004*math.sin(f*3.3)))))
        if f>=20: P=mod(P, tilt=(0,0, 6*math.sin((f-20)*0.55)))
        out.append((f,P))
    return out
def clip_leanin():
    return timeline([(1,1,PE['peek']),(3,6,PE['climb']),(8,11,PE['perch'])],14)
def clip_stare():
    pc=PE['perch']
    a=mod(pc, tilt=(0,0,42)); b=mod(pc, tilt=(14,0,-38)); c=mod(pc, tilt=(-8,0,12), head=tuple(pc['head']+V((0.06,0.14,-0.05))), neck=tuple(pc['neck']+V((0.04,0.10,-0.03))), chest=tuple(pc['chest']+V((0.02,0.05,0))))
    keys=[(1,1,pc),(9,11,a),(24,26,b),(40,42,pc),(50,51,c),(58,61,pc)]
    fr=timeline(keys,72); out=[]
    for f,P in fr:
        br=0.012*math.sin(2*math.pi*(f-1)/36)
        P=mod(P, chest=tuple(P['chest']+V((0,0,br))))
        out.append((f,P))
    return out
def clip_flinch():
    pc=PE['perch']
    rec=mod(pc, pelvis=(0.0,-2.82,1.36), chest=(0.03,-2.6,1.62), neck=(0.05,-2.5,1.66), head=(0.06,-2.42,1.64), look=(1.6,-1.6,2.6), tilt=(0,0,-20), curl=-70)
    slip=mod(PE['climb'], pelvis=(0,-3.08,0.95), chest=(0,-2.95,1.25), neck=(0,-2.9,1.36), head=(0,-2.85,1.42), look=(0.8,-1.2,2.2), handL=(-0.30,-2.80,1.08), handR=(0.34,-2.80,1.08), footL=(-0.17,-3.1,0.4), footR=(0.2,-3.1,0.4))
    keys=[(1,1,pc),(2,4,rec),(12,15,slip),(16,22,PE['hidden'])]
    fr=timeline(keys,36); out=[]
    for f,P in fr:
        if 5<=f<=12: P=tremble(P,f,0.012,1.3)
        out.append((f,P))
    return out
def clip_attack():
    pc=PE['perch']
    wind=mod(pc, pelvis=(0.02,-2.72,1.22), chest=(0.08,-2.45,1.36), neck=(0.12,-2.32,1.32), head=(0.16,-2.22,1.26))
    pounce=K((0.32,-1.9,1.22),(0.48,-1.5,1.2),(0.56,-1.36,1.16),(0.62,-1.27,1.12),CAM,(0.56,-1.02,0.93),(0.98,-1.05,0.95),curl=-10,elbow_up=-0.25,hand_fwd=(0,1,0.2),footL=(-0.12,-2.62,1.1),footR=(0.25,-2.55,1.15),knee=(0.2,-0.1,0.4))
    return timeline([(1,1,pc),(2,3,wind),(4,7,pounce)],15)
def bake(name, frames):
    rig.animation_data.action=None
    recs=[(f,solve(P,f)) for f,P in frames]
    return write_action(rig, name, recs)
def build_all():
    out={}
    for nm,fn in [('Eyes_Emerge',clip_emerge),('Eyes_LeanIn',clip_leanin),('Eyes_Stare',clip_stare),('Eyes_Flinch',clip_flinch),('Eyes_Attack',clip_attack)]:
        a=bake(nm,fn()); out[nm]=len(fn())
    return out
