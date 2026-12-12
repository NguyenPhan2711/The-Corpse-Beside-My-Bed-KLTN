# Night 3 corpse clips, authored in the room on the scene's exact resting pose (base_pose = scene pose).
import bpy, math, mathutils, json
D_=r'G:\Unity Project\The Corpse Beside My Bed\Art\Monsters\AnimPreview'
ns=globals(); exec(open(D_+r'\animlib.py').read(), ns); exec(open(D_+r'\scripts\rigpose.py').read(), ns)
V=mathutils.Vector; Q=mathutils.Quaternion; M=mathutils.Matrix
rig=bpy.data.objects['CorpseRig']; sc=bpy.context.scene
base=base_pose()
CAM=V((0.775,-0.95,0.94)); CAMLOW=V((0.775,-0.95,0.87))
rig.animation_data.action=None
for bn,(l,q) in base.items():
    pb=rig.pose.bones.get(bn)
    if pb: pb.rotation_mode='QUATERNION'; pb.location=l; pb.rotation_quaternion=q
bpy.context.view_layer.update()
W=lambda n: rig.matrix_world@rig.pose.bones[n].head
REST={n:W(n).copy() for n in ['pelvis','head','hand_L','hand_R','lowerarm_L','lowerarm_R','upperarm_L','upperarm_R']}
hm=(rig.matrix_world.to_3x3()@rig.pose.bones['head'].matrix.to_3x3())
REST_FACE=hm.col[2].normalized(); REST_UP=hm.col[1].normalized()
FING=['index','middle','ring','pinky']
def _jd(a,b): return (rig.pose.bones[b].head-rig.pose.bones[a].head).length
LEN={}
for _s in 'LR':
    LEN['upperarm_'+_s]=(_jd('upperarm_'+_s,'lowerarm_'+_s),_jd('lowerarm_'+_s,'hand_'+_s))
    LEN['thigh_'+_s]=(_jd('thigh_'+_s,'calf_'+_s),_jd('calf_'+_s,'foot_'+_s))
def _roll_about(axis, a, b):
    """signed angle (rad) turning a into b about axis (both projected off the axis)"""
    a=a-axis*a.dot(axis); b=b-axis*b.dot(axis)
    if a.length<1e-6 or b.length<1e-6: return 0.0
    a.normalize(); b.normalize(); return math.atan2(axis.dot(a.cross(b)), a.dot(b))
def two_bone(rig_, upper, lower, target_r, bias_r, tipsign=-1):
    """Twist-free 2-bone IK: the upper arm only SWINGS from its current (body-carried rest) orientation, never rolls.
    The elbow tip is the upper arm's own -Z (its natural hinge side), found by a few fixed-point passes; the forearm then
    folds about the upper arm's X hinge. bias_r nudges the elbow tip (rig-space vector, small)."""
    pbs=rig.pose.bones; pu=pbs[upper]; pl=pbs[lower]
    q0u=pu.rotation_quaternion.copy(); q0l=pl.rotation_quaternion.copy()
    S=pu.matrix.translation.copy(); T=V(target_r)
    L1,L2=LEN[upper]
    dvec=T-S; d=min(dvec.length,(L1+L2)*0.999); d=max(d,abs(L1-L2)+1e-3); n=dvec.normalized()
    a=(L1*L1-L2*L2+d*d)/(2*d); h=math.sqrt(max(0.0,L1*L1-a*a))
    # deterministic (no fixed-point search, so it can't jump between solutions from one frame to the next):
    # the elbow side is the upper arm's own -Z after a swing-only aim straight at the target, nudged by a small bias
    aim_axis(rig,upper,T,1); tip=tipsign*pu.matrix.to_3x3().col[2].normalized()
    t=tip+V(bias_r)*0.5; t=t-n*t.dot(n)
    if t.length<0.2: t=tip-n*tip.dot(n)                          # never let the bias cancel the natural side
    t.normalize(); E=S+n*a+t*h
    pu.rotation_quaternion=q0u; bpy.context.view_layer.update()
    aim_axis(rig,upper,E,1)                                       # swing only: no roll at the shoulder
    pl.rotation_quaternion=q0l; bpy.context.view_layer.update()
    ux=pu.matrix.to_3x3().col[0].normalized()
    aim_axis(rig,lower,S+n*d,1,up_r=ux,up_axis=0)                 # true hinge: forearm X = upper-arm X (stable at any bend)
def fingers(cl, cr, thumb=-10):
    # verified on the bind pose: finger bones' +Z is the BACK of the hand, so a negative X rotation curls toward the palm
    d={}
    for s,c in (('L',cl),('R',cr)):
        for fg in FING:
            for i in ['01','02','03']: d[f'{fg}{i}_{s}']=(c*(0.7 if i=='01' else 1.0),0,0)
        for i in ['02','03']: d[f'thumb{i}_{s}']=(thumb if c<0 else 0,0,0)
    return d
def rot_world(bone, axis_w, deg, pivot_w=None):
    pb=rig.pose.bones[bone]; a=(rig.matrix_world.inverted().to_3x3()@V(axis_w)).normalized()
    piv=pb.matrix.translation.copy() if pivot_w is None else w2r(rig,pivot_w)
    R=Q(a,math.radians(deg)).to_matrix().to_4x4()
    newm=M.Translation(piv)@R@M.Translation(-piv)@pb.matrix
    _set_pose_matrix(rig,pb,newm); bpy.context.view_layer.update()
def shift(bone, d_w):
    pb=rig.pose.bones[bone]; m=pb.matrix.copy(); m.translation=m.translation+rig.matrix_world.inverted().to_3x3()@V(d_w)
    loc=rig.convert_space(pose_bone=pb,matrix=m,from_space='POSE',to_space='LOCAL'); pb.location=loc.translation; bpy.context.view_layer.update()
def K(**kw):
    P=dict(turn=0.0,look=CAM,tilt=V((0,0,0)),roll=0.0,twist=0.0,shiftv=V((0,0,0)),armL=0.0,handL=REST['hand_L'],elbowL=V((0,0,0)),
           armR=0.0,handR=REST['hand_R'],elbowR=V((0,0,0)),cl=0.0,cr=0.0,neck=0.0,bend=0.0,rise=0.0,legs=0.0,palmL=V((0,0,-1)),palmR=V((0,0,-1)),droopL=0.25,droopR=0.25)
    for k,v in kw.items(): P[k]=V(v) if isinstance(v,tuple) else v
    return P
ARMB=lambda s:['clavicle_'+s,'upperarm_'+s,'lowerarm_'+s,'hand_'+s]
def arm_ik(side,w,P):
    pbs=rig.pose.bones; keep={b:pbs[b].rotation_quaternion.copy() for b in ARMB(side)}
    T=P['hand'+side]; Tr=w2r(rig,T)
    cl=pbs['clavicle_'+side]; C=cl.matrix.translation.copy(); Sp=pbs['upperarm_'+side].matrix.translation.copy()
    q=(Sp-C).rotation_difference(Tr-C); ang=min(math.radians(12), q.angle*0.2)
    if ang>1e-4:
        R=Q(q.axis,ang).to_matrix().to_4x4(); _set_pose_matrix(rig,cl,M.Translation(C)@R@M.Translation(-C)@cl.matrix); bpy.context.view_layer.update()
    two_bone(rig,'upperarm_'+side,'lowerarm_'+side,Tr,rig.matrix_world.inverted().to_3x3()@P['elbow'+side])
    # hand: swing only (no roll) so fingers continue the forearm, bent down by 'droop'
    W3=rig.matrix_world.to_3x3(); lo=pbs['lowerarm_'+side]; hb=pbs['hand_'+side]
    fdir=(W3@lo.matrix.to_3x3().col[1]).normalized(); palm=(W3@hb.matrix.to_3x3().col[2]).normalized()
    fwd=(fdir+palm*P['droop'+side]).normalized()
    aim_axis(rig,'hand_'+side,hb.matrix.translation+d2r(rig,fwd),1)
    if w<0.999:
        for b in ARMB(side): pbs[b].rotation_quaternion=keep[b].slerp(pbs[b].rotation_quaternion,w)
        bpy.context.view_layer.update()
LEGB=lambda s:['thigh_'+s,'calf_'+s,'foot_'+s]
def legs_ik(w,P):
    pbs=rig.pose.bones; keep={b:pbs[b].rotation_quaternion.copy() for s_ in 'LR' for b in LEGB(s_)}
    W4=rig.matrix_world
    hl=W4@pbs['thigh_L'].head; hr=W4@pbs['thigh_R'].head
    fl=V((hl.x-0.10,0.46,0.78)); fr_=V((min(hl.x,hr.x)-0.14,0.40,0.84))   # bottom leg nearly straight, top leg's knee forward
    for s_,F,b in (('L',fl,V((-0.6,0,0.1))),('R',fr_,V((-0.8,0,0.2)))):
        two_bone(rig,'thigh_'+s_,'calf_'+s_,w2r(rig,F),rig.matrix_world.inverted().to_3x3()@b,tipsign=1)
    if w<0.999:
        for b,q in keep.items(): pbs[b].rotation_quaternion=q.slerp(pbs[b].rotation_quaternion,w)
        bpy.context.view_layer.update()
def solve(P):
    d=fingers(P['cl'],P['cr'])
    pose_frame(rig, base, 0, d)          # base + finger curls
    if P['roll']: rot_world('pelvis',(0,1,0),P['roll'])
    if P['shiftv'].length>1e-6: shift('pelvis',P['shiftv'])
    if P['rise']:
        for bn,k in (('spine01',13),('spine02',12),('spine03',10)): rot_world(bn,(1,0,0),-P['rise']*k)
    if P['twist']:
        rot_world('spine02',(0,1,0),P['twist']*0.4); rot_world('spine03',(0,1,0),P['twist']*0.6)
    if P['neck']: rot_world('neck',(0,1,0),P['neck'])
    if P['bend']: rot_world('spine03',(0,0,1),P['bend']*0.6); rot_world('neck',(0,0,1),P['bend']*0.4)
    if P['legs']>0.001: legs_ik(min(1.0,P['legs']),P)
    for side in 'LR':
        w=min(1.0,P['arm'+side])
        if w>0.001: arm_ik(side,w,P)
    # head: rotate the face from its (current, body-carried) direction toward the player by 'turn' (0..1), rolling on the pillow
    pb=rig.pose.bones['head']; hw=(rig.matrix_world.to_3x3()@pb.matrix.to_3x3())
    face=hw.col[2].normalized(); up=hw.col[1].normalized(); hp=rig.matrix_world@pb.head
    want=(P['look']-hp).normalized(); t=max(0.0,min(1.2,P['turn']))
    target_dir=face.slerp(want,min(t,1.0)) if t<=1.0 else want
    aim_axis(rig,'head',w2r(rig,hp+target_dir),2,up_r=d2r(rig,up),up_axis=1)
    if P['tilt'].length>0:
        pb.rotation_quaternion=pb.rotation_quaternion@mathutils.Euler([math.radians(x) for x in P['tilt']]).to_quaternion(); bpy.context.view_layer.update()
    return {bn:(tuple(rig.pose.bones[bn].location),tuple(rig.pose.bones[bn].rotation_quaternion)) for bn in base if bn in rig.pose.bones}
def blend(A,B,t):
    return {k:(A[k]+(B[k]-A[k])*t) for k in A}
def timeline(keys,length,ease='snap'):
    fr=[]
    for f in range(1,length+2):
        P=keys[0][2]
        for (s,e,Pn) in keys[1:]:
            if f>=e: P=Pn
            elif f>s:
                t=(f-s)/(e-s); t=1-(1-t)**3 if ease=='snap' else t*t*(3-2*t); P=blend(P,Pn,t)
        fr.append((f,P))
    return fr
def mod(P,**kw):
    Q_=dict(P)
    for k,v in kw.items(): Q_[k]=V(v) if isinstance(v,tuple) else v
    return Q_
def trem(P,f,a=0.6,hand=0.0):
    P=mod(P,tilt=tuple(P['tilt']+V((a*math.sin(f*2.9),a*0.6*math.sin(f*3.7),a*math.sin(f*2.3)))))
    if hand: P=mod(P,handL=tuple(P['handL']+V((0,0,hand*math.sin(f*3.1))))) 
    return P
# ---------- key poses ----------
REST_P=K()
X0=1.83   # body axis x at rest
def side(sx,lift=0.04,**kw):
    """lying on his left side facing the player, slid sx metres toward the player.
    bottom (left) hand rests on the sheet in front of his chest, top (right) arm lies along his side."""
    base_=dict(turn=1.0,look=tuple(CAMLOW),roll=-82,shiftv=(sx,0,lift),neck=-4,legs=1.0,
               armL=1.0,handL=(X0+sx-0.24,-0.50,0.86),elbowL=(0,0.5,-0.3),droopL=0.15,cl=-20,cr=-15)
    base_.update(kw); return K(**base_)
REACH_HAND=V((1.00,-0.80,1.02))
GRAB=side(-0.30,bend=-8,armR=1.0,handR=tuple(REACH_HAND),elbowR=(0,0.2,-0.4),cr=-80,droopR=0.35)
def clip_beckon():
    k=[(1,1,REST_P),(7,9,K(cl=-30)),(12,14,K(cl=-5)),(26,30,K(turn=0.25,cl=-5)),(46,50,K(turn=0.55,cl=-15,neck=-4)),
       (66,70,K(turn=0.85,cl=-10,neck=-8)),(82,86,K(turn=0.85,cl=-40,neck=-8)),(90,93,K(turn=1.0,cl=-20,neck=-12,look=tuple(CAMLOW)))]
    fr=timeline(k,120); out=[]
    for f,P in fr:
        if f>30: P=trem(P,f,0.5)
        out.append((f,P))
    return out
def clip_reach():
    s=K(turn=1.0,cl=-20,neck=-12,look=tuple(CAMLOW))
    half=mod(side(-0.02,lift=0.02),roll=-45,armL=0.5,legs=0.5,cr=-5)             # creaks halfway over
    over=side(-0.05)                                                     # on his side, facing you
    scoot1=side(-0.16,bend=-4,cl=-45)                                    # drags himself closer
    scoot2=side(-0.28,bend=-6,cl=-45)
    pre=side(-0.28,bend=-6,cl=-45,armR=1.0,handR=(1.597,-0.291,1.146),elbowR=(0,0.2,-0.4),cr=-10)   # IK takes over the resting top arm
    lift=side(-0.28,bend=-6,armR=1.0,handR=(1.34,-0.50,1.02),elbowR=(0,0.2,-0.4),cr=20,droopR=0.1)   # top arm rises, fingers spread
    near=side(-0.30,bend=-8,armR=1.0,handR=tuple(REACH_HAND+V((0.03,0,0.08))),elbowR=(0,0.2,-0.4),cr=25,droopR=0.2)
    k=[(1,1,s),(6,16,half),(18,20,half),(22,30,over),(34,36,over),(38,44,scoot1),(46,48,scoot1),(50,56,scoot2),(56,57,pre),
       (57,61,lift),(61,65,near),(65,69,GRAB)]
    fr=timeline(k,96,'snap'); out=[]
    for f,P in fr:
        if f>8: P=trem(P,f,0.45)
        out.append((f,P))
    return out
def clip_struggle():
    R=GRAB
    t1=mod(R,handR=tuple(REACH_HAND+V((0.12,0.0,0.03))),shiftv=(-0.27,0,0.04),bend=-4,tilt=(0,0,6))
    t2=mod(R,handR=tuple(REACH_HAND+V((0.09,0.0,0.02))),shiftv=(-0.28,0,0.04),bend=-5,tilt=(0,0,-5))
    k=[(1,1,R),(4,6,t1),(16,22,R),(28,30,t2),(40,46,R)]
    fr=timeline(k,48); out=[]
    for f,P in fr: out.append((f,trem(P,f,0.9)))
    return out
def clip_retreat():
    R=GRAB
    open_=mod(R,cr=25)
    drop=mod(side(-0.18),armR=0.4,handR=(1.70,-0.45,1.05),elbowR=(0,0.2,-0.4),cr=0)
    k=[(1,1,R),(2,5,open_),(5,12,drop),(14,27,REST_P)]
    return timeline(k,28,'smooth')
def clip_jumpscare():
    R=GRAB
    lunge=side(-0.62,lift=0.08,bend=-38,armR=1.0,handR=(0.90,-0.74,0.97),elbowR=(0,0.6,-0.8),cr=20,droopR=0.1,
               handL=(1.00,-0.66,0.88),elbowL=(0,0.4,-0.4),cl=20,droopL=0.1)
    grab=mod(lunge,cl=-80,cr=-80,shiftv=(-0.72,0,0.10),bend=-46)
    k=[(1,1,R),(2,5,lunge),(6,10,grab)]
    fr=timeline(k,18); out=[]
    for f,P in fr:
        if f>=6: P=trem(P,f,4.0)
        out.append((f,P))
    return out
def bake(name,frames):
    rig.animation_data.action=None
    recs=[(f,solve(P)) for f,P in frames]
    return write_action(rig,name,recs)
CLIPS=[('Corpse_Beckon',clip_beckon),('Corpse_Reach',clip_reach),('Corpse_Struggle',clip_struggle),('Corpse_Retreat',clip_retreat),('Corpse_Jumpscare',clip_jumpscare)]
def build_all():
    return {n:len(bake(n,fn()).fcurves) if hasattr(bpy.types.Action,'fcurves') else n for n,fn in CLIPS}
