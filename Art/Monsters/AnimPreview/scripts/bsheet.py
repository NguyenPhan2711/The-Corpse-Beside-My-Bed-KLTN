# contact sheets inside Blender (numpy only). sheet(files, out, cols, scale)
import bpy, numpy as np, os
def _load(p):
    im=bpy.data.images.load(p,check_existing=False); w,h=im.size
    a=np.array(im.pixels[:],dtype=np.float32).reshape(h,w,4); bpy.data.images.remove(im); return a
def sheet(files, out, cols=6, scale=2):
    tiles=[_load(f)[::scale,::scale] for f in files]
    h,w,_=tiles[0].shape; rows=(len(tiles)+cols-1)//cols
    S=np.zeros((rows*h,cols*w,4),dtype=np.float32); S[...,3]=1
    for i,t in enumerate(tiles):
        r=rows-1-i//cols; c=i%cols   # blender pixel rows are bottom-up
        S[r*h:(r+1)*h,c*w:(c+1)*w]=t
        S[r*h:r*h+2,c*w:(c+1)*w,:3]=0.0; S[r*h:(r+1)*h,c*w:c*w+2,:3]=0.0
    img=bpy.data.images.new('sheet_tmp',cols*w,rows*h,alpha=False)
    img.pixels[:]=S.ravel(); img.filepath_raw=out; img.file_format='JPEG'; img.save(); bpy.data.images.remove(img)
    return out
