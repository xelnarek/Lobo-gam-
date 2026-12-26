import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createHash } from 'node:crypto';

// Checks the real garment geometry and animation data shipped to Unity, not a C# string
// that could conceal another closed cylinder. Existing actor rig and body are preserved.
export function verifyJoannaCoat(path='Unity/Assets/Resources/AdventureCC0/Joanna.glb') {
  const glb=readFileSync(path), jsonLength=glb.readUInt32LE(12);
  assert.equal(glb.toString('ascii',0,4),'glTF');
  const g=JSON.parse(glb.toString('utf8',20,20+jsonLength)), binary=glb.subarray(28+jsonLength);
  const bytes=(view)=>binary.subarray(view.byteOffset??0,(view.byteOffset??0)+view.byteLength);
  const [p,n,u,j,w,i]=g.accessors;
  const count=15887, originalIndices=35997;
  assert.equal(g.meshes.length,1);
  assert.equal(g.meshes[0].primitives.length,1,'Coat should share hero mesh/material');
  assert.equal(g.skins[0].joints.length,24);
  assert.deepEqual(g.animations.map(a=>a.name).sort(),['run','walk']);
  assert.ok(p.count>count && p.count<=count+300 && i.count>originalIndices && i.count%3===0);
  assert.equal(n.count,p.count); assert.equal(u.count,p.count); assert.equal(j.count,p.count); assert.equal(w.count,p.count);
  const originalSizes=[count*12,count*12,count*8,count*4,count*16,originalIndices*2];
  const hash=createHash('sha256');
  for(let k=0;k<6;k++)hash.update(bytes(g.bufferViews[k]).subarray(0,originalSizes[k]));
  assert.equal(hash.digest('hex'),'cd9af6127a1d2d8be6ee02652cb8909600d54d2c3ca9d9a3146dd8f9c7d85a38','Original body, skinning, UVs and index buffer changed');
  const rig=createHash('sha256');
  for(const view of g.bufferViews.slice(6))rig.update(bytes(view));
  assert.equal(rig.digest('hex'),'2c5c642b9bf18b7e22e61252ddf868600d95a5b03c5c93af91e4c56b7d221e0b','Original rig and animation data changed');
  const pos=bytes(g.bufferViews[p.bufferView]), joint=bytes(g.bufferViews[j.bufferView]), weight=bytes(g.bufferViews[w.bufferView]), idx=bytes(g.bufferViews[i.bufferView]);
  const point=k=>[0,1,2].map(c=>pos.readFloatLE(k*12+c*4));
  for(let k=count;k<p.count;k++){
    const ws=[0,1,2,3].map(c=>weight.readFloatLE(k*16+c*4));
    assert.ok(point(k).every(Number.isFinite) && ws.every(v=>Number.isFinite(v)&&v>=0));
    assert.ok(Math.abs(ws.reduce((a,b)=>a+b,0)-1)<.0001);
    for(let c=0;c<4;c++)assert.ok(joint[k*4+c]<24);
  }
  for(let k=originalIndices;k<i.count;k++)assert.ok(idx.readUInt16LE(k*2)>=count && idx.readUInt16LE(k*2)<p.count);
  // Inspect the two actual open garment tails, both 5x11 grids and 80 tris.
  // An uncapped disk has 28 boundary edges; a cylinder/capped ring does not.
  for(let side=0;side<2;side++){
    const min=count+side*55,max=min+55,edges=new Map();
    for(let t=0;t<80;t++){
      const a=[0,1,2].map(k=>idx.readUInt16LE((originalIndices+(side*80+t)*3+k)*2));
      assert.ok(a.every(k=>k>=min&&k<max),'Joined panels would close the front/back slit');
      for(let k=0;k<3;k++){
        const key=[a[k],a[(k+1)%3]].sort((a,b)=>a-b).join(':');
        edges.set(key,(edges.get(key)??0)+1);
      }
      const [x,y,z]=a.map(point), ab=y.map((v,k)=>v-x[k]), ac=z.map((v,k)=>v-x[k]);
      const nx=ab[1]*ac[2]-ab[2]*ac[1], nz=ab[0]*ac[1]-ab[1]*ac[0];
      assert.ok(nx*(x[0]+y[0]+z[0]+.006)+nz*(x[2]+y[2]+z[2]+.03)>0,'Tail triangles face outward');
    }
    assert.equal([...edges.values()].filter(n=>n===1).length,28,'Garment tail must have open hem and two split edges');
    assert.ok([...edges.values()].every(n=>n===1||n===2));
    const hem=Array.from({length:11},(_,k)=>point(min+44+k));
    assert.ok(hem.every(p=>Math.abs(p[1]-.555)<.0001),'Real shaped coat extension reaches above knee');
    assert.ok(Math.abs(hem[0][0]-hem[10][0])>.01,'Front/back openings must be distinct');
  }
  return true;
}
