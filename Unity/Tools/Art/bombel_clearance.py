"""Reduce excessive hip widening while preserving Bombel's round abdomen and original rig.
Reference: existing pre-widening Bombel.glb from e26ea00, same topology/skin.
Usage: python bombel_clearance.py --reference old.glb --current current.glb --output corrected.glb
"""
import argparse,json,struct
from pathlib import Path
import numpy as np

class GLB:
    def __init__(self,path):
        data=Path(path).read_bytes(); n=struct.unpack_from('<I',data,12)[0]
        self.doc=json.loads(data[20:20+n]);self.buf=bytearray(data[28+n:])
    def arr(self,i):
        a=self.doc['accessors'][i];v=self.doc['bufferViews'][a['bufferView']]
        assert a['type']=='VEC3' and a['componentType']==5126 and v.get('byteStride',12)==12
        return np.frombuffer(self.buf,dtype='<f4',count=a['count']*3,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,3)
    def raw(self,i):
        a=self.doc['accessors'][i];v=self.doc['bufferViews'][a['bufferView']]
        # These source assets store each index/attribute in a dedicated view.
        start=v.get('byteOffset',0);return bytes(self.buf[start:start+v['byteLength']])
    def write(self,path):
        raw=json.dumps(self.doc,separators=(',',':'),ensure_ascii=False).encode();raw+=b' '*(-len(raw)%4)
        Path(path).write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(raw)+len(self.buf),len(raw),b'JSON')+raw+struct.pack('<I4s',len(self.buf),b'BIN\0')+self.buf)

def smooth(x,a,b):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--reference',required=True);parser.add_argument('--current',required=True);parser.add_argument('--output',required=True);args=parser.parse_args()
    base,cur=GLB(args.reference),GLB(args.current)
    assert base.doc['skins']==cur.doc['skins'] and base.doc['animations']==cur.doc['animations']
    assert not cur.doc['asset'].get('extras',{}).get('loboClearance')
    for i,m in enumerate(cur.doc['meshes']):
        if m['name'] not in ('Casual2_Legs','Casual2_Body'):continue
        old=base.doc['meshes'][i];p=m['primitives'][0];q=old['primitives'][0]
        assert old['name']==m['name']
        for k in ('JOINTS_0','WEIGHTS_0','TEXCOORD_0'):
            assert cur.raw(p['attributes'][k])==base.raw(q['attributes'][k]),k
        assert cur.raw(p['indices'])==base.raw(q['indices'])
        pos=cur.arr(p['attributes']['POSITION']);ref=base.arr(q['attributes']['POSITION']);orig=pos.copy();delta=orig-ref
        # Same continuous falloff at the shirt/trouser seam. Keep most forward
        # belly volume above the hip, reduce lateral and rear excess near hands.
        t=smooth(ref[:,2],.0104,.0128)
        lateral=.12+.34*t;front=.22+.68*t;back=.12+.32*t
        factor=np.stack((lateral,np.where(ref[:,1]<0,front,back),np.ones_like(t)),axis=1)
        pos[:]=ref+delta*factor
        normal=cur.arr(p['attributes']['NORMAL']);ref_normal=base.arr(q['attributes']['NORMAL']);blend=(.24+.42*t)[:,None]
        n=ref_normal*(1-blend)+normal*blend;normal[:]=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-8)
        cur.doc['accessors'][p['attributes']['POSITION']].update(min=pos.min(0).tolist(),max=pos.max(0).tolist())
        print(m['name'],'max width reduction metres',round(float((np.max(abs(orig[:,0]))-np.max(abs(pos[:,0])))*100),4))
    cur.doc['asset'].setdefault('extras',{})['loboClearance']=1
    cur.write(args.output)
if __name__=='__main__':main()
