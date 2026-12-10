import bpy, json, mathutils
V=mathutils.Vector; M=mathutils.Matrix
EXP=r'G:\Unity Project\The Corpse Beside My Bed\Art\Environment\BedroomExport'
D=json.load(open(EXP+r'\Bedroom_Corpse.json'))
arm=bpy.data.objects['CorpseRig']
T={}
for t in D['transforms']:
    p=t['path']
    if '/CorpseRig/' in p: T[p.split('/')[-1]]=t
MODE=globals().get('MODE',0)
def world_of(t):
    r=V(t['blenderRight']); u=V(t['blenderUp']); f=V(t['blenderForward'])
    axes={0:(-r,u,f),1:(r,u,-f),2:(-r,-u,-f),3:(r,-u,f)}[MODE]
    m=M((axes[0],axes[1],axes[2])).transposed().to_4x4(); m.translation=V(t['blenderPosition']); return m
arm.animation_data_create(); arm.animation_data.action=None
inv=arm.matrix_world.inverted()
def walk(b):
    pb=arm.pose.bones[b.name]; pb.rotation_mode='QUATERNION'
    t=T.get(b.name)
    if t:
        mw=world_of(t); pb.matrix=inv@mw; bpy.context.view_layer.update()
    for c in b.children: walk(c)
for b in arm.data.bones:
    if b.parent is None: walk(b)
# compare skin with the reference pose mesh
dg=bpy.context.evaluated_depsgraph_get()
skin=bpy.data.objects['CorpseSkin'].evaluated_get(dg); me=skin.to_mesh()
ref=bpy.data.objects['REF_CorpsePose']
kd=mathutils.kdtree.KDTree(len(ref.data.vertices))
for i,v in enumerate(ref.data.vertices): kd.insert(ref.matrix_world@v.co,i)
kd.balance()
mw=skin.matrix_world; ds=[]
vs=me.vertices
for i in range(0,len(vs),7): ds.append(kd.find(mw@vs[i].co)[2])
skin.to_mesh_clear()
ds.sort()
missing=[b.name for b in arm.data.bones if b.name not in T]
result={'mode':MODE,'median_cm':round(ds[len(ds)//2]*100,2),'p95_cm':round(ds[int(len(ds)*.95)]*100,2),'max_cm':round(ds[-1]*100,2),'missing':missing[:10]}
