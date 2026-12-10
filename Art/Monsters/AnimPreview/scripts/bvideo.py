import bpy
def render_mp4(rig, action, cam, path, res=(640,360)):
    sc=bpy.context.scene; a=bpy.data.actions[action]; rig.animation_data.action=a
    sc.frame_start=int(a.frame_range[0]); sc.frame_end=int(a.frame_range[1]); sc.render.fps=24
    sc.camera=bpy.data.objects[cam]; sc.render.resolution_x,sc.render.resolution_y=res
    ims=sc.render.image_settings
    try: ims.media_type='VIDEO'
    except Exception: pass
    try: ims.file_format='FFMPEG'
    except Exception: pass
    sc.render.ffmpeg.format='MPEG4'; sc.render.ffmpeg.codec='H264'; sc.render.ffmpeg.constant_rate_factor='HIGH'
    sc.render.filepath=path; bpy.ops.render.render(animation=True)
    try: ims.media_type='IMAGE'
    except Exception: pass
    ims.file_format='PNG'
