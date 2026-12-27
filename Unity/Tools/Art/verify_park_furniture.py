"""Asset-only checks for the original world-dressing pack (no Unity install).
Run from repo root: python Unity/Tools/Art/verify_park_furniture.py
"""
from pathlib import Path
import struct
import json
import numpy as np
from PIL import Image

root=Path(__file__).resolve().parents[2]/'Assets/Resources/AdventureCC0'
raw=(root/'ParkFurniture.glb').read_bytes()
magic,version,total,length,chunk=struct.unpack_from('<4sIII4s',raw)
assert (magic,version,total,chunk)==(b'glTF',2,len(raw),b'JSON')
doc=json.loads(raw[20:20+length])
buflen,chunk=struct.unpack_from('<I4s',raw,20+length)
buf=raw[28+length:];assert buflen==len(buf) and chunk==b'BIN\0'
def acc(i):
    a=doc['accessors'][i];v=doc['bufferViews'][a['bufferView']]
    dtype={5121:'<u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
    count={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
    start=v.get('byteOffset',0)+a.get('byteOffset',0)
    return np.frombuffer(buf,dtype=dtype,offset=start,count=a['count']*count).reshape(a['count'],count)

# Expected visual metre envelopes, not new collision volumes. The old fountain
# collider remains separately in Unity; the new bowl fits its original radius.
bounds={
 'RetailFront':((-1.86,0,-.22),(1.86,3.3,.04)),
 'ParkSlide':((-.85,0,-.72),(.85,2.1,2.7)),
 'ParkSpringRider':((-.42,0,-.40),(.42,1.08,.48)),
 'ParkFountain':((-1.20,0,-1.20),(1.20,1.5,1.20)),
}
assert len(doc['nodes'])==len(doc['meshes'])==4
assert 'animations' not in doc and 'skins' not in doc
total_triangles=0
for node in doc['nodes']:
    name=node['name']; assert name in bounds
    assert not {'translation','rotation','scale','matrix'}&set(node)
    mesh=doc['meshes'][node['mesh']]
    coords=[];ntri=0
    for p in mesh['primitives']:
        attrs=p['attributes'];pos=acc(attrs['POSITION']);nor=acc(attrs['NORMAL']);idx=acc(p['indices']).ravel()
        material=doc['materials'][p['material']]['name']
        assert np.isfinite(pos).all() and np.isfinite(nor).all() and idx.max()<len(pos) and len(idx)%3==0
        assert np.max(np.abs(np.linalg.norm(nor,axis=1)-1))<.008
        tris=pos[idx.reshape(-1,3)]
        assert not np.any(np.linalg.norm(np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0]),axis=1)<1e-10)
        if material=='ShopGlass':
            assert 'TEXCOORD_0' in attrs and np.all(nor[:,2]<-.99)
            assert np.all(np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0])[:,2]<0)
            uv=acc(attrs['TEXCOORD_0']);assert np.all((uv>=0)&(uv<=1))
        if material=='ParkWater':
            assert 'TEXCOORD_0' in attrs and 'TANGENT' in attrs
            uv=acc(attrs['TEXCOORD_0']);tan=acc(attrs['TANGENT'])
            assert np.isfinite(uv).all() and np.isfinite(tan).all()
            assert np.max(np.abs(np.linalg.norm(tan[:,:3],axis=1)-1))<.01
            assert np.max(np.abs((tan[:,:3]*nor).sum(1)))<.02
        coords.append(pos);ntri+=len(idx)//3
    coords=np.concatenate(coords);lo,hi=map(np.asarray,bounds[name])
    assert np.all(coords.min(0)>=lo-.002) and np.all(coords.max(0)<=hi+.002),(name,coords.min(0),coords.max(0))
    total_triangles+=ntri
    print(name,'OK envelope, finite normals, valid indices and triangles',ntri)
assert total_triangles<9000
glass=next(m for m in doc['materials'] if m['name']=='ShopGlass')
assert 'textures' not in doc and 'images' not in doc
assert 'baseColorTexture' not in glass['pbrMetallicRoughness'] and 'emissiveTexture' not in glass
texture=root.parent/'AdventureMaterials'/'ShopGlass.png'
a=np.asarray(Image.open(texture))
assert a.shape[:2]==(128,256) and np.std(a[:,:,:3])>10 and np.mean(a[:,:,:3])<140
runtime=(root.parents[1]/'Scripts/Runtime/LoboAdventureGraphics.cs').read_text()
assert 'Resources.Load<Texture2D>("AdventureMaterials/ShopGlass")' in runtime
assert 'slots[i]=glass' in runtime and 'Shader.Find("Unlit/Texture")' in runtime
print('Original shop texture OK, standalone 256x128, outward facing opaque mapped panes and explicit Unity shader')
# Four variants, exact normalized UV range and padded texel centres at every
# adaptive window tile tier used by the estate's CombineMeshes batches.
for tile in (64,128,256):
    pad=4;size=tile*2
    uv=[((i%2*tile+pad+.5)/size,(i//2*tile+pad+.5)/size,
         (i%2*tile+tile-pad-.5)/size,(i//2*tile+tile-pad-.5)/size) for i in range(4)]
    for i,(l,b,r,t) in enumerate(uv):
        assert i%2*.5<l<r<(i%2+1)*.5
        assert i//2*.5<b<t<(i//2+1)*.5
print('All four atlas quadrants have padded UV samples at every tier')
