"""Correct metallic scanned-looking skin and add subtle, repeatable fabric microdetail.
Only flat materials on Bombel, Michał, Sąsiad and Rafał. Existing colors, UVs,
meshes, rigs, animations, and Rafał's existing tattoo PNG are retained.
"""
from pathlib import Path
import io,json,struct
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[2]/'Assets/Resources/AdventureCC0'
CLOTH={'lightbrown','lightblue','shirt','pants','purple','rafal_workshirt','socks'}
FOOT={'white','red_dark'}

def encode(a):
    p=io.BytesIO();Image.fromarray(np.uint8(np.clip(a,0,255))).save(p,format='PNG',optimize=True);return p.getvalue()

def fabric():
    n=128;y,x=np.indices((n,n));tau=2*np.pi
    # Periodic warp/weft with a softly modulated diagonal weave; grayscale tint
    # keeps the resident wardrobe's authored color, not a random colored atlas.
    warp=np.cos(tau*x/8);weft=np.cos(tau*y/8);cross=np.cos(tau*(x+y)/16)
    yarn=0.40*warp+0.40*weft+0.20*cross
    fleck=np.cos(tau*(3*x+5*y)/128)*np.sin(tau*(11*x-7*y)/128)
    rgb=240+6*yarn+2.5*fleck
    albedo=np.stack((rgb,rgb,rgb),axis=-1)
    height=.12*yarn+.025*fleck
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*.42
    dy=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*.42
    norm=np.stack((-dx,dy,np.ones_like(dx)),axis=-1);norm/=np.linalg.norm(norm,axis=-1,keepdims=True)
    return encode(albedo),encode((norm*.5+.5)*255)

def patch(path):
    raw=path.read_bytes();n=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+n]);buf=bytearray(raw[28+n:]);
    if doc['asset'].get('extras',{}).get('loboFabricV1'):raise ValueError('Already patched '+path.name)
    doc['asset'].setdefault('extras',{})['loboFabricV1']=1
    imgs=doc.setdefault('images',[]);tex=doc.setdefault('textures',[]);samplers=doc.setdefault('samplers',[]);views=doc['bufferViews']
    sampler=len(samplers);samplers.append({'magFilter':9729,'minFilter':9987,'wrapS':10497,'wrapT':10497})
    def add(blob,name):
        start=len(buf);buf.extend(blob);buf.extend(b'\0'*(-len(buf)%4));idx=len(views);views.append({'buffer':0,'byteOffset':start,'byteLength':len(blob)})
        image=len(imgs);imgs.append({'name':name,'bufferView':idx,'mimeType':'image/png'});i=len(tex);tex.append({'sampler':sampler,'source':image});return i
    a,norm=fabric();albedo=add(a,'LOBO cloth albedo');normal=add(norm,'LOBO cloth normal')
    for mat in doc['materials']:
        name=mat.get('name','').lower();p=mat.setdefault('pbrMetallicRoughness',{})
        if name in CLOTH and 'baseColorTexture' not in p:
            p['metallicFactor']=0;p['roughnessFactor']=.85;p['baseColorTexture']={'index':albedo};mat['normalTexture']={'index':normal,'scale':.28}
        elif name in FOOT:
            p['metallicFactor']=0;p['roughnessFactor']=.76
        elif name.startswith('skin') or name=='rafal_ink':
            p['metallicFactor']=0;p['roughnessFactor']=.74 if name!='rafal_ink' else .87
        elif name in ('hair','eyebrows'):
            p['metallicFactor']=0;p['roughnessFactor']=.67
        elif name in ('eye','eyes'):
            p['metallicFactor']=0;p['roughnessFactor']=.38
    doc['buffers'][0]['byteLength']=len(buf)
    j=json.dumps(doc,separators=(',',':'),ensure_ascii=False).encode();j+=b' '*(-len(j)%4)
    path.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(j)+len(buf),len(j),b'JSON')+j+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
    print(path.name,len(path.read_bytes())-len(raw))

if __name__=='__main__':
    for role in ['Bombel','Michal','Sasiad','Rafal']:patch(ROOT/(role+'.glb'))
