"""Reshape LOBO's skinned rest meshes, keeping all joint indices, seams and clips.
Use once on the pre-fit GLBs (8a57ebb) before regenerating cast.py in Blender.
"""
from pathlib import Path
import json,struct
import numpy as np

def smooth(x,lo,hi):
    t=np.clip((x-lo)/(hi-lo),0,1)
    return t*t*(3-2*t)

def fit(name,p):
    x,y,z=p.T
    if name=='Kluska':
        # Tuck the flank, taper the muzzle and lift the floppy ear tips.
        head=smooth(z,.23,.35)*smooth(y,.45,.57)
        ears=head*smooth(abs(x),.070,.103)*(1-smooth(z,.391,.439))
        muzzle=head*smooth(z,.461,.533)
        trunk=smooth(y,.16,.35)*(1-smooth(y,.50,.61))
        waist=np.exp(-((z+.07)/.176)**2)
        return np.stack((x*(1-.15*trunk-.12*muzzle+.04*ears),
                         y+.042*ears*(1-smooth(y,.55,.666))+.031*waist*trunk*(1-smooth(y,.31,.525))-.008*muzzle,
                         z+.014*muzzle),axis=-1)
    # Shoulder line, shaped sleeves, narrower hem and slightly squarer jaw.
    shirt=smooth(y,.81,1.02)*(1-smooth(y,1.38,1.455))
    chest=shirt*smooth(y,1.035,1.29)
    waist=shirt*(1-smooth(y,1.045,1.236))
    jaw=smooth(y,1.48,1.515)*(1-smooth(y,1.52,1.568))
    return np.stack((x*(1+.085*chest-.062*waist+.061*jaw),
                     y+.012*chest*smooth(abs(x),.096,.18),
                     z*(1+.112*chest-.04*waist)),axis=-1)

for name in ['Kluska','Piotr']:
    path=Path(__file__).resolve().parents[2]/'Assets/Resources/AdventureCC0'/(name+'.glb')
    src=path.read_bytes()
    size=struct.unpack_from('<I',src,12)[0]
    doc=json.loads(src[20:20+size])
    if 'loboFit' in doc['asset'].get('extras',{}):raise ValueError('Already fitted '+name)
    doc['asset'].setdefault('extras',{})['loboFit']=1
    buf=bytearray(src[28+size:])
    def arr(index):
        a=doc['accessors'][index];v=doc['bufferViews'][a['bufferView']]
        return np.frombuffer(buf,dtype='<f4',count=a['count']*3,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,3)
    coords=arr(0);normals=arr(1);p=coords.astype(float)
    coords[:]=fit(name,p)
    eps=.0001
    jac=np.stack([(fit(name,p+axis)-fit(name,p-axis))/(2*eps) for axis in np.eye(3)*eps],axis=1)
    assert np.min(np.linalg.det(jac))>.3
    normal=(np.linalg.inv(jac) @ normals[:,:,None])[:,:,0]
    normals[:]=normal/np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1.e-7)
    doc['accessors'][0].update(min=coords.min(0).tolist(),max=coords.max(0).tolist())
    raw=json.dumps(doc,separators=(',',':')).encode();raw+=b' '*(-len(raw)%4)
    path.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(raw)+len(buf),len(raw),b'JSON')+raw+src[20+size:28+size]+buf)
