"""Repair unrealistic metallic plaster/wood on imported estate assets.

All original geometry, existing UVs, textures, materials and animation bytes are
kept. Two originally UV-less meshes receive a metre-scaled projected UV and a
small, seamless, artist-authored texture while preserving existing colors.
"""
from pathlib import Path
import numpy as np
from PIL import Image
import io
from bombel_clearance import GLB

ROOT=Path(__file__).resolve().parents[2]/'Assets/Resources/AdventureCC0'
N=128
def texture(kind):
    y,x=np.indices((N,N));tau=2*np.pi
    rng=np.random.default_rng({'stucco':114,'wood':115,'canopy':116}[kind])
    # Noise is generated as a repeatable tile; use periodic analytic macro
    # detail so the border has no high-contrast seam.
    macro=np.sin(tau*x/N)*np.cos(tau*y/N)+.6*np.cos(tau*(3*x+2*y)/N)
    grain=rng.normal(0,1,(N,N))
    if kind=='stucco':
        lum=231+7.5*macro+6*grain+3*np.cos(tau*(7*x+11*y)/N)
    elif kind=='wood':
        grain=grain*.65
        streak=np.sin(tau*(x*13/N+.14*np.sin(tau*y/N)))+.5*np.cos(tau*(x*23/N+.16*np.sin(tau*2*y/N)))
        lum=231+6.5*macro+11*streak+4*grain
    else:
        weave=.5*np.cos(tau*x/4)+.5*np.cos(tau*y/4)
        lum=241+5*macro+5.5*weave+1.6*grain
    a=np.uint8(np.clip(lum,0,255));rgb=np.repeat(a[:,:,None],3,axis=2)
    stream=io.BytesIO();Image.fromarray(rgb).save(stream,format='PNG',optimize=True)
    return stream.getvalue()

def add_view(g,raw,target=None):
    off=len(g.buf)
    g.buf.extend(raw);g.buf.extend(b'\0'*(-len(g.buf)%4))
    view={'buffer':0,'byteOffset':off,'byteLength':len(raw)}
    if target:view['target']=target
    i=len(g.doc['bufferViews']);g.doc['bufferViews'].append(view)
    return i

def add_tex(g,kind):
    d=g.doc
    samplers=d.setdefault('samplers',[])
    if not samplers:samplers.append({'magFilter':9729,'minFilter':9987,'wrapS':10497,'wrapT':10497})
    imgs=d.setdefault('images',[])
    tex=d.setdefault('textures',[])
    i=len(imgs)
    imgs.append({'name':'LOBO '+kind+' / detal osiedla','bufferView':add_view(g,texture(kind)),'mimeType':'image/png'})
    idx=len(tex);tex.append({'sampler':0,'source':i})
    return idx

def add_uv(g,primitive,scale,tile):
    a=primitive['attributes']
    assert 'TEXCOORD_0' not in a
    pos=g.arr(a['POSITION'])*scale/tile
    normal=g.arr(a['NORMAL']).copy()
    axis=np.argmax(np.abs(normal),axis=1)
    uv=np.zeros((len(pos),2),dtype='<f4')
    for axis_id,cols in enumerate(((1,2),(0,2),(0,1))):
        mask=axis==axis_id
        uv[mask]=pos[mask][:,cols]
    view=add_view(g,uv.tobytes(),34962)
    idx=len(g.doc['accessors'])
    g.doc['accessors'].append({'bufferView':view,'componentType':5126,'count':len(uv),'type':'VEC2',
                               'min':uv.min(0).tolist(),'max':uv.max(0).tolist()})
    a['TEXCOORD_0']=idx

def patch_building(n,size,settings):
    path=ROOT/(n+'.glb')
    g=GLB(path)
    assert not g.doc['asset'].get('extras',{}).get('loboStreetMaterial')
    tex={}
    for m in g.doc['meshes']:
        for p in m['primitives']:
            material=g.doc['materials'][p['material']]
            kind,metal,rough,tile=settings[material['name']]
            surface=material['pbrMetallicRoughness']
            surface['metallicFactor']=metal;surface['roughnessFactor']=rough
            if kind:
                if kind not in tex:tex[kind]=add_tex(g,kind)
                surface['baseColorTexture']={'index':tex[kind]}
                add_uv(g,p,size,tile)
    g.doc['asset'].setdefault('extras',{})['loboStreetMaterial']=1
    g.doc['buffers'][0]['byteLength']=len(g.buf)
    g.write(path)

def patch_atlas(n,metal,rough):
    path=ROOT/(n+'.glb')
    g=GLB(path)
    for m in g.doc['materials']:
        p=m['pbrMetallicRoughness']
        p['metallicFactor']=metal
        p['roughnessFactor']=rough
    g.doc['asset'].setdefault('extras',{})['loboStreetMaterial']=1
    g.write(path)

if __name__=='__main__':
    patch_building('Blok',194,{'BrickRed':('stucco',0,.86,1.3),'Beige':('stucco',0,.9,1.2),
                   'LightYellow':('stucco',0,.87,1.2),'Brown':('wood',0,.76,.55),
                   'DarkGrey':(None,0,.32,1),'Grey':(None,.36,.61,1)})
    patch_building('Kiosk',238,{'RoofTiles_Red':('canopy',0,.91,.48),'Beige':('canopy',0,.91,.48),
                   'Wood':('wood',0,.82,.65),'Wood_Side':('wood',0,.82,.65)})
    # Mixed-material original atlases: don't tint or re-map existing texels.
    patch_atlas('ParkBench',.08,.75)
    patch_atlas('TrashBin',.04,.69)
    patch_atlas('Pallet',0,.89)
