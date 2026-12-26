"""Rebuild LOBO's ranch meshes offline. Only needs NumPy and Pillow. No game runtime dependencies."""
import json, struct, io
from math import sin,cos,pi
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw

ROOT=Path(__file__).resolve().parents[1]/'Assets/Resources/AdventureCC0'
def pad(b,fill=b'\0'):return b+fill*((-len(b))%4)
def chunk(b,kind):return struct.pack('<I4s',len(b),kind)+b
def save(name):
    doc['buffers']=[dict(byteLength=len(buf))]
    data=chunk(pad(json.dumps(doc,separators=(',',':')).encode(),b' '),b'JSON')+chunk(pad(buf),b'BIN\0')
    (ROOT/(name+'.glb')).write_bytes(struct.pack('<4sII',b'glTF',2,len(data)+12)+data)
def view(b):
    pos=len(buf);buf.extend(pad(b))
    doc['bufferViews'].append(dict(buffer=0,byteOffset=pos,byteLength=len(b)))
    return len(doc['bufferViews'])-1
def texture(im):
    stream=io.BytesIO();im.save(stream,'PNG',optimize=True)
    doc['images']=[dict(bufferView=view(stream.getvalue()),mimeType='image/png')]
    doc['textures']=[dict(source=0)]
    return dict(baseColorTexture=dict(index=0),metallicFactor=0,roughnessFactor=.87)
def attr(a,k):
    a=np.asarray(a,dtype='<u2' if k==1 else '<f4').reshape(-1,k)
    i=len(doc['accessors'])
    doc['accessors'].append(dict(bufferView=view(a.tobytes()),componentType=5123 if k==1 else 5126,
        count=len(a),type={1:'SCALAR',2:'VEC2',3:'VEC3'}[k],min=a.min(0).tolist(),max=a.max(0).tolist()))
    return i

# Preserve skinning and animations from the bundled CC0 Casual2. Project ink into
# rest-pose arm coordinates so the motifs deform with the arms during gestures.
with (ROOT/'Bombel.glb').open('rb') as f:
    f.seek(12);size,_=struct.unpack('<I4s',f.read(8))
    doc=json.loads(f.read(size));f.read(8);buf=bytearray(f.read())
head=doc['meshes'][3]
head['primitives']=[p for p in head['primitives'] if doc['materials'][p['material']]['name']!='Hair']
arms=doc['meshes'][2]['primitives'][1]
a=doc['accessors'][arms['attributes']['POSITION']]
off=doc['bufferViews'][a['bufferView']]['byteOffset']+a.get('byteOffset',0)
x,y,z=np.frombuffer(buf,dtype='<f4',count=a['count']*3,offset=off).reshape(-1,3).T*100
uv=np.stack((np.where(x>0,.25,.75)+np.clip((z-1.44)*3.25,-.23,.23),np.clip(.5+(abs(x)-.365)*5.45,.03,.97)),1)
arms['attributes']['TEXCOORD_0']=attr(uv,2)
skin=Image.new('RGB',(512,256),'#be9273');g=ImageDraw.Draw(skin)
g.rounded_rectangle((62,49,194,208),8,'#faf4e5',outline='#512d27',width=5)
g.rectangle((67,128,189,203),fill='#c51b39')
ink='#263134'
g.line([(325,58),(400,201),(444,88),(357,88),(414,179)],ink,7)
g.line([(332,202),(432,48)],ink,11)
g.polygon([(359,36),(440,51),(461,137),(418,105),(413,75),(378,73)],fill=ink)
g.line([(344,121),(333,148),(322,121)],ink,5)
arms['material']=len(doc['materials'])
doc['materials'].append(dict(name='Rafal_Ink',pbrMetallicRoughness=texture(skin)))
doc['materials'][2]['name']='Rafal_Workshirt'
doc['materials'][2]['pbrMetallicRoughness']['baseColorFactor']=[.055,.084,.085,1]
save('Rafal')

# Loft cross sections along local +Z, shaped in metres. Independent pivots for
# grazing, tail swishes and opposite pairs of legs. One fur atlas per species.
def part(name,pivot):
    global points,uvs,tris,origin,node
    node=name;origin=np.array(pivot);points=[];uvs=[];tris=[]
def loft(col,rings,m=12):
    first=len(points)
    for j,(cx,cy,cz,rx,ry) in enumerate(rings):
        for i in range(m):
            t=2*pi*i/m
            points.append([cx+rx*cos(t),cy+ry*sin(t),cz]-origin)
            uvs.append([.5+.43*cos(t),(col+.47+.38*j/(len(rings)-1)+.09*sin(t))/8])
            if j:
                a=first+(j-1)*m+i;b=first+(j-1)*m+(i+1)%m
                tris.extend([a,b,a+m,b,b+m,a+m])
    for j in range(1,m-1):
        a=first+len(points)-first-m
        tris.extend([first,first+j+1,first+j,a,a+j,a+j+1])
def oval(c,x,y,z,w,h,l,tilt=0,m=10):
    loft(c,[(x,y+tilt*sin(t),z+l*sin(t),w*cos(t),h*cos(t)) for t in np.linspace(-1.51,1.51,8)],m)
def finish():
    v=np.array(points);idx=np.array(tris).reshape(-1,3);norm=np.zeros_like(v)
    a,b,c=v[idx].transpose(1,0,2);face=np.cross(b-a,c-a)
    for i in range(3):np.add.at(norm,idx[:,i],face)
    norm/=np.maximum(1e-12,np.linalg.norm(norm,axis=1,keepdims=True))
    assert np.min(np.linalg.norm(norm,axis=1))>.99
    doc['nodes'].append(dict(name=node,mesh=len(doc['meshes']),translation=origin.tolist()))
    doc['meshes'].append(dict(name=node,primitives=[dict(material=0,attributes=dict(
        POSITION=attr(v,3),NORMAL=attr(norm,3),TEXCOORD_0=attr(uvs,2)),indices=attr(idx,1))]))
def animal(name,coat,accent,belly,L,W,H,Y,leg,neck,muzzle,ear):
    global doc,buf
    doc=dict(asset=dict(version='2.0',generator='LOBO Ranch'),scenes=[dict(nodes=list(range(7)))],scene=0,
        meshes=[],nodes=[],accessors=[],bufferViews=[])
    buf=bytearray()
    palette=[coat,accent,belly,'211c22','fff2d5','bb7769','93332c','cf9b46']
    base=np.array([list(bytes.fromhex(c)) for c in palette]).repeat(32,0)[:,None,:]
    grain=np.random.default_rng(42).normal(0,6,(256,128,1))
    coatmap=Image.fromarray(np.clip(base+grain,0,255).astype('uint8'))
    doc['materials']=[dict(name='RanchFur',pbrMetallicRoughness=texture(coatmap))]
    horse=name=='Gniady';llama=name=='Lama';bunny=name=='Krolik'
    part('Body',(0,Y,0))
    loft(0,[(0,Y+H*dy,L*z,W*w,H*h) for z,w,h,dy in [(-1,.11,.21,0),(-.86,.75,.86,.06),(-.53,1,1,.04),(-.14,.99,.96,-.06),(.34,1,1,-.04),(.76,.88,.92,.05),(1,.19,.38,.16)]],16)
    oval(2,0,Y-H*.63,0,W*.8,H*.42,L*.71)
    Z=L*(1.09 if horse else .92);Q=Y+neck
    if horse or llama:
        oval(0,0,Y+neck*.53,L*.76,W*.68,neck*.61,L*.33,neck*.39)
        for k in range(6):
            oval(1,0,Y+neck*(.29+k*.135),L*(.37+k*.054),W*.25,H*.37,L*.15)
        if llama:oval(6,0,Q-H*.47,L*.79,W*.61,H*.12,L*.28)
    finish()
    part('Head',(0,Q,Z))
    R=W*(.72 if horse else .63 if llama else .84)
    oval(0,0,Q,Z,R,R*1.04,R*1.24)
    oval(2 if bunny else 1,0,Q-R*.28,Z+R*.84,R*.81,R*.67,muzzle,-R*.36)
    oval(5 if bunny else 3,0,Q-R*.52,Z+R*.86+muzzle*.91,R*.39,R*.18,R*.15)
    for sign in (-1,1):
        oval(3,sign*R*.85,Q+R*.14,Z+R*.52,R*.145,R*.165,R*.163)
        oval(4,sign*R*.95,Q+R*.20,Z+R*.58,R*.063,R*.059,R*.057)
        oval(0,sign*R*.54,Q+R*.78+ear*.61,Z-R*.28,R*.27,ear*.68,R*.22,-ear*.4)
        oval(5,sign*R*.54,Q+R*.82+ear*.61,Z-R*.14,R*.155,ear*.50,R*.10,-ear*.29)
    if horse:oval(4,0,Q+R*.38,Z+R*1.04,R*.155,R*.53,R*.14)
    if llama:
        for i in range(5):oval(2,(i-2)*R*.31,Q+R*.92,Z+R*.44,R*.35,R*.29,R*.43)
    finish()
    for i in range(4):
        x=W*(.58 if i%2 else -.58);z=L*(.6 if i<2 else -.6)
        top=Y-H*.24;part('Leg'+str(i),(x,top,z))
        oval(0,x,top*.76,z,leg*1.26,top*.41,leg*1.42)
        oval(1,x,top*.36,z,leg*.73,top*.32,leg*.83)
        oval(2 if bunny else 3,x,leg*.6,z+leg*.41,leg*.95,leg*.6,leg*(1.85 if bunny else 1.18))
        finish()
    part('Tail',(0,Y,-L*.9))
    oval(2 if bunny else 1,0,Y-(.36 if horse else .02),-L,W*.34,.42 if horse else W*.38,W*.35,.14 if horse else 0)
    finish()
    save(name)
animal('Gniady','93462a','392124','b97445',.9,.365,.397,1.18,.075,.85,.39,.166)
animal('Lama','dfc5a1','9e7048','fff0d6',.59,.30,.34,.88,.073,.68,.17,.22)
animal('Kapibara','a37042','65442c','be905e',.53,.245,.242,.356,.062,.105,.177,.066)
animal('Krolik','c4b3a5','8b7b74','fff8ed',.222,.12,.133,.168,.034,.105,.053,.194)
