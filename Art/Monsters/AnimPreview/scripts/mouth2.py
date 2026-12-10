# Mouth (under-bed monster) v2: authored in the room. Rig sits at Unity's hiddenPosition (under the bed), never moves;
# the clips crawl it out, turn it to the player and bring it close.
import bpy, math, mathutils, json
D=r'G:\Unity Project\The Corpse Beside My Bed\Art\Monsters\AnimPreview'
ns=globals()
exec(open(D+r'\animlib.py').read(), ns); exec(open(D+r'\scripts\rigpose.py').read(), ns)
V=mathutils.Vector
rig=bpy.data.objects['Mouth_Rig']; sc=bpy.context.scene
base=base_pose()
CAM=V((0.775,-0.95,1.0))
W_POS=V((1.0,0.55,0.03)); W_FWD=V((-0.87,-0.5,0)).normalized()
FING=['index','middle','ring','pinky']
GAPE=-55; SHUT=36; EXPJ=18
def fwd(yaw): a=math.radians(yaw); return V((math.cos(a),math.sin(a),0))
def left(yaw): f=fwd(yaw); return V((-f.y,f.x,0))
def body(p, yaw, h=0.30, rise=0.0, headz=None):
    """default targets for a crawler whose pelvis ground point is p (x,y) heading yaw (deg)."""
    p=V((p[0],p[1],0)); f=fwd(yaw); up=V((0,0,1))
    S=dict(yaw=yaw)
    S['pelvis']=p+up*h
    S['chest']=p+f*0.30+up*(h+0.02+rise*0.22)
    S['neck']=p+f*0.48+up*(h-0.03+rise*0.34)
    S['head']=p+f*0.60+up*((h-0.06+rise*0.40) if headz is None else headz)
    S['look']=S['head']+f*1.0
    return S
def limbs(p, yaw, spread=1.0):
    p=V((p[0],p[1],0)); f=fwd(yaw); l=left(yaw)
    return dict(handL=p+f*0.62+l*0.36*spread+V((0,0,0.07)), handR=p+f*0.62-l*0.36*spread+V((0,0,0.07)),
                footL=p-f*0.38+l*0.26+V((0,0,0.06)), footR=p-f*0.38-l*0.26+V((0,0,0.06)))
def ST(p,yaw,h=0.30,rise=0.0,jaw=EXPJ,curl=-25,tilt=(0,0,0),look=None,**limbs_override):
    S=body(p,yaw,h,rise); S.update(limbs(p,yaw)); S.update({k:V(v) for k,v in limbs_override.items()})
    S['jaw']=jaw; S['curl']=curl; S['tilt']=V(tilt)
    if look is not None: S['look']=V(look)
    return S
def mod(S, **kw):
    T=dict(S)
    for k,v in kw.items(): T[k]=V(v) if isinstance(v,tuple) else v
    return T
def fingers(curl):
    d={}
    for s in 'LR':
        for fg in FING:
            for i in ['01','02','03']: d[f'{fg}{i}_{s}']=(curl*(0.6 if i=='01' else 1.0),0,0)
        for i in ['01','02','03']: d[f'thumb{i}_{s}']=(-15,0,0)
    return d
def solve(P):
    d=fingers(P['curl']); d['jaw']=(P['jaw'],0,0)
    belly=V((0,0,-1)); up=V((0,0,1))
    mid=(P['pelvis']+P['chest'])/2
    aims=[('pelvis',1,mid,belly,2,None),('spine01',1,(mid+P['chest'])/2,belly,2,None),('spine02',1,P['chest'],belly,2,None),
          ('spine03',1,P['neck'],belly,2,None),('neck',1,P['head'],belly,2,None)]
    pose_frame(rig, base, 0, d, pelvis_world=P['pelvis'], arms=(), aims=aims)
    pbs=rig.pose.bones; f=fwd(P['yaw']); l=left(P['yaw'])
    for side,sg in (('L',1),('R',-1)):
        hip=rig.matrix_world@pbs['thigh_'+side].head
        kp=hip+l*sg*0.45+f*0.05+V((0,0,-0.15))
        two_bone(rig,'thigh_'+side,'calf_'+side,w2r(rig,P['foot'+side]),w2r(rig,kp))
        fb=pbs['foot_'+side]; aim_axis(rig,'foot_'+side,fb.matrix.translation+d2r(rig,-f+V((0,0,-0.2))),1)
        sh=rig.matrix_world@pbs['upperarm_'+side].head
        ep=sh+l*sg*0.4+V((0,0,0.25))-f*0.1
        two_bone(rig,'upperarm_'+side,'lowerarm_'+side,w2r(rig,P['hand'+side]),w2r(rig,ep))
        hb=pbs['hand_'+side]; aim_axis(rig,'hand_'+side,hb.matrix.translation+d2r(rig,f+l*sg*0.25),1,up_r=d2r(rig,V((0,0,-1))),up_axis=2)
    aim_axis(rig,'head',w2r(rig,P['look']),2,up_r=d2r(rig,up),up_axis=1)
    t=P['tilt']
    if t.length>0:
        pb=pbs['head']; pb.rotation_quaternion=pb.rotation_quaternion@mathutils.Euler([math.radians(x) for x in t]).to_quaternion(); bpy.context.view_layer.update()
    return {bn:(tuple(pbs[bn].location),tuple(pbs[bn].rotation_quaternion)) for bn in base if bn in pbs}
LIMBS=('handL','handR','footL','footR')
def blend(A,B,t,lift=True):
    out={}
    for k in A:
        a,b=A[k],B[k]
        if k=='yaw':
            dy=((b-a+180)%360)-180; out[k]=a+dy*t; continue
        out[k]=a+(b-a)*t
        if lift and k in LIMBS and isinstance(a,V) and (b-a).length>0.05:
            out[k]=out[k]+V((0,0,0.10*math.sin(math.pi*t)))
    # derived points (look) follow head when they are 'free'
    return out
def timeline(keys, length):
    frames=[]
    for f in range(1,length+2):
        P=keys[0][2]
        for (s,e,Pn) in keys[1:]:
            if f>=e: P=Pn
            elif f>s:
                t=(f-s)/(e-s); t=1-(1-t)**3; P=blend(P,Pn,t)
        frames.append((f,P))
    return frames
def bake(name, frames):
    rig.animation_data.action=None
    recs=[(f,solve(P)) for f,P in frames]
    return write_action(rig, name, recs)

# ---------------- clips ----------------
def at(p,yaw,reach,side): # world point on the floor ahead of a body frame
    q=V((p[0],p[1],0))+fwd(yaw)*reach+left(yaw)*side; q.z=0.07; return q
P0=(1.19,0.66); P1=(0.80,0.44); P2=(0.38,0.30); P3=(-0.10,0.30); P4=(-0.40,0.18); P5=(-0.32,-0.02)
def rise_pose(jaw=5):
    S=ST(P5,315,h=0.32,rise=1.0,jaw=jaw,curl=-45,look=tuple(CAM),handL=(0.24,-0.08,0.67),handR=(0.22,-0.58,0.67))
    return S
def clip_emerge():
    S0=ST(P0,210,h=0.20,curl=-20)
    S1=mod(S0, handR=tuple(at(P0,210,1.12,-0.22)), curl=-40)
    S2=ST(P1,212,h=0.20,handR=tuple(S1['handR']),handL=tuple(at(P1,212,0.62,0.36)))
    S3=mod(S2, handL=tuple(at(P1,212,1.10,0.30)), curl=-45)
    S4=ST(P2,225,h=0.22,handL=tuple(S3['handL']),handR=tuple(at(P2,225,0.62,-0.36)))
    S5=mod(S4, look=tuple(CAM), jaw=-5, tilt=(0,0,18))
    S6=ST(P3,255,h=0.28,look=tuple(CAM),jaw=0,tilt=(0,0,10))
    S7=ST(P4,290,h=0.30,look=tuple(CAM),jaw=8)
    S8=ST(P5,315,h=0.30,look=tuple(CAM),jaw=12)
    S9=rise_pose(jaw=-12)
    S10=mod(rise_pose(jaw=5), tilt=(0,0,22))
    keys=[(1,1,S0),(6,8,S1),(16,20,S2),(26,28,S3),(34,38,S4),(44,46,S5),(52,56,S6),(62,66,S7),(72,76,S8),(84,88,S9),(100,102,S10)]
    return timeline(keys,120)
def clip_exposed():
    R=rise_pose(5); R=mod(R,tilt=(0,0,22))   # matches the end of Emerge
    a=mod(R,tilt=(0,0,-26)); b=mod(R,tilt=(12,0,8),jaw=-28); c=mod(R,tilt=(0,0,4),jaw=5)
    jab=mod(c, head=tuple(c['head']+(CAM-c['head']).normalized()*0.07), neck=tuple(c['neck']+(CAM-c['neck']).normalized()*0.04))
    keys=[(1,1,R),(10,12,a),(24,26,b),(36,38,c),(48,49,jab),(56,59,c),(64,67,R)]
    fr=timeline(keys,72); out=[]
    for f,P in fr:
        br=0.010*math.sin(2*math.pi*(f-1)/36); P=mod(P, chest=tuple(P['chest']+V((0,0,br))))
        out.append((f,P))
    return out
def clip_retreat():
    R=mod(rise_pose(5),tilt=(0,0,22))
    drop=ST(P5,300,h=0.22,curl=-30,look=(-0.2,1.5,0.1),jaw=30)
    turn=ST((-0.15,0.32),40,h=0.20,curl=-30,jaw=30)
    under=ST((0.45,0.50),25,h=0.18,curl=-20,jaw=30)
    gone=ST((1.05,0.62),25,h=0.16,curl=-20,jaw=30)
    keys=[(1,1,R),(2,4,drop),(10,14,turn),(20,26,under),(30,38,gone)]
    return timeline(keys,48)
def clip_attack():
    R=mod(rise_pose(5),tilt=(0,0,22))
    wind=mod(ST(P5,315,h=0.26,rise=0.6,jaw=-20,curl=-45,look=tuple(CAM),handL=tuple(R['handL']),handR=tuple(R['handR'])), head=tuple(R['head']+V((-0.08,0.08,-0.04))))
    def L(head,jaw,tilt=(0,0,0)):
        S=dict(yaw=314,pelvis=V((0.12,-0.28,0.62)),chest=V((0.30,-0.46,0.76)),neck=V((0.40,-0.57,0.84)),head=V(head),look=CAM,
               handL=V((0.80,-0.52,0.80)),handR=V((0.50,-0.98,0.78)),footL=V((-0.30,0.22,0.06)),footR=V((-0.12,-0.10,0.30)),jaw=jaw,curl=-15,tilt=V(tilt))
        return S
    lunge=L((0.47,-0.64,0.87),GAPE); push=L((0.52,-0.70,0.89),-58)
    bite=mod(L((0.54,-0.72,0.89),SHUT),curl=-70)
    sa=mod(bite,tilt=(4,0,26)); sb=mod(bite,tilt=(-4,0,-24))
    yank=mod(L((0.38,-0.52,0.86),34,(-26,0,10)),curl=-75,pelvis=(0.05,-0.20,0.58),chest=(0.22,-0.38,0.72),neck=(0.30,-0.46,0.80))
    keys=[(1,1,R),(2,3,wind),(4,6,lunge),(7,10,push),(10,11,bite),(11,12,sa),(12,13,sb),(13,14,sa),(14,15,sb),(15,16,bite),(17,18,yank)]
    return timeline(keys,24)
def build_all():
    out={}
    for nm,fn in [('Mouth_Emerge',clip_emerge),('Mouth_Exposed',clip_exposed),('Mouth_Retreat',clip_retreat),('Mouth_Attack',clip_attack)]:
        fr=fn(); bake(nm,fr); out[nm]=len(fr)
    return out

# ---------------- standing catch: authored with the rig at the ORIGIN = the player's feet ----------------
# The player's eye is at (0,0,1.65). The monster starts 1.6 m in front of the player (rig +Y side), facing -Y (toward the player).
# Unity: put the root on the floor under the player, root.forward = direction from the bed to the player.
EYE=V((0,0,1.65))
def clip_attack_standing():
    Y0=270  # heading -Y
    burst=ST((0,1.62),Y0,h=0.20,rise=0.3,jaw=-10,curl=-30,look=tuple(EYE))
    s1=ST((0,1.20),Y0,h=0.22,rise=0.4,jaw=-15,curl=-30,look=tuple(EYE))
    s2=ST((0,0.86),Y0,h=0.22,rise=0.5,jaw=-20,curl=-30,look=tuple(EYE))
    wind=mod(ST((0,0.74),Y0,h=0.17,rise=0.2,jaw=-30,curl=-40,look=tuple(EYE)),head=(0,0.40,0.30))
    def L(head,jaw,tilt=(0,0,0),curl=-15):
        return dict(yaw=Y0,pelvis=V((0,0.62,0.95)),chest=V((0,0.50,1.25)),neck=V((0,0.46,1.42)),head=V(head),look=EYE,
                    handL=V((0.30,0.12,1.42)),handR=V((-0.30,0.12,1.42)),footL=V((0.22,1.05,0.35)),footR=V((-0.2,1.1,0.25)),jaw=jaw,curl=curl,tilt=V(tilt))
    leap=L((0,0.44,1.55),GAPE); push=L((0,0.40,1.58),-58)
    bite=L((0,0.37,1.59),SHUT,curl=-70)
    sa=mod(bite,tilt=(4,0,26)); sb=mod(bite,tilt=(-4,0,-24))
    keys=[(1,1,burst),(3,5,s1),(6,8,s2),(9,10,wind),(11,13,leap),(14,15,push),(15,16,bite),(16,17,sa),(17,18,sb),(18,19,sa),(19,20,sb),(20,21,bite)]
    return timeline(keys,24)
