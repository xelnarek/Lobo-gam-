#!/usr/bin/env python3
"""Reproducible, bind-space LOBO hero geometry and atlas refinement.
Requires numpy, scipy and Pillow. Use the original #117 source assets, not an
already refined GLB. This script is never imported into the Unity player.
"""
import argparse, hashlib, json, struct
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt

BASELINE={
    "Joanna": "65302c6537c3d7714d47b3fbb2ab6554c44c0d01ab4ac52cab055a79b4ff49e0",
    "Kluska": "ca1da660a8ff25ada22c2e70a8e33e2554a0f254f31261b342986d71a7793498",
}
BODY=15887

def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)

def hero_map(p, name, indices):
    """Continuous local shape field: no global scaling or skeleton transforms."""
    x,y,z=p.T
    result=p.copy()
    if name=="Joanna":
        waist=smooth(.59,.87,y)*(1-smooth(1.17,1.31,y))
        arm_guard=1-smooth(.22,.35,np.abs(x))
        result[:,0]=x*(1-.095*waist*arm_guard)
        result[:,2]=-.02+(z+.02)*(1-.105*waist*arm_guard)
        # Lower open coat tails are unnecessarily flared. Taper gently below
        # the hip, leaving actual jeans, hands, shoes and head untouched.
        tail=(indices>=BODY)&(indices<BODY+110)
        lower=1-smooth(.555,.785,y)
        result[tail,0]*=(1-.12*lower[tail])*(1-.16*smooth(.88,.993,y[tail]))
        result[tail,2]=-.02+(result[tail,2]+.02)*(1-.115*lower[tail])
        # Smooth waist belt circle. Side samples had accidentally inherited
        # an elbow position. Shape only the two thin belt rows, not their y.
        belt=(indices>=BODY+110)&(indices<BODY+154)
        result[belt,0]*=(1-.10*smooth(.17,.265,np.abs(x[belt])))*(.86-.10*smooth(.989,1.025,y[belt]))
    else:
        # A lighter mixed-breed waist, not a rescaled Labrador. Chest,
        # paw spacing, head, body length and rig dimensions remain the same.
        middle=smooth(-.23,-.12,z)*(1-smooth(.10,.19,z))
        above=smooth(.23,.36,y)
        result[:,0]=x*(1-.08*middle*above)
        belly=middle*smooth(.22,.29,y)*(1-smooth(.36,.44,y))
        result[:,1]+= .026*belly
        # The actual lateral ear mesh sits behind the eye/muzzle. Bend its
        # outer tip down and slightly inward with C1 falloffs, preserving
        # every facial vertex, neck attachment and existing head animation.
        ear=smooth(.080,.100,np.abs(x))*smooth(.53,.60,y)*(1-smooth(.695,.725,y))
        ear*=smooth(.25,.30,z)*(1-smooth(.40,.43,z))
        outward=np.maximum(0,np.abs(x)-.080)
        result[:,0]-=np.sign(x)*.18*outward*ear
        result[:,1]-=.68*outward*ear
    return result

def transform_normals(p,n,name,indices):
    eps=1e-4
    jac=np.empty((len(p),3,3),float)
    for k in range(3):
        q=np.zeros_like(p);q[:,k]=eps
        jac[:,:,k]=(hero_map(p+q,name,indices)-hero_map(p-q,name,indices))/(2*eps)
    assert np.all(np.linalg.det(jac)>.28), "shape map folds"
    moved=hero_map(p,name,indices)
    changed=np.linalg.norm(moved-p,axis=1)>1e-8
    out=n.copy()
    nn=np.linalg.solve(np.transpose(jac[changed],(0,2,1)),n[changed,:,None])[:,:,0]
    out[changed]=nn/np.linalg.norm(nn,axis=1)[:,None]
    return moved,out

def skin_garment(p,j,w,skin_names):
    """Only original appended 206 garment vertices; base body weights exact."""
    names={n:i for i,n in enumerate(skin_names)}
    def assign(k, weights):
        selected=sorted(((names[n],v) for n,v in weights.items() if v>1e-6),key=lambda q:-q[1])[:4]
        total=sum(v for _,v in selected)
        j[k]=0;w[k]=0
        for c,(i,v) in enumerate(selected):
            j[k,c]=i;w[k,c]=v/total
    for side in range(2):
        thigh="RightUpLeg" if side==0 else "LeftUpLeg"
        row_weights=[{"Hips":.64,"Spine02":.21,thigh:.15},{"Hips":.30,thigh:.70},
                     {"Hips":.12,thigh:.88},{"Hips":.16,thigh:.84},{"Hips":.18,thigh:.82}]
        for row,weights in enumerate(row_weights):
            for k in range(BODY+side*55+row*11,BODY+side*55+(row+1)*11): assign(k,weights)
    for k in range(BODY+110,BODY+154):
        assign(k,{"Hips":.66,"Spine02":.34} if p[k,1]<1.006 else {"Hips":.52,"Spine02":.48})
    for k in range(BODY+154,len(p)):
        if k>=BODY+198: # buckle
            assign(k,{"Hips":.59,"Spine02":.41})
            continue
        data={skin_names[bone]:float(weight) for bone,weight in zip(j[k],w[k]) if weight>0 and not any(s in skin_names[bone] for s in ("Arm","Hand"))}
        if not data:data={"Hips":.5,"Spine02":.5}
        assign(k,data)

def load_arrays(path,name):
    b=path.read_bytes()
    if hashlib.sha256(b).hexdigest()!=BASELINE[name]:raise ValueError(f"{name}: requires exact #117 input")
    length=struct.unpack_from("<I",b,12)[0];g=json.loads(b[20:20+length]);data=bytearray(b[28+length:])
    def arr(k,dt,d):
        a=g["accessors"][k];view=g["bufferViews"][a["bufferView"]]
        return np.frombuffer(data,dtype=dt,count=a["count"]*d,offset=view["byteOffset"]+a.get("byteOffset",0)).reshape(-1,d)
    return g,data,[arr(0,"<f4",3),arr(1,"<f4",3),arr(2,"<f4",2),arr(3,"u1",4),arr(4,"<f4",4),arr(5,"<u2",1).reshape(-1,3)]

def write_glb(path,g,data):
    q=json.dumps(g,ensure_ascii=False,separators=(",",":")).encode()
    q+=b" "*((-len(q))%4)
    header=struct.pack("<4sIIII",b"glTF",2,28+len(q)+len(data),len(q),0x4e4f534a)
    path.write_bytes(header+q+struct.pack("<II",len(data),0x004e4942)+data)

def improve_atlas(src,dst,name,uv,tri):
    """Fill unused 3-pixel UV island gutters, not painted face pixels.
    Improve dark fur readability while retaining every original tan marking.
    """
    img=Image.open(src).convert("RGB");w,h=img.size
    used=Image.new("1",(w,h));dr=ImageDraw.Draw(used)
    for face in tri:
        pts=[(min(w-1,max(0,int(u*(w-1)+.5))),min(h-1,max(0,int(v*(h-1)+.5)))) for u,v in uv[face]]
        dr.polygon(pts,fill=1)
    mask=np.array(used,dtype=bool);pixels=np.array(img,dtype=np.float32)
    if name=="Kluska":
        # Blacks remain black-brown. A mild warm mid-tone lift prevents the
        # dog disappearing into cool street shadows. Tan is a little clearer.
        lum=np.dot(pixels,[.2126,.7152,.0722]);tan=smooth(7,40,pixels[:,:,0]-pixels[:,:,2])
        lift=smooth(1,14,lum)*(1-smooth(64,130,lum))
        pixels[mask]+=(lift[:,:,None]*np.array([3.8,2.1,1.0],dtype=np.float32))[mask]
        pixels[mask]+=(tan[:,:,None]*smooth(24,60,lum)[:,:,None]*np.array([5.0,3.8,1.8],dtype=np.float32))[mask]
    dist,nearest=distance_transform_edt(~mask,return_indices=True)
    gutter=(~mask)&(dist<=3)
    pixels[gutter]=pixels[nearest[0,gutter],nearest[1,gutter]]
    Image.fromarray(np.uint8(np.clip(pixels+.5,0,255))).save(dst,quality=95,subsampling=0,optimize=True)
    print(name,"atlas occupied",int(mask.sum()),"padded",int(gutter.sum()),"bytes",dst.stat().st_size)

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--source",type=Path,required=True,help="clean #117 project root")
    parser.add_argument("--output",type=Path,default=Path.cwd())
    args=parser.parse_args()
    base=Path("Unity/Assets/Resources")
    for name in BASELINE:
        r=base/"AdventureCC0"/(name+".glb")
        g,data,arrays=load_arrays(args.source/r,name)
        p,n,uv,j,w,tri=arrays
        original=p.copy();indices=np.arange(len(p))
        if name=="Joanna":
            # A malformed lower-left button vertex was 26 cm behind its
            # six neighbors, creating a dagger through her chest. Restore
            # front surface by matching the adjacent tip (not a new prop).
            p[16077,2]=float((p[16072,2]+p[16076,2])/2)
            n[16077]=[0,0,1]
        newp,newn=transform_normals(p.astype(float),n.astype(float),name,indices)
        # preserve byte-exact normals outside the deformation region.
        p[:]=newp;n[:]=newn
        if name=="Joanna":
            skin_names=[g["nodes"][i]["name"] for i in g["skins"][0]["joints"]]
            skin_garment(p,j,w,skin_names)
            # Correct entire broken button's surface normals from its faces.
            subset=tri[(tri>=16071).all(axis=1)&(tri<16078).all(axis=1)]
            for k in range(16071,16078):
                faces=subset[(subset==k).any(axis=1)]
                a,b,c=p[faces].transpose(1,0,2)
                norm=np.cross(b-a,c-a).sum(0)
                if np.linalg.norm(norm)>1e-9:n[k]=norm/np.linalg.norm(norm)
        assert np.isfinite(p).all() and np.isfinite(n).all()
        assert np.max(np.abs(w.sum(1)-1))<.002
        g["accessors"][0]["min"]=p.min(0).astype(float).tolist()
        g["accessors"][0]["max"]=p.max(0).astype(float).tolist()
        print(name,"moved vertices",int(np.sum(np.linalg.norm(p-original,axis=1)>1e-7)),"bounding",p.min(0),p.max(0))
        write_glb(args.output/r,g,data)
        r=base/"AdventureMaterials"/(name+"-albedo.jpg")
        improve_atlas(args.source/r,args.output/r,name,uv,tri)
if __name__=="__main__":main()
