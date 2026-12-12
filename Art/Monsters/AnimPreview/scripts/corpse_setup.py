import bpy, json, math, mathutils
V=mathutils.Vector; M=mathutils.Matrix
ROOT=r'G:\Unity Project\The Corpse Beside My Bed'
EXP=ROOT+r'\Art\Environment\BedroomExport'
ENV=ROOT+r'\Art\Environment\Bedroom_Env.blend'
OUT=ROOT+r'\Art\Monsters\Corpse_Anim.blend'
def ctx():
    w=bpy.context.window_manager.windows[0]; return dict(window=w,screen=w.screen,area=w.screen.areas[0])
# 1) Env: move the baked corpse out of the Env collection (once)
bpy.ops.wm.open_mainfile(filepath=ENV)
env=bpy.data.collections['Env']
ec=bpy.data.collections.get('EnvCorpse') or bpy.data.collections.new('EnvCorpse')
if ec.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(ec)
moved=0
for o in list(env.objects):
    if o.name.startswith('StainedGlassFigurePlaceholder'):
        env.objects.unlink(o); ec.objects.link(o); moved+=1
bpy.ops.wm.save_mainfile()
# 2) new file
bpy.ops.wm.read_homefile(use_empty=True)
sc=bpy.context.scene
with bpy.data.libraries.load(ENV, link=True) as (src,dst):
    dst.collections=['Env','EnvCorpse']; dst.objects=['BedCam']
inst=bpy.data.objects.new('EnvInstance',None); inst.instance_type='COLLECTION'; inst.instance_collection=bpy.data.collections['Env']; sc.collection.objects.link(inst)
ref=bpy.data.objects.new('EnvCorpseRef',None); ref.instance_type='COLLECTION'; ref.instance_collection=bpy.data.collections['EnvCorpse']; sc.collection.objects.link(ref); ref.hide_render=True; ref.hide_viewport=True
for o in dst.objects: sc.collection.objects.link(o)
before=set(bpy.data.objects)
with bpy.context.temp_override(**ctx()):
    bpy.ops.import_scene.fbx(filepath=ROOT+r'\Assets\BedroomPrototype\Characters\Corpse\CorpseGlass.fbx',automatic_bone_orientation=False,ignore_leaf_bones=False)
new=[o for o in bpy.data.objects if o not in before]
before=set(bpy.data.objects)
with bpy.context.temp_override(**ctx()):
    bpy.ops.wm.obj_import(filepath=EXP+r'\Bedroom_Corpse_Pose.obj',forward_axis='Y',up_axis='Z')
poseref=[o for o in bpy.data.objects if o not in before]
for o in poseref: o.name='REF_CorpsePose'; o.hide_render=True
bpy.ops.wm.save_as_mainfile(filepath=OUT)
arm=[o for o in new if o.type=='ARMATURE']
result={'moved':moved,'new':[(o.name,o.type,tuple(round(x,3) for x in o.location),tuple(round(x,3) for x in o.rotation_euler),tuple(round(x,3) for x in o.scale)) for o in new][:30],
        'arm':arm[0].name if arm else None,'nbones':len(arm[0].data.bones) if arm else 0,'bones_sample':[b.name for b in arm[0].data.bones][:12] if arm else []}
