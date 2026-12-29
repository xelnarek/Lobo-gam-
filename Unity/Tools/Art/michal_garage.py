#!/usr/bin/env python3
"""Original procedural style for the existing CC0 garage resident.
No reference photographs, external imagery, or changed animation buffers.
Run from the repo; only the new variant and new portrait are emitted.
"""
import argparse, copy, hashlib, io, json, math, struct
from pathlib import Path
import numpy as np
from PIL import Image

ROOT=Path("Unity/Assets/Resources/AdventureCC0")
BASE=ROOT/"Michal.glb"
PORTRAITS=ROOT/"Portraits.glb"
OUT=ROOT.parent/"AdventureMaterials"/"MichalGarage-atlas.png"
BASE_HASH="4f61f3ad40b83204f6078cc978734149f4f74132db45af480357c1d9dbbdd533"
PORTRAIT_HASH="5c5895c100e4c495dac169e41bbc9161cff757e33dba7ef5f6758692fce37cf3"
DT={5121:"u1",5123:"<u2",5125:"<u4",5126:"<f4"}
COLS={"SCALAR":1,"VEC2":2,"VEC3":3,"VEC4":4,"MAT4":16}

class GLB:
    def __init__(self,path):
        raw=path.read_bytes();self.sha=hashlib.sha256(raw).hexdigest()
        size=struct.unpack_from("<I",raw,12)[0]
        self.doc=json.loads(raw[20:20+size]);self.buf=bytearray(raw[28+size:])
    def arr(self,i):
        acc=self.doc["accessors"][i];v=self.doc["bufferViews"][acc["bufferView"]]
        return np.frombuffer(self.buf,dtype=DT[acc["componentType"]],
            count=acc["count"]*COLS[acc["type"]],offset=v.get("byteOffset",0)+acc.get("byteOffset",0)).copy().reshape(-1,COLS[acc["type"]])
    def view(self,data,target=None):
        self.buf.extend(b"\0"*(-len(self.buf)%4));offset=len(self.buf)
        self.buf.extend(data);self.buf.extend(b"\0"*(-len(self.buf)%4))
        v={"buffer":0,"byteOffset":offset,"byteLength":len(data)}
        if target:v["target"]=target
        self.doc["bufferViews"].append(v);return len(self.doc["bufferViews"])-1
    def acc(self,arr,kind,component=5126,target=34962,minmax=False):
        a=np.asarray(arr,dtype=DT[component]).reshape(-1,COLS[kind])
        d={"bufferView":self.view(a.tobytes(),target),"componentType":component,"count":len(a),"type":kind}
        if minmax:d.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        self.doc["accessors"].append(d);return len(self.doc["accessors"])-1
    def texture(self,img,name,size=256):
        bitmap=Image.fromarray(np.uint8(np.clip(img+.5,0,255)))
        if size!=bitmap.width:bitmap=bitmap.resize((size,size),Image.Resampling.LANCZOS)
        b=io.BytesIO();bitmap.save(b,format="PNG",optimize=True)
        s=self.doc.setdefault("samplers",[])
        # Clamp edge prevents face seam bleed; cloth UVs stay on the page.
        s.append({"magFilter":9729,"minFilter":9987,"wrapS":33071,"wrapT":33071})
        imgs=self.doc.setdefault("images",[]);imgs.append({"name":name,"mimeType":"image/png","bufferView":self.view(b.getvalue())})
        tex=self.doc.setdefault("textures",[]);tex.append({"source":len(imgs)-1,"sampler":len(s)-1})
        return len(tex)-1
    def write(self,path):
        self.doc["buffers"][0]["byteLength"]=len(self.buf)
        j=json.dumps(self.doc,separators=(",",":"),ensure_ascii=False).encode();j+=b" "*(-len(j)%4)
        path.write_bytes(struct.pack("<4sIIII",b"glTF",2,28+len(j)+len(self.buf),len(j),0x4e4f534a)+j+struct.pack("<II",len(self.buf),0x004e4942)+self.buf)

def smooth(a,b,t):
    t=np.clip((t-a)/(b-a),0,1);return t*t*(3-2*t)

def palette_mix(a,b,m):
    return np.asarray(a)*(1-m[...,None])+np.asarray(b)*m[...,None]

def images(m):
    # All imagery is synthetic, fixed-seed, stylized. No scan or photo pixels.
    rng=np.random.default_rng(5157)
    n=256;Y,X=np.indices((n,n));u=(X+.5)/n;v=(Y+.5)/n
    noise=rng.normal(0,1,(n,n))
    # Cylindrical head: u=.5 front; keep side/back scalp unpainted.
    angle=np.abs((u-.5)*2*np.pi);z=.0475-v/.82*.007
    front=1-smooth(1.11,1.34,angle)
    jaw=smooth(.04101,.04142,z)*(1-smooth(.04314+.00093*smooth(.28,1.02,angle),.04347+.00093*smooth(.28,1.02,angle),z))
    # Leave nose, mouth and upper cheek clear; a connected short beard with
    # a neat moustache, short sideburns and fine individually varied stubble.
    lip=np.exp(-((angle/.28)**4+((z-.04290)/.00018)**4))
    beard=front*jaw*(1-lip*.96)
    base=np.array([207.,164.,137.])
    skin=np.broadcast_to(base,(n,n,3)).copy()+noise[:,:,None]*.6
    skin=palette_mix(skin,np.array([108.,61.,39.])+noise[:,:,None]*6,beard*.92)
    skin[(v>.86)] = base
    skin_tex=m.texture(skin,"Original warm skin and short auburn beard")
    # Same synthetic fine-clipped hair with a skin-like faded lower side.
    zz=.0485-v*.0052
    fade=smooth(.0441,.04645,zz)
    shade=palette_mix([177,138,117],[103,53,31],fade)
    shade+=noise[:,:,None]*np.array([3.8,2.4,1.6])+(np.sin(X*1.83)*np.sin(Y*4.4))[:,:,None]*2
    hair_tex=m.texture(shade,"Original short auburn hair fade",128)
    # Fleece is dark navy. Fine loop-pile and a restrained zipper + piping.
    fleck=rng.normal(0,1.6,(n,n)); weave=(np.sin(X*.92)*np.sin(Y*1.38))*1.6
    cloth=np.broadcast_to(np.array([44.,63.,86.]),(n,n,3)).copy()+(fleck+weave)[:,:,None]
    edge=np.abs(u-.5)
    tape=1-smooth(.015,.021,edge);teeth=1-smooth(.0055,.009,edge)
    cloth=palette_mix(cloth,[24,36,52],tape)
    metallic=np.where(((Y//3)%2)==0,125,83)
    cloth=palette_mix(cloth,np.stack([metallic*.92,metallic,metallic*1.04],axis=-1),teeth)
    # Slanted short pull tab, not a brand or logo.
    pull=(edge<.014)&(v>.12)&(v<.18);cloth[pull]=[113,127,137]
    cloth[(edge<.006)&(v>.14)&(v<.165)]=[30,40,52]
    # Subtle side seam, non-mirrored front only.
    seam=(np.abs(edge-.11)<.003)&(v>.40)&(v<.92)
    cloth[seam]=cloth[seam]*.78
    cloth_tex=m.texture(cloth,"Original navy fleece with front zipper",128)
    return skin_tex,hair_tex,cloth_tex

def build_atlas():
    class Tiles:
        def __init__(self):self.images=[]
        def texture(self,img,name,size=256):
            self.images.append(img);return len(self.images)-1
    t=Tiles();images(t)
    atlas=Image.new("RGB",(256,256),(44,63,86))
    for image,(x,y) in zip(t.images,((0,0),(128,0),(0,128))):
        tile=Image.fromarray(np.uint8(np.clip(image+.5,0,255))).resize((128,128),Image.Resampling.LANCZOS)
        atlas.paste(tile,(x,y))
    atlas.save(OUT,format="PNG",optimize=True)

def build_portrait():
    p=GLB(PORTRAITS);doc=p.doc
    assert p.sha==PORTRAIT_HASH,"unexpected Portraits.glb"
    node=next(n for n in doc["nodes"] if n.get("name")=="Michal")
    mesh=copy.deepcopy(doc["meshes"][node["mesh"]]);mesh["name"]="MichalGarage"
    # Preserve the exact existing Blink/Speech morph deltas; the resting
    # mouth is slightly asymmetric (one corner higher), not a new voice.
    for slot in mesh["primitives"]:
        material=doc["materials"][slot["material"]]["name"]
        if material not in ("Umber","Lip"):continue
        a=p.arr(slot["attributes"]["POSITION"]);mouth=a[:,1]<.00065
        if not mouth.any():continue
        edge=np.clip(np.abs(a[:,0])/.00052,0,1)**1.5
        a[mouth,1]+=(edge[mouth]*np.where(a[mouth,0]>0,.00013,.000055)).astype(np.float32)
        slot["attributes"]["POSITION"]=p.acc(a,"VEC3",minmax=True)
    doc["meshes"].append(mesh);new_node=copy.deepcopy(node);new_node["name"]="MichalGarage";new_node["mesh"]=len(doc["meshes"])-1
    doc["nodes"].append(new_node);doc["scenes"][doc.get("scene",0)]["nodes"].append(len(doc["nodes"])-1)
    p.write(PORTRAITS)

if __name__=="__main__":
    assert GLB(BASE).sha==BASE_HASH
    build_atlas();build_portrait()
