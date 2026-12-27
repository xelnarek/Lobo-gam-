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
  // The deliberate #118 torso fitting changes positions and their normals only.
  // Original body topology, UV coordinates, skin joints and weights stay byte-exact.
  for(let k=2;k<6;k++)hash.update(bytes(g.bufferViews[k]).subarray(0,originalSizes[k]));
  assert.equal(hash.digest('hex'),'2dbeb6ad3fc44f306b0c19a6bfff91d9b0861f30b60c4091d8e1adc8e0bcbb23','Original body skinning, UVs or index buffer changed');
  assert.equal(createHash('sha256').update(JSON.stringify({nodes:g.nodes,skins:g.skins,animations:g.animations})).digest('hex'),'4210afb4460e86796cd791829cfb377bc3060011b3f630751da1575dfee35dea','Original rig metadata changed');
  const rig=createHash('sha256');
  for(const view of g.bufferViews.slice(6))rig.update(bytes(view));
  assert.equal(rig.digest('hex'),'2c5c642b9bf18b7e22e61252ddf868600d95a5b03c5c93af91e4c56b7d221e0b','Original rig and animation data changed');
  const pos=bytes(g.bufferViews[p.bufferView]), joint=bytes(g.bufferViews[j.bufferView]), weight=bytes(g.bufferViews[w.bufferView]), idx=bytes(g.bufferViews[i.bufferView]);
  const point=k=>[0,1,2].map(c=>pos.readFloatLE(k*12+c*4));
  const frozen=createHash('sha256');let frozenCount=0;
  for(let k=0;k<count;k++){const [x,y]=point(k);if(y<=.59||y>=1.31||Math.abs(x)>=.35){frozen.update(pos.subarray(k*12,k*12+12));frozenCount++;}}
  assert.equal(frozenCount,11550);assert.equal(frozen.digest('hex'),'8a2750ebb93e9903a24c6ed0b455e109630f2250b8f06812ce37e45abab3831a','Head, legs, feet or distal arms changed');
  const span=(values)=>Math.max(...values)-Math.min(...values);
  const tailHem=Array.from({length:110},(_,k)=>point(count+k)).filter(q=>Math.abs(q[1]-.555)<.0001);
  assert.ok(span(tailHem.map(q=>q[0]))<.50 && span(tailHem.map(q=>q[0]))>.46,'Coat hem must be fitted but stay open');
  const belt=Array.from({length:44},(_,k)=>point(count+110+k));
  assert.ok(span(belt.map(q=>q[0]))<.38 && span(belt.map(q=>q[0]))>.30,'Waist belt should fit the torso');
  assert.ok(point(16077)[2]>.10&&point(16077)[2]<.19,'Malformed button must stay on the front of the coat');
  const names=g.skins[0].joints.map(k=>g.nodes[k].name);
  for(let k=count;k<p.count;k++){
    const ws=[0,1,2,3].map(c=>weight.readFloatLE(k*16+c*4));
    assert.ok(point(k).every(Number.isFinite) && ws.every(v=>Number.isFinite(v)&&v>=0));
    assert.ok(Math.abs(ws.reduce((a,b)=>a+b,0)-1)<.0001);
    for(let c=0;c<4;c++){assert.ok(joint[k*4+c]<24);if(ws[c]>1e-6)assert.ok(!/Arm|Hand/.test(names[joint[k*4+c]]),'Coat must not follow elbow/wrist when moving');}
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
  verifyHeroSurface(g,bytes);
  verifyKluska();
  return true;
}

// The two revised meshes retain the original non-degenerate triangles, no
// extra submeshes or runtime objects. Normal lengths and indexing stay valid.
function verifyHeroSurface(g,bytes){
  const [p,n,u,j,w,i]=g.accessors,positions=bytes(g.bufferViews[p.bufferView]),normal=bytes(g.bufferViews[n.bufferView]),idx=bytes(g.bufferViews[i.bufferView]);
  assert.equal(n.count,p.count);assert.equal(u.count,p.count);assert.equal(j.count,p.count);assert.equal(w.count,p.count);
  const point=k=>[0,1,2].map(c=>positions.readFloatLE(k*12+c*4));
  for(let k=0;k<p.count;k++){const nn=[0,1,2].map(c=>normal.readFloatLE(k*12+c*4));assert.ok(point(k).every(Number.isFinite)&&Math.abs(Math.hypot(...nn)-1)<.002);}
  for(let k=0;k<i.count;k+=3){const ids=[0,1,2].map(c=>idx.readUInt16LE((k+c)*2));assert.ok(ids.every(id=>id<p.count));const [a,b,c]=ids.map(point),v=b.map((x,j)=>x-a[j]),q=c.map((x,j)=>x-a[j]);assert.ok(Math.hypot(v[1]*q[2]-v[2]*q[1],v[2]*q[0]-v[0]*q[2],v[0]*q[1]-v[1]*q[0])>1e-10,'Degenerate hero triangle');}
}

export function verifyKluska(path='Unity/Assets/Resources/AdventureCC0/Kluska.glb'){
  const glb=readFileSync(path),size=glb.readUInt32LE(12);assert.equal(glb.toString('ascii',0,4),'glTF');
  const g=JSON.parse(glb.toString('utf8',20,20+size)),binary=glb.subarray(28+size),bytes=view=>binary.subarray(view.byteOffset??0,(view.byteOffset??0)+view.byteLength);
  assert.equal(g.meshes.length,1);assert.equal(g.meshes[0].primitives.length,1);assert.equal(g.skins[0].joints.length,30);
  assert.deepEqual(g.animations.map(a=>a.name).sort(),['eat','idle','run','wag-tail','walk']);
  const [p,n,u,j,w,i]=g.accessors;assert.equal(p.count,10802);assert.equal(i.count,30000);
  const mesh=createHash('sha256');for(const v of g.bufferViews.slice(2,6))mesh.update(bytes(v));assert.equal(mesh.digest('hex'),'eb3f1a037979efb8e4554d67a2bb1c02696dca2944d2bf74387c59c1456b62e4','Dog skinning, UV layout or original topology changed');
  const rig=createHash('sha256');for(const v of g.bufferViews.slice(6))rig.update(bytes(v));assert.equal(rig.digest('hex'),'1b34368a1cee418b509444223ef9760e5c2a0e6c9457f3c1905ff7d1ce37b737','Dog rig and motion changed');
  assert.equal(createHash('sha256').update(JSON.stringify({nodes:g.nodes,skins:g.skins,animations:g.animations})).digest('hex'),'337286e4ff383f3d595353fae12db46131b4762b106297932d1b0bc80727b4b2','Dog rig metadata changed');
  const pos=bytes(g.bufferViews[p.bufferView]),frozen=createHash('sha256'),mid=[];let frozenCount=0;
  for(let k=0;k<p.count;k++){const x=pos.readFloatLE(k*12),y=pos.readFloatLE(k*12+4),z=pos.readFloatLE(k*12+8);if(y<=.20||z>=.43||z<=-.30){frozen.update(pos.subarray(k*12,k*12+12));frozenCount++;}if(y>.32&&y<.5&&Math.abs(z)<.09)mid.push(x);}
  assert.equal(frozenCount,3732);assert.equal(frozen.digest('hex'),'b2435ce03f635cc66d4e65dedd36ffa07471d8fc482308fe9c983f5b80b21a9e','Dog paw, muzzle or tail anchor geometry changed');
  assert.ok(Math.max(...mid)-Math.min(...mid)<.197,'Kluska should have a lighter mixed-breed waist');
  assert.ok(Math.abs(p.max[1]-.7172090411)<1e-6&&Math.abs(p.min[1]+.0002231156)<1e-6,'Dog ground contact or scale changed');
  verifyHeroSurface(g,bytes);return true;
}
