"""Conservative fit of Rafał's existing shirt and trouser waist.

Preserve the exact sleeve/skin seam, authored UVs, weights, rigs, animation,
tattoo image and topology. Measure evaluated Blender intersections with
measure_rafal_clearance.py before choosing a fit; this one uses the smallest
tested overall reduction across the four authored motion clips.
"""
import argparse
import numpy as np
from bombel_clearance import GLB,smooth

def indices(g,p):
    a=g.doc['accessors'][p['indices']];v=g.doc['bufferViews'][a['bufferView']]
    return np.frombuffer(g.buf,dtype={5123:'<u2',5125:'<u4'}[a['componentType']],
                         offset=v.get('byteOffset',0)+a.get('byteOffset',0),count=a['count']).astype(int).reshape(-1,3)

def normal_delta(orig,changed,tri,normals):
    # Apply geometric normal change to the original smooth normals, grouping
    # identical source position+normal across UV splits. Do not recalculate
    # seams independently on different materials.
    _,inverse=np.unique(np.concatenate([orig,normals],axis=1),axis=0,return_inverse=True)
    inv=inverse.ravel()
    sums=[]
    for p in (orig,changed):
        face=np.cross(p[tri[:,1]]-p[tri[:,0]],p[tri[:,2]]-p[tri[:,0]])
        n=np.zeros((len(np.unique(inv)),3),dtype=np.float64)
        for i in range(3):np.add.at(n,inv[tri[:,i]],face)
        n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
        sums.append(n[inv])
    out=normals+sums[1]-sums[0]
    out/=np.maximum(np.linalg.norm(out,axis=1,keepdims=True),1e-8)
    return out

def patch(src,dst):
    g=GLB(src)
    assert not g.doc['asset'].get('extras',{}).get('loboRafalClearance')
    body=next(m for m in g.doc['meshes'] if m['name']=='Casual2_Body')
    legs=next(m for m in g.doc['meshes'] if m['name']=='Casual2_Legs')
    assert [g.doc['materials'][p['material']]['name'] for p in body['primitives']]==['Rafal_Workshirt','Rafal_Ink']
    skin=set(map(tuple,g.arr(body['primitives'][1]['attributes']['POSITION'])))
    for m in (body,legs):
        p=m['primitives'][0];attr=p['attributes']
        pos=g.arr(attr['POSITION']);orig=pos.copy()
        seam=np.array([tuple(x) in skin for x in orig])
        x,y,z=orig.T*100
        waist=(1-smooth(z,1.08,1.24))*smooth(z,.91,1.02)
        pos[:,0]*=1-.06*waist
        if m is legs:
            clearance=.018*smooth(z,.95,1.025)
            pos[:,0]*=1-clearance
            pos[:,1]+=(pos[:,1]+.00075)*(-clearance)
        else:
            shoulder=smooth(abs(x),.192,.243)*smooth(z,1.30,1.37)
            shoulder[seam]=0
            pos[:,1]+=(pos[:,1]+.00060)*.08*shoulder
            pos[:,2]+=(pos[:,2]-.01442)*.08*shoulder
        pos[seam]=orig[seam]
        move=np.any(pos!=orig,axis=1)
        normal=g.arr(attr['NORMAL']);old=normal.copy()
        adjusted=normal_delta(orig,pos,indices(g,p),old)
        normal[move]=adjusted[move]
        g.doc['accessors'][attr['POSITION']].update(min=pos.min(0).tolist(),max=pos.max(0).tolist())
        assert np.isfinite(pos).all() and np.isfinite(normal).all()
        assert np.array_equal(pos[seam],orig[seam])
        print(m['name'],'changed vertices',int(move.sum()),'maximum shift metres',float(np.max(np.linalg.norm(pos-orig,axis=1))*100))
    g.doc['asset'].setdefault('extras',{})['loboRafalClearance']=1
    g.write(dst)

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--current',required=True);p.add_argument('--output',required=True)
    a=p.parse_args();patch(a.current,a.output)
