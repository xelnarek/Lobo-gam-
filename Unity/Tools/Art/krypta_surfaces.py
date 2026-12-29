"""Original seamless concrete and worn floor texture, deterministic 1024 square.
Run with system python (Pillow + NumPy). No external image sources.
"""
from pathlib import Path
import numpy as np
from PIL import Image
S=1024
rng=np.random.default_rng(13217)
root=Path('Unity/Assets/Resources/AdventureMaterials')
def layer(size):
    # tile 3 by 3 before resampling: the cropped middle has perfectly periodic neighbours.
    a=rng.uniform(0,255,(size,size)).astype('uint8')
    tile=np.tile(a,(3,3))
    im=Image.fromarray(tile).resize((S*3,S*3),Image.Resampling.BICUBIC)
    return (np.asarray(im.crop((S,S,S*2,S*2)),dtype=np.float32)-127.5)/127.5
big=layer(6);mid=layer(32);small=layer(120);grain=layer(384)
x,y=np.meshgrid(np.arange(S),np.arange(S))
concrete=155+18*big+12*mid+7*small+5*grain+rng.normal(0,2,(S,S))
# Pores and damp stains, without random large speckles or video shimmer.
concrete-=np.maximum(0,-mid-.36)*20
concrete-=np.maximum(0,-small-.60)*23
floor=130+18*big+11*mid+7*small+3*grain
# Two large worn slab joints, narrowly darkened and slightly chipped.
joint=np.minimum(x%512,512-x%512)
joint2=np.minimum(y%512,512-y%512)
d=np.minimum(joint,joint2)
floor-=40*np.exp(-d/2.5)+9*np.exp(-d/14)
floor+=8*np.exp(-((d-6)/2.3)**2)
floor-=np.maximum(0,-small-.25)*16
for name,base,tones in [('KryptaConcrete',concrete,(1.02,1.015,.96)),('KryptaFloor',floor,(.94,.99,1.0))]:
    rgb=np.stack([base*t for t in tones],axis=-1).clip(0,255).astype('uint8')
    Image.fromarray(rgb,'RGB').save(root/(name+'.jpg'),quality=92,subsampling=0,optimize=True)
    print(name, rgb.shape)
