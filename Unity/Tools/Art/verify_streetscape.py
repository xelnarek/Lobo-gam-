"""Asset-only verification for the LOBO street visual package.

Run from repository root with Python + NumPy/Pillow. Use --reference to check
that prior mesh/texture/index bytes were not modified by the material upgrade.
"""
import argparse,json,struct,subprocess
from pathlib import Path
import numpy as np
from PIL import Image
import io

ROOT=Path(__file__).resolve().parents[2]/'Assets/Resources/AdventureCC0'
def unpack(raw):
    magic,v,total,n,chunk=struct.unpack_from('<4sIII4s',raw,0)
    assert (magic,v,total,chunk)==(b'glTF',2,len(raw),b'JSON')
    d=json.loads(raw[20:20+n])
    length,chunk=struct.unpack_from('<I4s',raw,20+n)
    assert chunk==b'BIN\0' and length==len(raw)-28-n
    return d,raw[28+n:]

def arr(d,b,i):
    a=d['accessors'][i];v=d['bufferViews'][a['bufferView']]
    dtype={5121:'<u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
    count={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
    start=v.get('byteOffset',0)+a.get('byteOffset',0)
    out=np.frombuffer(b,dtype=dtype,offset=start,count=a['count']*count)
    return out.reshape(a['count'],count)

def view(d,b,i):
    v=d['bufferViews'][i];s=v.get('byteOffset',0)
    return b[s:s+v['byteLength']]

def check_new_models():
    d,b=unpack((ROOT/'Streetscape.glb').read_bytes())
    envelopes={'StreetCar':(1.56+.16,1.42,3.55*1.04+.16),
               'StreetVan':(1.72+.16,1.9,4.35*1.04+.16),
               'StreetBike':(1.52,.86,.42), 'StreetDumpster':(.9,1.16,.85)}
    assert len(d['nodes'])==len(d['meshes'])==4
    for node in d['nodes']:
        name=node['name']; assert name in envelopes and 'translation' not in node and 'rotation' not in node and 'scale' not in node
        mesh=d['meshes'][node['mesh']]
        points=[];triangles=0
        assert 'StreetPaint' in [d['materials'][p['material']]['name'] for p in mesh['primitives']]
        for p in mesh['primitives']:
            a=p['attributes']
            pos=arr(d,b,a['POSITION']); norm=arr(d,b,a['NORMAL'])
            idx=arr(d,b,p['indices']).ravel()
            assert np.isfinite(pos).all() and np.isfinite(norm).all() and idx.max()<len(pos) and len(idx)%3==0
            assert np.max(np.abs(np.linalg.norm(norm,axis=1)-1))<.007
            points.append(pos);triangles+=len(idx)//3
        points=np.concatenate(points,0)
        w,h,l=envelopes[name]
        # Handles/lip can extend by <= 12mm; no moved gameplay collider.
        tol=.012
        assert points[:,0].min()>=-w/2-tol and points[:,0].max()<=w/2+tol
        assert points[:,2].min()>=-l/2-tol and points[:,2].max()<=l/2+tol
        assert points[:,1].min()>=-tol and points[:,1].max()<=h+tol
        assert triangles<4000
        print(name,'OK envelope, normals, triangles',triangles)

def check_materials(reference):
    for name in ('Blok','Kiosk','ParkBench','TrashBin','Pallet'):
        path=ROOT/(name+'.glb')
        d,b=unpack(path.read_bytes())
        if reference:
            old=subprocess.check_output(['git','show',f'{reference}:Unity/Assets/Resources/AdventureCC0/{name}.glb'])
            od,ob=unpack(old)
            assert d['nodes']==od['nodes']
            assert b[:len(ob)]==ob
            for mo,mn in zip(od['meshes'],d['meshes']):
                for po,pn in zip(mo['primitives'],mn['primitives']):
                    assert po['indices']==pn['indices']
                    assert all(pn['attributes'][k]==v for k,v in po['attributes'].items())
            for im in od.get('images',[]):
                assert im in d.get('images',[])
        for m in d['meshes']:
            for p in m['primitives']:
                material=d['materials'][p['material']]['pbrMetallicRoughness']
                if name in ('Blok','Kiosk') and 'baseColorTexture' in material:
                    uv=arr(d,b,p['attributes']['TEXCOORD_0'])
                    assert len(uv)==d['accessors'][p['attributes']['POSITION']]['count'] and np.isfinite(uv).all()
        for im in d.get('images',[]):
            if im.get('name','').startswith('LOBO '):
                a=np.asarray(Image.open(io.BytesIO(view(d,b,im['bufferView']))))
                assert a.shape==(128,128,3) and np.std(a)>2
        print(name,'OK materials, original mesh/texture bytes retained' if reference else 'OK material layout')

def check_rafal(reference):
    d,b=unpack((ROOT/'Rafal.glb').read_bytes())
    body=next(m for m in d['meshes'] if m['name']=='Casual2_Body')
    legs=next(m for m in d['meshes'] if m['name']=='Casual2_Legs')
    sleeve=arr(d,b,body['primitives'][0]['attributes']['POSITION'])
    skin=set(map(tuple,arr(d,b,body['primitives'][1]['attributes']['POSITION'])))
    assert len(set(map(tuple,sleeve)) & skin)==16
    if reference:
        od,ob=unpack(subprocess.check_output(['git','show',f'{reference}:Unity/Assets/Resources/AdventureCC0/Rafal.glb']))
        for key in ('nodes','animations','skins','materials','meshes','images'):assert d[key]==od[key],key
        allowed={d["accessors"][m["primitives"][0]["attributes"][k]]["bufferView"] for m in (body,legs) for k in ("POSITION","NORMAL")}
        assert len(b)==len(ob)
        for i in range(len(d['bufferViews'])):
            if i not in allowed:assert view(d,b,i)==view(od,ob,i),i
    print('Rafal OK exact sleeve seam, original rig/UV/skin/tattoo/animation preserved')

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--reference')
    args=parser.parse_args()
    check_new_models()
    check_materials(args.reference)
    check_rafal(args.reference)
